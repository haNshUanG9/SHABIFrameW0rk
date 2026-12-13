using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YooAsset;
using YooAsset.Editor;

internal sealed class YooAssetOfflineExport : AssetPostprocessor
{
    private const string PackageName = "DefaultPackage";
    private const string CatalogBinaryName = "BuiltinCatalog.bytes";
    private const string CatalogJsonName = "BuiltinCatalog.json";

    [Serializable]
    private sealed class Catalog
    {
        public string PackageName;
        public string PackageVersion;
        public Entry[] Entries;
    }

    [Serializable]
    private sealed class Entry
    {
        public string FileName;
    }

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
        string[] movedAssets, string[] movedFromAssetPaths)
    {
        var builtinDirectory = Path.Combine(BundleBuilderHelper.GetStreamingAssetsRoot(), PackageName);
        var sourceBinary = Path.Combine(builtinDirectory, CatalogBinaryName);
        var assetPath = $"Assets/StreamingAssets/{YooAssetConfiguration.GetYooFolderName()}/{PackageName}/{CatalogBinaryName}";
        if (!importedAssets.Contains(assetPath))
            return;

        // YooAsset imports the catalog after copying the built-in files and writing the build report.
        try
        {
            CopyCatalogToExport(builtinDirectory, sourceBinary);
        }
        catch (IOException exception)
        {
            Debug.LogError($"YooAsset 内置索引复制失败：{exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"YooAsset 内置索引复制失败：{exception.Message}");
        }
    }

    private static void CopyCatalogToExport(string builtinDirectory, string sourceBinary)
    {
        var versionFileName = YooAssetConfiguration.GetPackageVersionFileName(PackageName);
        var sourceVersion = Path.Combine(builtinDirectory, versionFileName);
        var sourceJson = Path.Combine(builtinDirectory, CatalogJsonName);
        if (!File.Exists(sourceVersion) || !File.Exists(sourceJson))
            return;

        var version = File.ReadAllText(sourceVersion).Trim();
        if (string.IsNullOrEmpty(version) || version == "." || version == ".." || Path.GetFileName(version) != version)
            return;

        var target = EditorUserBuildSettings.activeBuildTarget;
        var exportDirectory = Path.Combine(BundleBuilderHelper.GetDefaultBuildOutputRoot(),
            target.ToString(), PackageName, version);
        var exportVersion = Path.Combine(exportDirectory, versionFileName);
        var exportReport = Path.Combine(exportDirectory, YooAssetConfiguration.GetBuildReportFileName(PackageName, version));
        if (!File.Exists(exportVersion) || File.ReadAllText(exportVersion).Trim() != version || !File.Exists(exportReport))
            return;

        var manifestName = YooAssetConfiguration.GetManifestBinaryFileName(PackageName, version);
        var sourceManifest = Path.Combine(builtinDirectory, manifestName);
        var exportManifest = Path.Combine(exportDirectory, manifestName);
        if (!File.Exists(sourceManifest) || !File.Exists(exportManifest) ||
            !File.ReadAllBytes(sourceManifest).SequenceEqual(File.ReadAllBytes(exportManifest)))
            return;

        var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(sourceJson));
        var report = BuildReport.Deserialize(File.ReadAllText(exportReport));
        if (catalog?.Entries == null || catalog.PackageName != PackageName || catalog.PackageVersion != version ||
            report?.BundleInfos == null || report.Summary.BuildTarget != target)
            return;

        var indexedFiles = new HashSet<string>(catalog.Entries.Select(entry => entry.FileName));
        var bundleNames = report.BundleInfos.Select(bundle => bundle.FileName);
        if (!indexedFiles.SetEquals(bundleNames))
        {
            Debug.LogWarning($"YooAsset {version} 的内置索引未覆盖全部 Bundle，无法作为完整离线包使用。请在构建时选择 OnlyCopyAll 或 ClearAndCopyAll。");
            return;
        }

        File.Copy(sourceJson, Path.Combine(exportDirectory, CatalogJsonName), true);
        File.Copy(sourceBinary, Path.Combine(exportDirectory, CatalogBinaryName), true);
        Debug.Log($"YooAsset 已将 {version} 的内置索引写入导出目录：{exportDirectory}");
    }
}

