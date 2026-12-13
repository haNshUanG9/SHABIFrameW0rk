using UnityEngine;

[DisallowMultipleComponent]
public abstract class UIView : UIEventOwner
{
    internal void Bind() => OnBind();
    protected virtual void OnBind() { }
    protected virtual void OnUnbind() { }

    internal void Unbind()
    {
        Safe(OnUnbind);
        RemoveListeners();
    }
}
