using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class ResourcesManager : Manager<ResourcesManager>
{
    private readonly List<(GameObject root, AssetRef<GameObject> owner)> instances = new();
    public int TrackedInstances => instances.Count;

    public string Version => PackageAssets.Version;

    public UniTask<AssetRef<T>> LoadAsync<T>(string address, CancellationToken token = default) where T : Object =>
        PackageAssets.LoadAsync<T>(address, token);

    public async UniTask ReadLinesAsync(string address, Action<string> handle, CancellationToken token = default)
    {
        if (handle == null) throw new ArgumentNullException(nameof(handle));
        using var lease = await LoadAsync<TextAsset>(address, token);
        using var reader = new System.IO.StringReader(lease.Asset.text);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            token.ThrowIfCancellationRequested();
            handle(line);
        }
    }

    private Transform staging;

    public UniTask<GameObject> InstantiateAsync(string address, Transform parent = null, CancellationToken token = default) =>
        CreateAsync(address, parent, token, false);

    internal UniTask<GameObject> InstantiateInactiveAsync(string address, Transform parent, CancellationToken token = default) =>
        CreateAsync(address, parent, token, true);

    private async UniTask<GameObject> CreateAsync(string address, Transform parent, CancellationToken token, bool inactive)
    {
        var asset = await LoadAsync<GameObject>(address, token);
        GameObject root = null;
        try
        {
            token.ThrowIfCancellationRequested();
            if (!this || (!ReferenceEquals(parent, null) && !parent)) throw new OperationCanceledException();
            if (inactive)
            {
                // Instantiating an active prefab directly would run OnEnable before binding/reset.
                if (!staging)
                {
                    staging = new GameObject("Inactive").transform;
                    staging.gameObject.SetActive(false);
                    staging.SetParent(transform, false);
                }
                root = Instantiate(asset.Asset, staging, false);
                root.SetActive(false);
                root.transform.SetParent(parent, false);
            }
            else root = Instantiate(asset.Asset, parent, false);
            instances.Add((root, asset));
            return root;
        }
        catch
        {
            if (root) Destroy(root);
            asset.Dispose();
            throw;
        }
    }

    // Unity never sends OnDestroy to an object that has never been active.
    private void LateUpdate()
    {
        for (int i = instances.Count - 1; i >= 0; --i)
        {
            if (instances[i].root) continue;
            instances[i].owner.Dispose();
            instances[i] = instances[instances.Count - 1];
            instances.RemoveAt(instances.Count - 1);
        }
    }

    private void OnDestroy()
    {
        foreach (var item in instances) item.owner.Dispose();
        instances.Clear();
    }

    internal UniTask LoadSceneAsync(string address, Action<float> report) =>
        PackageAssets.LoadSceneAsync(address, report);

    public UniTask UnloadUnusedAsync() => PackageAssets.UnloadUnusedAsync();
}
