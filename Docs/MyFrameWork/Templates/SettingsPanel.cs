// 小弹窗的最小 Controller。OnCreate 绑定一次点击意图，交给框架随页面自动解绑。CloseSelf 使用当前实例的地址，换皮预制体也能正确关闭。
public sealed class SettingsPanel : UIController<SettingsViewBase>
{
    protected override void OnCreate() => Listen(View.CloseRequested, CloseSettings);
    private void CloseSettings() => CloseSelf();
}
