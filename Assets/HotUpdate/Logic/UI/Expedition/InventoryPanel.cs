// 只定义背包跳转到哪里；背包与战令共用的请求、反馈和生命周期代码由 ExpeditionController 维护。
using Cysharp.Threading.Tasks;

public sealed class InventoryPanel : ExpeditionController<InventoryView>
{
    protected override async UniTask OpenSibling() => await Game.UI.OpenAsync("PassPanel");
}
