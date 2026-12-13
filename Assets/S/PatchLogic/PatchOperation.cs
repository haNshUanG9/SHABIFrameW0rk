using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YooAsset;

internal sealed class PatchOperation
{
    private readonly ResourcePackage _package;
    private readonly PatchWindow _window;

    private readonly string _root;
    public PatchOperation(ResourcePackage package, PatchWindow window, string root)
    {
        _package = package;
        _window = window;
        _root = root;
    }

    public bool Incompatible { get; private set; }

    public IEnumerator Run(EPlayMode playMode, PlayerBaseline baseline)
    {
        yield return RunStep("初始化资源包", () => _package.InitializePackageAsync(CreateOptions(playMode)));

        RequestPackageVersionOperation version = null;
        yield return RunStep("获取资源版本", () => version = _package.RequestPackageVersionAsync());
        if (baseline != null && !baseline.Accepts(version.PackageVersion))
        {
            Incompatible = true;
            const string message = "资源版本与客户端不兼容，请安装匹配的新客户端";
            Debug.LogWarning($"{message}。首包 {baseline.version}，资源 {version.PackageVersion}");
            _window.SetStatus(message);
            yield break;
        }
        yield return RunStep("加载资源清单", () => _package.LoadPackageManifestAsync(
            new LoadPackageManifestOptions(version.PackageVersion, 60)));

        while (true)
        {
            var downloader = _package.CreateResourceDownloader(new ResourceDownloaderOptions(10, 3));
            if (downloader.TotalDownloadCount == 0)
                yield break;

            yield return _window.Confirm($"发现 {downloader.TotalDownloadCount} 个更新文件，共 {downloader.TotalDownloadBytes / 1048576f:F1} MB。");
            _window.SetStatus("下载资源");
            downloader.DownloadProgressChanged += _window.ShowDownloadProgress;
            downloader.StartDownload();
            yield return downloader;
            downloader.DownloadProgressChanged -= _window.ShowDownloadProgress;

            if (downloader.Status == EOperationStatus.Succeeded)
                break;

            Debug.LogWarning(downloader.Error);
            yield return _window.Confirm($"下载失败。点击确定重试。\n{downloader.Error}");
        }

        _window.SetStatus("清理过期资源");
        var cleanup = _package.ClearCacheAsync(new ClearCacheOptions(ClearCacheMethods.ClearUnusedBundleFiles));
        yield return cleanup;
        if (cleanup.Status != EOperationStatus.Succeeded)
            Debug.LogWarning(cleanup.Error);
    }

    private IEnumerator RunStep(string status, Func<AsyncOperationBase> start)
    {
        while (true)
        {
            _window.SetStatus(status);
            AsyncOperationBase operation = null;
            string error = null;
            try
            {
                operation = start();
            }
            catch (Exception exception)
            {
                error = exception.Message;
            }

            if (operation != null)
            {
                yield return operation;
                if (operation.Status == EOperationStatus.Succeeded)
                    yield break;
                error = operation.Error;
            }

            Debug.LogWarning($"{status}失败：{error}");
            yield return _window.Confirm($"{status}失败。点击确定重试。\n{error}");
        }
    }

    private InitializePackageOptions CreateOptions(EPlayMode playMode)
    {
        switch (playMode)
        {
#if UNITY_EDITOR
            case EPlayMode.EditorSimulateMode:
                var build = EditorSimulateBuildInvoker.Build(_package.PackageName, (int)EBundleType.VirtualAssetBundle);
                return new EditorSimulateModeOptions
                {
                    EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(build.PackageRootDirectory)
                };
#endif
            case EPlayMode.OfflinePlayMode:
                return new OfflinePlayModeOptions
                {
                    BuiltinFileSystemParameters = FileSystemParameters.CreateDefaultBuiltinFileSystemParameters()
                };
            case EPlayMode.HostPlayMode:
                return new HostPlayModeOptions
                {
                    BuiltinFileSystemParameters = FileSystemParameters.CreateDefaultBuiltinFileSystemParameters(),
                    CacheFileSystemParameters = FileSystemParameters.CreateDefaultSandboxFileSystemParameters(new RemoteService(_root))
                };
            case EPlayMode.WebPlayMode:
                return new WebPlayModeOptions
                {
                    WebServerFileSystemParameters = FileSystemParameters.CreateDefaultWebServerFileSystemParameters()
                };
            default:
                throw new ArgumentOutOfRangeException(nameof(playMode), playMode, "请选择有效的资源运行模式。");
        }
    }

    private sealed class RemoteService : IRemoteService
    {
        private readonly string root;
        public RemoteService(string root) => this.root = root;
        public IReadOnlyList<string> GetRemoteUrls(string fileName)
        {
            return new[] { $"{root}/{fileName}" };
        }
    }
}
