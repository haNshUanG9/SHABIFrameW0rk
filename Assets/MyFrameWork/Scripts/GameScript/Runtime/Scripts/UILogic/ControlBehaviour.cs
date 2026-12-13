using System;
using System.Threading;
using UnityEngine;

[DisallowMultipleComponent]
public abstract class ControlBehaviour : UIEventOwner
{
    private readonly CancellationTokenSource lifetime = new();
    private bool opened, visible, disposed;
    internal Action CloseRequested;
    protected CancellationToken Lifetime => lifetime.Token;
    public bool IsVisible => visible;

    protected void CloseSelf() => CloseRequested?.Invoke();

    protected void Listen(QFramework.IUnRegister subscription) => OnCleanup(subscription.UnRegister);

    protected virtual void OnCreate() { }
    protected virtual void OnOpen() { }
    protected virtual void OnShow() { }
    protected virtual void OnHide() { }
    protected virtual void OnClose() { }
    protected virtual void OnDispose() { }
    internal abstract UIView AttachView();

    internal void Initialize()
    {
        var view = AttachView();
        OnCleanup(view.Unbind);
        view.Bind();
        if (disposed) return;
        OnCreate();
        if (disposed) return;
        opened = true;
        OnOpen();
    }

    internal void SetVisible(bool value)
    {
        if (visible == value || disposed) return;
        visible = value;
        if (value)
        {
            gameObject.SetActive(true);
            if (!disposed && visible) OnShow();
        }
        else
        {
            Safe(OnHide);
            if (this && !visible) gameObject.SetActive(false);
        }
    }

    internal void Release()
    {
        if (disposed) return;
        disposed = true;
        CloseRequested = null;
        Safe(lifetime.Cancel);
        if (visible) { visible = false; Safe(OnHide); }
        if (opened) Safe(OnClose);
        Safe(OnDispose);
        RemoveListeners();
        lifetime.Dispose();
    }

    private void OnDestroy()
    {
        CloseSelf();
        Release();
    }
}
