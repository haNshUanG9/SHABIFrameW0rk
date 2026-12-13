using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum UILayer { Base, Middle, Top }

public sealed class UISystem : MonoBehaviour
{
    [SerializeField] private Transform baseLayer, middleLayer, topLayer;
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly List<Entry> history = new();
    private bool shuttingDown;
    private int visibilityVersion;

    private sealed class Entry
    {
        public string Address;
        public Transform Parent;
        public UILayer Layer;
        public bool BlockBack;
        public GameObject Root;
        public ControlBehaviour Controller;
        public readonly CancellationTokenSource Cancellation = new();
        public readonly UniTaskCompletionSource<ControlBehaviour> Ready = new();
        public bool Loaded, Closed;
    }

    public async UniTask<ControlBehaviour> OpenAsync(string address, UILayer layer = UILayer.Base, bool blockBack = false)
    {
        if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("UI 地址不能为空", nameof(address));
        if (shuttingDown) throw new ObjectDisposedException(nameof(UISystem));
        if (!entries.TryGetValue(address, out var entry))
        {
            var parent = layer switch
            {
                UILayer.Base => baseLayer, UILayer.Middle => middleLayer, UILayer.Top => topLayer,
                _ => throw new ArgumentOutOfRangeException(nameof(layer))
            };
            if (!parent) throw new InvalidOperationException($"UISystem 缺少 {layer} 层");
            entry = new Entry { Address = address, Parent = parent, Layer = layer, BlockBack = blockBack };
            entries.Add(address, entry);
            history.Add(entry);
            CreateAsync(entry).Forget();
        }
        else
        {
            if (entry.Layer != layer || entry.BlockBack != blockBack)
                throw new InvalidOperationException($"UI {address} 已使用 {entry.Layer} 层打开，blockBack={entry.BlockBack}");
            if (entry.Loaded)
            {
                history.Remove(entry);
                history.Add(entry);
                entry.Root.transform.SetAsLastSibling();
                RefreshVisibility();
            }
        }
        return await entry.Ready.Task;
    }

    private async UniTask CreateAsync(Entry entry)
    {
        var token = entry.Cancellation.Token;
        try
        {
            var root = await Game.Res.InstantiateInactiveAsync(entry.Address, entry.Parent, token);
            if (entry.Closed) { Destroy(root); return; }
            entry.Root = root;
            var controller = root.GetComponent<ControlBehaviour>();
            if (!controller) throw new InvalidOperationException($"UI {entry.Address} 的预制体根节点缺少 ControlBehaviour");
            entry.Controller = controller;
            controller.CloseRequested = () => Remove(entry);
            controller.Initialize();
            if (entry.Closed) return;
            entry.Loaded = true;
            // Order follows user requests, even when a previous load finishes late.
            foreach (var item in history)
                if (item.Loaded && item.Parent == entry.Parent) item.Root.transform.SetAsLastSibling();
            RefreshVisibility();
            if (!entry.Closed) entry.Ready.TrySetResult(controller);
        }
        catch (Exception error) { Remove(entry, error); }
    }

    private void RefreshVisibility()
    {
        if (shuttingDown) return;
        var version = ++visibilityVersion;
        var page = history.FindLast(e => e.Loaded && e.Layer == UILayer.Base);
        foreach (var item in history.ToArray())
        {
            // Lifecycle callbacks can change navigation and refresh visibility again.
            if (version != visibilityVersion) return;
            if (item.Closed || !item.Loaded || !item.Controller) continue;
            item.Controller.SetVisible(item == page || item.Layer != UILayer.Base);
        }
    }

    public ControlBehaviour Get(string address) =>
        entries.TryGetValue(address, out var entry) && entry.Loaded ? entry.Controller : null;
    public bool IsOpen(string address) => Get(address) != null;
    public bool Close(string address) => entries.TryGetValue(address, out var entry) && Remove(entry);

    public bool Back()
    {
        Entry top = null;
        foreach (var entry in history)
            if (top == null || entry.Layer >= top.Layer) top = entry;
        if (top == null || top.BlockBack) return false;
        if (top.Loaded && top.Layer == UILayer.Base && history.Count == 1) return false;
        return Remove(top);
    }

    internal void CloseAll(ControlBehaviour except = null)
    {
        var snapshot = history.ToArray();
        foreach (var entry in snapshot)
            if (!except || entry.Controller != except) Remove(entry, refresh: false);
        RefreshVisibility();
    }

    private bool Remove(Entry entry, Exception error = null, bool refresh = true)
    {
        if (entry.Closed) return false;
        entry.Closed = true;
        entries.Remove(entry.Address);
        history.Remove(entry);
        entry.Cancellation.Cancel();
        entry.Cancellation.Dispose();
        entry.Controller?.Release();
        if (entry.Root)
        {
            entry.Root.SetActive(false);
            Destroy(entry.Root);
        }
        if (error == null || error is OperationCanceledException) entry.Ready.TrySetCanceled();
        else entry.Ready.TrySetException(error);
        if (refresh) UIEventOwner.Safe(RefreshVisibility);
        return true;
    }

    private void OnDestroy()
    {
        shuttingDown = true;
        CloseAll();
    }
}
