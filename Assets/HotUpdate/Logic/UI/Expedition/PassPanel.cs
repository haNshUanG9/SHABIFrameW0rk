// 战令页面只声明相邻页面地址。复用公共 Controller 能让两边的导航失败、请求中和关闭行为保持一致。
using Cysharp.Threading.Tasks;

public sealed class PassPanel : ExpeditionController<PassView>
{
    protected override async UniTask OpenSibling() => await Game.UI.OpenAsync("InventoryPanel");
}
