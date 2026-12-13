using System;

public abstract class UIController<TView> : ControlBehaviour where TView : UIView
{
    protected TView View { get; private set; }

    internal sealed override UIView AttachView()
    {
        View = GetComponent<TView>();
        if (!View) throw new InvalidOperationException($"{name} 缺少 {typeof(TView).Name} 或兼容的子类");
        return View;
    }
}
