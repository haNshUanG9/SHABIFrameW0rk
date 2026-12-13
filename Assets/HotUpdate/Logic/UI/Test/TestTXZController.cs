// 早期战令 UI 示例。从自己的 QFramework Architecture 获取展示数据，正式战令入口见 PassPanel。
using QFramework;

public sealed class TestTXZController : UIController<TestTXZViewBase>, IController
{
    public IArchitecture GetArchitecture() => TXZAPP.Interface;
    protected override void OnCreate() => Listen(View.RefreshClicked, Refresh);
    protected override void OnShow() => Refresh();
    private void Refresh() => View.RefreshPanel(this.GetSystem<ITXZSystem>().Items);
}
