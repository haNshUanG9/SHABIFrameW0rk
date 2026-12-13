using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class PlayerBaselineChecks
{
    [MenuItem("MyFrameWork/验证热更首包基线")]
    public static void Run()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var baseline = FrameworkBuild.VerifyBaseline(target);
        if (!baseline.Accepts(baseline.version) || !baseline.Accepts("next-for-" + baseline.version) ||
            baseline.Accepts("other") || baseline.Accepts("next-for-other") || baseline.Accepts(null))
            throw new BuildFailedException("首包版本检查失败");
        ExpectInvalid(() => baseline.CheckMetadata(0, new byte[] { 1 }), "错误的 AOT 文件");
        ExpectInvalid(() => baseline.CheckLists(baseline.aot, new[] { "Other.dll" }), "错误的程序集清单");
        var other = target == BuildTarget.Android ? BuildTarget.StandaloneWindows64 : BuildTarget.Android;
        bool rejected = false;
        try { FrameworkBuild.VerifyBaseline(other); }
        catch (BuildFailedException) { rejected = true; }
        if (!rejected) throw new BuildFailedException("误接受其他平台的首包");
        Debug.Log($"首包检查通过 {baseline.version}，已拒绝不匹配的平台、版本、清单和 AOT 文件");
    }

    private static void ExpectInvalid(Action action, string label)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new BuildFailedException($"误接受{label}");
    }
}
