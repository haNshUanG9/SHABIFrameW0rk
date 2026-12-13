using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using YooAsset.Editor;

public sealed class FrameworkBuildWindow : EditorWindow
{
    private PlayerBaseline _baseline;
    private string _baselineError;
    private bool _busy;
    private bool _showAdvanced;
    private Vector2 _scroll;
    [SerializeField] private string _message;
    [SerializeField] private MessageType _messageType;
    [SerializeField] private string _output;

    [MenuItem("MyFrameWork/热更新构建窗口", false, 1)]
    public static void Open()
    {
        var window = GetWindow<FrameworkBuildWindow>("热更新构建");
        window.minSize = new Vector2(440, 340);
    }

    private void OnEnable() => RefreshBaseline();
    private void OnProjectChange() => RefreshBaseline();

    private void RefreshBaseline()
    {
        try
        {
            _baseline = PlayerBaseline.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(FrameworkBuild.BaselinePath));
            _baselineError = null;
        }
        catch (Exception error)
        {
            _baseline = null;
            _baselineError = error.Message;
        }
        Repaint();
    }

    private static bool EditorBusy => EditorApplication.isPlayingOrWillChangePlaymode ||
        EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer;

    private void OnGUI()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var group = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));
        var backend = PlayerSettings.GetScriptingBackend(group);
        using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
        _scroll = scroll.scrollPosition;
        using var content = new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins);
        EditorGUILayout.LabelField("DefaultPackage", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("当前平台", $"{target}  /  {backend}");
        if (_baseline != null)
        {
            EditorGUILayout.LabelField("首包版本", EditorStyles.miniBoldLabel);
            EditorGUILayout.SelectableLabel(_baseline.version, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            EditorGUILayout.LabelField("程序集", $"热更 {_baseline.hot.Length} 个    AOT {_baseline.aot.Length} 个");
            if (_baseline.platform != target.ToString())
                EditorGUILayout.HelpBox($"当前首包属于 {_baseline.platform}，请切回对应平台。", MessageType.Warning);
        }
        else
            EditorGUILayout.HelpBox(_baselineError, MessageType.Warning);

        EditorGUILayout.Space(8);
        if (EditorBusy) EditorGUILayout.HelpBox("请先退出播放模式并等待编译、导入或构建结束。", MessageType.Info);
        using (new EditorGUI.DisabledScope(_busy || EditorBusy))
        {
            using (new EditorGUI.DisabledScope(_baseline?.platform != target.ToString()))
            {
                if (GUILayout.Button("一键构建热更补丁", GUILayout.Height(36)))
                    Run("热更补丁构建", FrameworkBuild.BuildPatch);
            }
            EditorGUILayout.LabelField("沿用当前首包 AOT，只生成本地资源包。联网更新需要首包已配置 HostPlayMode 和 HTTPS 资源地址。", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("验证首包基线"))
                    Run("首包基线验证", PlayerBaselineChecks.Run, false);
                var root = BundleBuilderHelper.GetDefaultBuildOutputRoot();
                using (new EditorGUI.DisabledScope(!Directory.Exists(root)))
                    if (GUILayout.Button("打开构建根目录")) EditorUtility.OpenWithDefaultApp(root);
            }

            EditorGUILayout.Space(8);
            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "首包与手动工具", true);
            if (_showAdvanced)
            {
                EditorGUILayout.HelpBox("首包和离线资源都会重建基线。日常热更只需点击上方的补丁按钮。", MessageType.Warning);
                bool windows = target == BuildTarget.StandaloneWindows64;
                bool il2cpp = backend == ScriptingImplementation.IL2CPP;
                if (!windows || !il2cpp)
                    EditorGUILayout.LabelField("生成离线资源需要 IL2CPP。构建 Windows 首包还需切换到 Windows x64。", EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUI.DisabledScope(!windows || !il2cpp))
                    if (GUILayout.Button("构建 Windows x64 首包")) ConfirmRebuild("构建 Windows x64 首包", FrameworkBuild.BuildWindows);
                using (new EditorGUI.DisabledScope(!il2cpp))
                    if (GUILayout.Button("仅生成热更新代码和离线资源")) ConfirmRebuild("生成离线资源", FrameworkBuild.BuildOffline);
                if (GUILayout.Button("手动处理 DLL…")) DLLProcessor.ShowWindow();
            }
        }

        if (string.IsNullOrEmpty(_message)) return;
        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(_message, _messageType);
        if (!string.IsNullOrEmpty(_output))
        {
            EditorGUILayout.LabelField(_output, EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUI.DisabledScope(!Directory.Exists(_output)))
                if (GUILayout.Button("打开本次输出目录")) EditorUtility.OpenWithDefaultApp(_output);
        }
    }

    private void ConfirmRebuild(string title, Action build)
    {
        if (EditorUtility.DisplayDialog(title, "将替换当前首包基线和内置资源。后续补丁会绑定到新基线。", "继续构建", "取消"))
            Run(title, build);
    }

    private void Run(string title, Action action, bool build = true)
    {
        if (_busy || EditorBusy) return;
        _busy = true;
        _output = null;
        _message = title + "中…";
        _messageType = MessageType.Info;
        // Leave the IMGUI event before the build imports assets or opens progress UI.
        EditorApplication.delayCall += () =>
        {
            if (!this) return;
            try
            {
                if (EditorBusy) throw new InvalidOperationException("编辑器忙，请稍后重试。");
                var timer = System.Diagnostics.Stopwatch.StartNew();
                action();
                if (build) _output = FrameworkBuild.LastOutputDirectory;
                _message = $"{title}成功，用时 {timer.Elapsed.TotalSeconds:F1} 秒。";
            }
            catch (Exception error)
            {
                _message = $"{title}失败。{error.Message}";
                _messageType = MessageType.Error;
                Debug.LogException(error);
            }
            finally
            {
                _busy = false;
                RefreshBaseline();
            }
        };
    }
}
