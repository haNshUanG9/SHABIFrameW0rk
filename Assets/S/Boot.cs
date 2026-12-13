using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using HybridCLR;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

public class Boot : MonoBehaviour
{
    public EPlayMode PlayMode = EPlayMode.EditorSimulateMode;

    [Tooltip("HostPlayMode 的 HTTPS 资源目录，直接包含 DefaultPackage.version")]
    public string PatchRoot = "";

    private void Awake()
    {
        Application.targetFrameRate = 60;
        Application.runInBackground = true;
        DontDestroyOnLoad(gameObject);
    }

    private IEnumerator Start()
    {
        YooAssets.Initialize();

        var playMode = PlayMode;
#if !UNITY_EDITOR
        if (playMode == EPlayMode.EditorSimulateMode)
        {
#if UNITY_WEBGL
            playMode = EPlayMode.WebPlayMode;
#else
            playMode = EPlayMode.OfflinePlayMode;
#endif
        }
#endif
        Debug.Log($"资源系统运行模式：{playMode}");

        var prefab = Resources.Load<PatchWindow>("UI/PatchWindow");
        var window = Instantiate(prefab, FindObjectOfType<Canvas>().transform);
        var package = YooAssets.CreatePackage(PackageAssets.PackageName);
        var root = (PatchRoot ?? string.Empty).TrimEnd('/');
        if (playMode == EPlayMode.HostPlayMode &&
            (!Uri.TryCreate(root, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
        {
            window.SetStatus("请配置 HTTPS 热更新资源目录");
            yield break;
        }
        PlayerBaseline baseline = null;
        if (playMode != EPlayMode.EditorSimulateMode)
        {
            try { baseline = PlayerBaseline.Parse(Resources.Load<TextAsset>(PlayerBaseline.Resource)); }
            catch (Exception error)
            {
                Debug.LogException(error);
                window.SetStatus(error.Message);
                yield break;
            }
        }
        var patch = new PatchOperation(package, window, root);
        yield return patch.Run(playMode, baseline);
        if (patch.Incompatible) yield break;

#if !UNITY_EDITOR
        if (playMode != EPlayMode.EditorSimulateMode)
        {
            window.SetStatus("加载热更新程序集");
            var loading = LoadAssemblies(baseline);
            yield return new WaitUntil(() => loading.IsCompleted);
            if (loading.IsFaulted)
            {
                var exception = loading.Exception.GetBaseException();
                Debug.LogException(exception);
                window.SetStatus($"加载热更新程序集失败：{exception.Message}");
                yield break;
            }
        }

#endif
        window.SetStatus("加载入口场景");
        var enter = PackageAssets.LoadSceneAsync("Enter").AsTask();
        yield return new WaitUntil(() => enter.IsCompleted);
        if (enter.IsFaulted)
        {
            var error = enter.Exception.GetBaseException();
            Debug.LogException(error);
            if (window) window.SetStatus(error.Message);
        }
        // The Boot scene owns the patch canvas and unloads it on success.
    }

    private static async Task LoadAssemblies(PlayerBaseline baseline)
    {
        baseline.CheckLists(await ReadAssemblyList("AOTDLLText"), await ReadAssemblyList("HotUpdateDLLText"));
        for (int i = 0; i < baseline.aot.Length; i++)
        {
            var name = baseline.aot[i];
            var bytes = await ReadAsset(name, asset => asset.bytes);
            baseline.CheckMetadata(i, bytes);
            var result = RuntimeApi.LoadMetadataForAOTAssembly(bytes, HomologousImageMode.SuperSet);
            if (result != LoadImageErrorCode.OK)
                throw new InvalidOperationException($"{name} 补充元数据失败：{result}");
        }

        foreach (var name in baseline.hot)
            Assembly.Load(await ReadAsset(name, asset => asset.bytes));
    }

    private static Task<string[]> ReadAssemblyList(string address)
    {
        return ReadAsset(address, asset => PlayerBaseline.ReadList(asset.text));
    }

    private static async Task<T> ReadAsset<T>(string address, Func<TextAsset, T> read)
    {
        using var lease = await PackageAssets.LoadAsync<TextAsset>(address);
        return read(lease.Asset);
    }
}
