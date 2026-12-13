// 场景回归示例的主页面在 OnOpen 读取资源版本。从 Game.Res 查询可以让页面兼容当前运行模式。
public sealed class UIHomeWindow : UIController<UIHomeView>
{
    protected override void OnOpen() => View.ShowVersion(Game.Res.Version);
}
