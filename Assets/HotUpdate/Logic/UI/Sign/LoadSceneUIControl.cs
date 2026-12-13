// 场景服务通过 ILoadingPage 写进度，同一个 Controller 驱动不同 LoadingView。进入新一轮时重置进度。
public sealed class LoadSceneUIControl : UIController<LoadingView>, ILoadingPage
{
    protected override void OnOpen() => SetProgress(0);
    public void SetProgress(float progress) => View.SetStatus($"正在加载 {progress:P0}", progress);
}
