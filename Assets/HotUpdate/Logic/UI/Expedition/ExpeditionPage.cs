// 背包和战令共用抬头、签到、退出和网络提示。公共 View 表达 UI 意图，公共 Controller 串联业务，具体页面保留自己的渲染和目标地址。
using System;
using Cysharp.Threading.Tasks;
using MyFrameWork.Shared;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public abstract class ExpeditionPage : UIView
{
    public Button inventory, pass, logout, daily;
    public Text player, coins, gems, feedback, dailyLabel;
    public Sprite[] icons;
    public CanvasGroup controls;
    public UnityEvent ExitRequested { get; } = new();
    public UnityEvent SwitchRequested { get; } = new();
    public UnityEvent<ExpeditionAction, int> ActionRequested { get; } = new();
    protected void Request(ExpeditionAction action, int index = 0) => ActionRequested.Invoke(action, index);
    protected override void OnBind()
    {
        Listen(logout.onClick, ExitRequested.Invoke);
        Listen(inventory.onClick, SwitchRequested.Invoke);
        Listen(pass.onClick, SwitchRequested.Invoke);
        Listen(daily.onClick, () => Request(ExpeditionAction.Daily));
    }
    public void Render(ExpeditionState state, string account)
    {
        player.text = account;
        coins.text = state.bag[1].ToString("N0");
        gems.text = state.bag[0].ToString("N0");
        daily.interactable = state.day < ExpeditionRules.Today;
        dailyLabel.text = daily.interactable ? "每日签到" : "今日已签";
        Redraw(state);
    }
    protected abstract void Redraw(ExpeditionState state);
    public void Notice(string text) => feedback.text = text ?? "";
    public void Busy(bool value) => controls.interactable = !value;
}

public abstract class ExpeditionController<T> : UIController<T> where T : ExpeditionPage
{
    protected abstract UniTask OpenSibling();
    private bool busy;
    private ExpeditionSystem player;
    private GameNetworkManager net;
    protected sealed override void OnCreate()
    {
        player = ExpeditionApp.Player;
        net = Game.Net;
        Listen(View.ExitRequested, () => Navigate(true).Forget());
        Listen(View.SwitchRequested, () => Navigate(false).Forget());
        Listen(View.ActionRequested, Run);
        // 框架事件从 Game.Events 订阅，由 Controller 收尾时自动解绑。
        Listen(Game.Events.RegisterEvent<NetworkStateChanged>(NetworkChanged));
    }
    protected sealed override void OnShow() => View.Render(player.State, player.Name);
    private void NetworkChanged(NetworkStateChanged change)
    {
        // 页面被遮住时仍可能收到通知。只处理当前服务和当前状态，避免较早事件刷新一份旧视图。
        if (!IsVisible || player.Guest || change.Source != net || change.State != net.State) return;
        var state = change.State;
        if (state == GameNetworkState.Connected) Run(ExpeditionAction.Refresh, 0);
        else if (state == GameNetworkState.Reconnecting) View.Notice("连接中断，正在恢复…");
        else if (state == GameNetworkState.Failed) View.Notice("连接失败，请退出并重新登录");
    }
    private async UniTask Navigate(bool exit)
    {
        if (busy || !IsVisible) return;
        busy = true;
        View.Busy(true);
        try
        {
            // 新页面成功打开后再关旧页，加载失败时保留原界面以便重试。
            if (exit) await Game.UI.OpenAsync("SignPanel");
            else await OpenSibling();
            CloseSelf();
            if (exit) player.Logout();
        }
        catch (Exception e)
        {
            if (this && IsVisible) { View.Notice("页面打开失败，请重试"); View.Busy(false); }
            Debug.LogException(e);
        }
        finally { busy = false; }
    }
    private void Run(ExpeditionAction action, int index) => Execute(action, index).Forget();
    private async UniTask Execute(ExpeditionAction action, int index)
    {
        if (busy || !IsVisible) return;
        // 保存这一轮的令牌。等待期间页面可能已关闭，回调只能写回仍有效的页面。
        var token = Lifetime;
        busy = true;
        View.Busy(true);
        try
        {
            string notice = await player.Execute(action, index, token);
            if (!token.IsCancellationRequested) { View.Render(player.State, player.Name); View.Notice(notice); }
        }
        catch (OperationCanceledException) { if (IsVisible) View.Notice("连接中断，请等待同步"); }
        catch (InvalidOperationException e) { if (IsVisible) View.Notice(e.Message); }
        catch (Exception e)
        {
            if (IsVisible) View.Notice("同步失败，请重新登录确认进度");
            Debug.LogWarning(e.GetType().Name);
        }
        finally { busy = false; if (!token.IsCancellationRequested) View.Busy(false); }
    }
}
