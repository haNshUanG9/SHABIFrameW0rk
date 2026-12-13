// 游客和账号共享一个业务入口。System 负责选择本地或服务端结算，让多个页面都读取 Model 的状态，避免页面互相改数值。
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MyFrameWork.Shared;
using QFramework;
using UnityEngine;

public sealed class ExpeditionApp : Architecture<ExpeditionApp>
{
    public static ExpeditionSystem Player => Interface.GetSystem<ExpeditionSystem>();
    protected override void Init()
    {
        // 先注册 Model，System 的初始化就能取得同一份共享状态。
        RegisterModel(new ExpeditionModel());
        RegisterSystem(new ExpeditionSystem());
    }
}

public sealed class ExpeditionModel : AbstractModel
{
    public ExpeditionState State { get; internal set; }
    public string Name { get; internal set; }
    public bool Guest { get; internal set; }
    protected override void OnInit() { }
}

public sealed class ExpeditionSystem : AbstractSystem
{
    private const string GuestSave = "dusk.guest.s1";
    private ExpeditionModel model;
    public ExpeditionState State => model.State;
    public string Name => model.Name;
    public bool Guest => model.Guest;
    protected override void OnInit() => model = this.GetModel<ExpeditionModel>();

    public void EnterGuest()
    {
        var saved = PlayerPrefs.GetString(GuestSave, "");
        var state = saved.Length == 0 ? ExpeditionState.New() : JsonUtility.FromJson<ExpeditionState>(saved);
        if (state?.bag == null || state.bag.Length != ExpeditionRules.Names.Length) throw new InvalidOperationException("本地存档格式异常");
        Logout();
        model.Guest = true;
        model.Name = "本地旅人";
        model.State = state;
    }

    public async UniTask Login(string account, string password, bool register, CancellationToken token)
    {
        if (!Game.Net.IsConfigured || !Game.Net.IsLoopback) throw new InvalidOperationException("账号登录需要本机服务，可先使用游客模式");
        if (!await Game.Net.ConnectAsync(token)) throw new InvalidOperationException("请启动本机服务，或选择游客体验");
        var reply = await Send(new ExpeditionRequest { account = account, password = password,
            action = register ? ExpeditionAction.Register : ExpeditionAction.Login }, token);
        if (!string.IsNullOrEmpty(reply.error)) throw new InvalidOperationException(reply.error);
        model.State = reply.state ?? throw new InvalidOperationException("缺少玩家进度");
        model.Guest = false;
        model.Name = account.ToLowerInvariant();
    }

    public async UniTask<string> Execute(ExpeditionAction action, int index, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // 请求附带读到的修订号，结算端可以发现过期状态。
        var request = new ExpeditionRequest { action = action, index = index, revision = State.revision };
        ExpeditionReply reply;
        if (Guest)
        {
            reply = ExpeditionRules.Apply(State, request);
            if (reply.state != null && reply.state != State)
            {
                PlayerPrefs.SetString(GuestSave, JsonUtility.ToJson(reply.state));
                PlayerPrefs.Save();
            }
        }
        else
        {
            if (!Game.Net.Connected) throw new InvalidOperationException("连接中断，请等待恢复或重新登录");
            reply = await Send(request, token);
        }
        // 错误结果也可能带最新快照。用返回状态恢复同步，避免客户端按旧数值继续计算。
        if (reply.state != null) model.State = reply.state;
        return !string.IsNullOrEmpty(reply.error) ? reply.error : reply.notice;
    }

    private static async UniTask<ExpeditionReply> Send(ExpeditionRequest request, CancellationToken token)
    {
        string json = await Game.Net.RequestAsync<string>(GameProtocol.Expedition, token, JsonUtility.ToJson(request));
        // 回包后再检查页面这轮等待是否已取消。
        token.ThrowIfCancellationRequested();
        return JsonUtility.FromJson<ExpeditionReply>(json) ?? throw new InvalidOperationException("无法读取服务器进度");
    }

    public void Logout()
    {
        Game.Net.Disconnect();
        model.State = null;
        model.Name = null;
        model.Guest = false;
    }
}
