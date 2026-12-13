using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;
using Object = UnityEngine.Object;

[assembly: InternalsVisibleTo("Assembly-CSharp")]
[assembly: InternalsVisibleTo("MyFrameWork")]

public sealed class AssetRef<T> : IDisposable where T : Object
{
    private AssetHandle handle;
    public T Asset => handle != null ? (T)handle.AssetObject : throw new ObjectDisposedException(typeof(T).Name);
    internal AssetRef(AssetHandle handle) => this.handle = handle;
    public void Dispose()
    {
        var previous = handle;
        handle = null;
        if (previous != null && previous.IsValid) previous.Release();
    }
}

// Boot reads the hot-update DLLs before MyFrameWork is available.
internal static class PackageAssets
{
    internal const string PackageName = "DefaultPackage";
    internal static string Version => Package().GetPackageVersion();

    private static ResourcePackage Package()
    {
        if (!YooAssets.TryGetPackage(PackageName, out var package) ||
            package.InitializeStatus != EOperationStatus.Succeeded)
            throw new InvalidOperationException("DefaultPackage 尚未初始化，请从 Boot 启动");
        return package;
    }

    internal static async UniTask<AssetRef<T>> LoadAsync<T>(string address, CancellationToken token = default) where T : Object
    {
        token.ThrowIfCancellationRequested();
        var package = Package();
        if (string.IsNullOrWhiteSpace(address) || !package.IsLocationValid(address))
            throw new ArgumentException($"DefaultPackage 无此地址 {address}");
        var handle = package.LoadAssetAsync<T>(address);
        try
        {
            // Let YooAsset finish shared IO before releasing this caller's handle.
            await handle;
            token.ThrowIfCancellationRequested();
            if (handle.Status != EOperationStatus.Succeeded || !(handle.AssetObject is T))
                throw new InvalidOperationException($"加载 {address} ({typeof(T).Name}) 失败 {handle.Error}");
            return new AssetRef<T>(handle);
        }
        catch
        {
            if (handle.IsValid) handle.Release();
            throw;
        }
    }

    private static void Report(Action<float> report, float progress)
    {
        try { report?.Invoke(progress); }
        catch (Exception error) { Debug.LogException(error); }
    }

    internal static async UniTask LoadSceneAsync(string address, Action<float> report = null)
    {
        var package = Package();
        if (!package.IsLocationValid(address)) throw new ArgumentException($"场景未收集 {address}");
        var scene = package.LoadSceneAsync(address, LoadSceneMode.Single);
        while (!scene.IsDone)
        {
            Report(report, scene.Progress);
            await UniTask.Yield();
        }
        // Successful Single scene handles belong to YooAsset until the next unload.
        if (scene.Status == EOperationStatus.Succeeded)
        {
            Report(report, 1f);
            return;
        }
        var error = scene.Error;
        scene.Release();
        throw new InvalidOperationException($"场景 {address} 加载失败 {error}");
    }

    internal static async UniTask UnloadUnusedAsync() => await Package().UnloadUnusedAssetsAsync();
}
