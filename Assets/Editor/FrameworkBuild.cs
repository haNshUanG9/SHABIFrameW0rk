using System;
using System.IO;
using System.Linq;
using HybridCLR;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using YooAsset;
using YooAsset.Editor;

public static class FrameworkBuild
{
    internal static string LastOutputDirectory { get; private set; }

    [MenuItem("MyFrameWork/生成热更新代码和离线资源")]
    public static void BuildOffline()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var group = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));
        if (PlayerSettings.GetScriptingBackend(group) != ScriptingImplementation.IL2CPP)
            throw new BuildFailedException("请先将当前平台的 Scripting Backend 设置为 IL2CPP");
        HybridCLR.Commands.PrebuildCommand.GenerateAll();
        StageAndBundle(target, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
    }

    [MenuItem("MyFrameWork/生成热更补丁（沿用首包 AOT）")]
    public static void BuildPatch()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        HybridCLR.Commands.CompileDllCommand.CompileDll(target);
        StageAndBundle(target, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"), false);
    }

    [MenuItem("MyFrameWork/构建 Windows x64 首包")]
    public static void BuildWindows()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        if (EditorUserBuildSettings.activeBuildTarget != target) throw new BuildFailedException("请先切换到 Windows x64");
        BuildOffline();
        var baseline = VerifyBaseline(target);
        var folder = Path.Combine(BundleBuilderHelper.GetDefaultBuildOutputRoot(), "Win64-" + baseline.version);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Boot.unity" },
            target = target,
            locationPathName = Path.Combine(folder, "Demo.exe")
        });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new BuildFailedException($"Windows 客户端构建失败，错误数 {report.summary.totalErrors}");
        LastOutputDirectory = folder;
        Debug.Log($"Windows 首包已生成 {folder}");
    }

    internal const string BaselinePath = "Assets/Resources/" + PlayerBaseline.Resource + ".json";
    private static byte[] Metadata(string name) => File.ReadAllBytes("Assets/ResourceAssets/Codes/" + name + ".bytes");
    private static string[] Names(string list) => PlayerBaseline.ReadList(File.ReadAllText("Assets/ResourceAssets/Config/" + list + ".txt"));

    public static PlayerBaseline VerifyBaseline(BuildTarget target)
    {
        var baseline = PlayerBaseline.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(BaselinePath));
        if (baseline.platform != target.ToString()) throw new BuildFailedException($"首包平台为 {baseline.platform}，当前为 {target}");
        baseline.CheckLists(Names("AOTDLLText"), Names("HotUpdateDLLText"));
        for (int i = 0; i < baseline.aot.Length; i++) baseline.CheckMetadata(i, Metadata(baseline.aot[i]));
        var versionFile = Path.Combine(BundleBuilderHelper.GetStreamingAssetsRoot(), "DefaultPackage", "DefaultPackage.version");
        if (File.ReadAllText(versionFile).Trim() != baseline.version) throw new BuildFailedException("内置资源版本与首包基线不一致");
        return baseline;
    }

    private static string ArchivePath(PlayerBaseline baseline) => Path.Combine(
        BundleBuilderHelper.GetDefaultBuildOutputRoot(), baseline.platform, "PlayerBaselines", baseline.version);

    private static void CheckPatch(BuildTarget target, PlayerBaseline baseline)
    {
        string archive = ArchivePath(baseline);
        if (!Directory.Exists(archive)) throw new BuildFailedException($"缺少首包裁剪程序集 {archive}");
        for (int i = 0; i < baseline.aot.Length; i++)
            baseline.CheckMetadata(i, File.ReadAllBytes(Path.Combine(archive, baseline.aot[i])));
        var checker = new HybridCLR.HotUpdate.MissingMetadataChecker(archive,
            baseline.hot.Select(name => Path.GetFileNameWithoutExtension(name)));
        foreach (var name in baseline.hot)
        {
            var path = Path.Combine(SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target), name);
            if (!checker.Check(path)) throw new BuildFailedException($"{name} 引用了首包中缺失的 AOT 成员，请重新构建首包");
        }
    }

    public static void StageAndBundle(BuildTarget target, string version, bool builtin = true)
    {
        const string package = "DefaultPackage";
        if (builtin) version += "-" + target + "-" + Guid.NewGuid().ToString("N").Substring(0, 12);
        else
        {
            var baseline = VerifyBaseline(target);
            CheckPatch(target, baseline);
            version += "-for-" + baseline.version;
        }
        DLLProcessor.StageForBuild(target, builtin);
        var options = new ScriptableBuildParameters
        {
            BuildOutputRoot = BundleBuilderHelper.GetDefaultBuildOutputRoot(),
            BundledFileRoot = BundleBuilderHelper.GetStreamingAssetsRoot(),
            BuildPipeline = "ScriptableBuildPipeline",
            BuildBundleType = (int)EBundleType.AssetBundle,
            BuildTarget = target,
            PackageName = package,
            PackageVersion = version,
            EnableSharePackRule = true,
            VerifyBuildingResult = true,
            BundledCopyOption = builtin ? EBundledCopyOption.OnlyCopyAll : EBundledCopyOption.None,
            BuiltinShadersBundleName = DefaultBundlePackRule.CreateShadersPackRuleResult()
                .GetBundleName(package, BundleCollectorSettingData.Setting.UniqueBundleName)
        };
        var result = new ScriptableBuildPipeline().Run(options, true);
        if (!result.Success) throw new BuildFailedException($"{result.FailedTask} {result.ErrorInfo}");
        if (builtin)
        {
            var names = Names("AOTDLLText");
            var baseline = new PlayerBaseline
            {
                platform = target.ToString(), version = version, aot = names, hot = Names("HotUpdateDLLText"),
                hashes = names.Select(name => PlayerBaseline.Hash(Metadata(name))).ToArray()
            };
            var archive = ArchivePath(baseline);
            Directory.CreateDirectory(archive);
            foreach (var path in Directory.GetFiles(SettingsUtil.GetAssembliesPostIl2CppStripDir(target), "*.dll"))
                File.Copy(path, Path.Combine(archive, Path.GetFileName(path)));
            File.WriteAllText(BaselinePath, JsonUtility.ToJson(baseline, true));
            File.Copy(BaselinePath, Path.Combine(archive, Path.GetFileName(BaselinePath)));
            AssetDatabase.ImportAsset(BaselinePath, ImportAssetOptions.ForceSynchronousImport);
            VerifyBaseline(target);
        }
        LastOutputDirectory = result.OutputPackageDirectory;
        Debug.Log($"资源包已生成 {result.OutputPackageDirectory}");
    }
}
