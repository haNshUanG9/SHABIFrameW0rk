#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HybridCLR;
using UnityEditor;
using UnityEngine;

public class DLLProcessor : EditorWindow
{
    private static string OutputFolder => Path.Combine(Application.dataPath, "ResourceAssets", "Codes");
    private const string HotfixListGuidKey = "DLLProcessor_HotfixListGUID";
    private const string AotListGuidKey = "DLLProcessor_AotListGUID";
    private const string RemoveObsoleteKey = "DLLProcessor_RemoveObsoleteDlls";

    private string _hotfixSourceOverride;
    private string _aotSourceOverride;
    private TextAsset _hotfixDllList;
    private TextAsset _aotDllList;
    private bool _removeObsoleteDlls;

    [MenuItem("YooAsset/DLL 配置")]
    public static void ShowWindow()
    {
        GetWindow<DLLProcessor>("DLL 处理器");
    }

    private void OnEnable()
    {
        _removeObsoleteDlls = EditorPrefs.GetBool(RemoveObsoleteKey, false);
        _hotfixDllList = LoadList(HotfixListGuidKey, "HotUpdateDLLText");
        _aotDllList = LoadList(AotListGuidKey, "AOTDLLText");
    }

    private void OnGUI()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var hotfixFolder = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
        var aotFolder = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
        EditorGUILayout.LabelField($"当前构建平台：{target}", EditorStyles.boldLabel);
        DrawSource("热更 DLL", hotfixFolder, ref _hotfixSourceOverride, ref _hotfixDllList);
        DrawSource("AOT 补充元数据", aotFolder, ref _aotSourceOverride, ref _aotDllList);

        EditorGUILayout.LabelField("YooAsset 代码收集目录", EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(OutputFolder);
        _removeObsoleteDlls = EditorGUILayout.ToggleLeft("移除目标目录中未列出的 DLL 资源", _removeObsoleteDlls);
        if (GUILayout.Button("开始处理", GUILayout.Height(40)))
            ProcessDlls(_hotfixSourceOverride ?? hotfixFolder, _aotSourceOverride ?? aotFolder);
    }

    private static void DrawSource(string label, string defaultFolder, ref string sourceOverride, ref TextAsset list)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(sourceOverride ?? defaultFolder);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("选择源目录"))
                {
                    var selected = EditorUtility.OpenFolderPanel(label, sourceOverride ?? defaultFolder, "");
                    if (!string.IsNullOrEmpty(selected))
                        sourceOverride = selected;
                }

                if (sourceOverride != null && GUILayout.Button("使用当前平台目录"))
                    sourceOverride = null;
            }

            list = EditorGUILayout.ObjectField("DLL 清单", list, typeof(TextAsset), false) as TextAsset;
        }
    }

    private void ProcessDlls(string hotfixFolder, string aotFolder)
    {
        try
        {
            var output = OutputFolder;
            if (Directory.Exists(output) && Array.Exists(Directory.GetDirectories(output), HasNestedDllAssets))
                throw new InvalidOperationException("Codes 子目录仍有 DLL 资源。请先将这些备份移出 YooAsset 的收集目录，再更新根目录中的 DLL。");
            var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var missing = new List<string>();
            CollectSources(_hotfixDllList, hotfixFolder, "热更 DLL", sources, missing);
            CollectSources(_aotDllList, aotFolder, "AOT 补充元数据", sources, missing);
            if (missing.Count > 0)
                throw new FileNotFoundException("缺少以下源文件，输出目录未修改：\n" + string.Join("\n", missing));

            var obsolete = new List<string>();
            if (_removeObsoleteDlls && Directory.Exists(output))
            {
                foreach (var path in Directory.GetFiles(output, "*.dll.bytes"))
                {
                    if (!sources.ContainsKey(Path.GetFileName(path)))
                        obsolete.Add(path);
                }
            }

            if (!EditorUtility.DisplayDialog("确认输出", $"复制 {sources.Count} 个 DLL，移除 {obsolete.Count} 个旧 DLL 资源。\n{output}", "开始处理", "取消"))
                return;

            WriteOutput(output, sources, obsolete);
            AssetDatabase.Refresh();
            EditorPrefs.SetBool(RemoveObsoleteKey, _removeObsoleteDlls);
            SaveList(HotfixListGuidKey, _hotfixDllList);
            SaveList(AotListGuidKey, _aotDllList);
            EditorUtility.DisplayDialog("处理完成", $"已复制 {sources.Count} 个 DLL 资源。\n{output}", "确定");
        }
        catch (Exception exception)
        {
            Debug.LogError($"DLL 处理失败：{exception.Message}");
            EditorUtility.DisplayDialog("DLL 处理失败", exception.Message, "确定");
        }
    }

    // Used by the offline builder and batch builds. Validate both lists before touching Codes.
    public static void StageForBuild(BuildTarget target, bool builtin = true)
    {
        const string config = "Assets/ResourceAssets/Config/";
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var missing = new List<string>();
        CollectSources(AssetDatabase.LoadAssetAtPath<TextAsset>(config + "HotUpdateDLLText.txt"),
            SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target), "热更新", sources, missing);
        // A patch must retain the metadata shipped with this player, even after another local player build.
        var aotSources = builtin ? sources : new Dictionary<string, string>(sources, StringComparer.OrdinalIgnoreCase);
        CollectSources(AssetDatabase.LoadAssetAtPath<TextAsset>(config + "AOTDLLText.txt"),
            builtin ? SettingsUtil.GetAssembliesPostIl2CppStripDir(target) : OutputFolder, "AOT", aotSources, missing,
            builtin ? "" : ".bytes");
        if (missing.Count > 0) throw new FileNotFoundException(string.Join(Environment.NewLine, missing));
        if (Directory.Exists(OutputFolder) && Array.Exists(Directory.GetDirectories(OutputFolder), HasNestedDllAssets))
            throw new InvalidOperationException("Codes 子目录中有重复 DLL 资源");
        WriteOutput(OutputFolder, sources, new List<string>());
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static bool HasNestedDllAssets(string directory)
    {
        using var files = Directory.EnumerateFiles(directory, "*.dll.bytes", SearchOption.AllDirectories).GetEnumerator();
        return files.MoveNext();
    }

    private static void CollectSources(TextAsset list, string folder, string label, Dictionary<string, string> sources, List<string> missing, string suffix = "")
    {
        if (list == null)
            throw new InvalidOperationException($"请选择{label}清单。");

        var count = sources.Count;
        using var reader = new StringReader(list.text);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var name = line.Trim();
            if (name.Length == 0 || name.StartsWith("//", StringComparison.Ordinal))
                continue;

            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"{label}清单包含无效的 DLL 文件名：{name}");

            var source = Path.Combine(folder, name + suffix);
            if (sources.ContainsKey(name + ".bytes"))
                throw new InvalidOperationException($"DLL 清单中重复列出了 {name}。");

            sources.Add(name + ".bytes", source);
            if (!File.Exists(source))
                missing.Add($"{label}：{source}");
        }

        if (sources.Count == count)
            throw new InvalidOperationException($"{label}清单没有列出任何 DLL。");
    }

    private static void WriteOutput(string output, Dictionary<string, string> sources, List<string> obsolete)
    {
        Directory.CreateDirectory(output);
        var staging = Path.Combine(output, ".dll-processor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        var applied = new Stack<(string Destination, string Backup)>();
        var keepStaging = false;
        try
        {
            foreach (var source in sources)
                File.Copy(source.Value, Path.Combine(staging, source.Key));

            foreach (var name in sources.Keys)
            {
                var destination = Path.Combine(output, name);
                var stagedFile = Path.Combine(staging, name);
                var backup = File.Exists(destination) ? Path.Combine(staging, Guid.NewGuid().ToString("N")) : null;
                if (backup != null)
                    File.Replace(stagedFile, destination, backup);
                else
                    File.Move(stagedFile, destination);
                applied.Push((destination, backup));
            }

            foreach (var path in obsolete)
            {
                var backup = Path.Combine(staging, Guid.NewGuid().ToString("N"));
                File.Move(path, backup);
                applied.Push((path, backup));
            }
        }
        catch (Exception exception)
        {
            try
            {
                foreach (var change in applied)
                {
                    if (change.Backup == null)
                        File.Delete(change.Destination);
                    else if (File.Exists(change.Destination))
                        File.Replace(change.Backup, change.Destination, null);
                    else
                        File.Move(change.Backup, change.Destination);
                }
            }
            catch (Exception rollbackException)
            {
                keepStaging = true;
                throw new IOException($"写入失败：{exception.Message}\n恢复失败：{rollbackException.Message}\n备份位于：{staging}", rollbackException);
            }
            throw;
        }
        finally
        {
            if (!keepStaging)
            {
                try
                {
                    foreach (var path in Directory.GetFiles(staging))
                        File.Delete(path);
                    Directory.Delete(staging);
                }
                catch (IOException exception)
                {
                    Debug.LogWarning($"无法清理临时目录 {staging}：{exception.Message}");
                }
                catch (UnauthorizedAccessException exception)
                {
                    Debug.LogWarning($"无法清理临时目录 {staging}：{exception.Message}");
                }
            }
        }
    }

    private static TextAsset LoadList(string key, string defaultName)
    {
        var path = AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(key, ""));
        var savedList = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        return savedList != null ? savedList : AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/ResourceAssets/Config/{defaultName}.txt");
    }

    private static void SaveList(string key, TextAsset list)
    {
        EditorPrefs.SetString(key, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(list)));
    }
}
#endif
