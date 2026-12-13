// View 只把预制体按钮转成 CloseRequested。保存抽象 View 契约后，其他皮肤可以提供自己的控件与绑定方式。
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public abstract class SettingsViewBase : UIView
{
    public UnityEvent CloseRequested { get; } = new();
}

public sealed class SettingsView : SettingsViewBase
{
    [SerializeField] private Button closeButton;
    protected override void OnBind() => Listen(closeButton.onClick, CloseRequested.Invoke);
}
