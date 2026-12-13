// 场景回归示例由 Controller 响应返回按钮，经 Game.Scene 切换。场景服务负责加载遮罩和旧页面收尾。
using Cysharp.Threading.Tasks;

public sealed class UIBattleWindow : UIController<UIBattleView>
{
    protected override void OnCreate() => Listen(View.HomeRequested, ReturnHome);

    private void ReturnHome()
    {
        if (!Game.Scene.IsLoading) Game.Scene.LoadAsync(GameSceneType.Enter).Forget();
    }
}
