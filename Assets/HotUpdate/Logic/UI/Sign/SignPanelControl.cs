// 登录和游客走同一个页面流程。Controller 托管当前请求、向 System 要结果并导航，具体按钮和提示由 SignView 子类实现。
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class SignPanelControl : UIController<SignView>
{
    private bool busy;
    protected override void OnCreate()
    {
        Listen(View.LoginRequested, () => EnterAsync(false).Forget());
        Listen(View.ContinueRequested, () => EnterAsync(true).Forget());
        Listen(View.QuitRequested, () => Application.Quit());
    }
    protected override void OnOpen() => View.ShowLogin();

    private async UniTask EnterAsync(bool guest)
    {
        if (busy || !IsVisible || Game.Scene.IsLoading) return;
        var token = Lifetime;
        busy = true;
        try
        {
            var player = ExpeditionApp.Player;
            if (!guest && !View.Validate()) return;
            View.SetBusy(true);
            if (guest) player.EnterGuest();
            else await player.Login(View.Account, View.Password, View.Register, token);
            token.ThrowIfCancellationRequested();
            View.ClearSecrets();
            await Game.UI.OpenAsync("InventoryPanel");
            CloseSelf();
        }
        catch (OperationCanceledException) { if (IsVisible) View.ShowTip("连接中断，请重试"); }
        catch (InvalidOperationException e) { if (IsVisible) View.ShowTip(e.Message); }
        catch (Exception e)
        {
            if (IsVisible) View.ShowTip("进入失败，请稍后重试");
            Debug.LogWarning(e.GetType().Name);
        }
        finally { busy = false; if (this && IsVisible) View.SetBusy(false); }
    }
}
