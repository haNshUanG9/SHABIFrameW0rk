using System;
using System.Collections.Generic;
using System.Linq;
using IPEndPoint = System.Net.IPEndPoint;
using System.Net.Sockets;
using System.Threading;
using Cysharp.Threading.Tasks;
using MyFrameWork.Shared;
using Net.Client;
using Net.Server;
using Net.Share;
using UnityEditor;
using UnityEngine;

// Editor only. An isolated client and an ephemeral loopback port leave Game.Net's endpoint untouched.
public static class NetworkChecks
{
    private const string Menu = "MyFrameWork/运行 GDNet 回环检查";
    private static bool running;
    [MenuItem(Menu, true)]
    private static bool CanRun() => EditorApplication.isPlaying && !running && ClientBase.Instance == null;
    [MenuItem(Menu)]
    private static void Run() => CheckAsync().Forget();

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private static void CheckTimerSchedule()
    {
        var timer = new Net.System.TimerSchedule();
        int ticks = 0;
        timer.AddSchedule("repeat", 0.25f, () => ++ticks < 2);
        int cancelled = timer.AddSchedule("cancelled", 250L, () => { ticks += 10; return false; });
        Check(timer.RemoveSchedule(cancelled), "计时任务取消失败");
        timer.Update(249);
        Check(ticks == 0, "计时任务提前触发");
        timer.Update(1);
        Check(ticks == 1, "计时任务首次触发或取消异常");
        timer.Update(250);
        Check(ticks == 2, "计时回调返回 true 后未重复执行");
        timer.Update(250);
        Check(ticks == 2, "计时回调返回 false 后仍在执行");
    }

    public static async UniTask CheckAsync()
    {
        Check(CanRun(), "请在播放模式下断开现有连接后运行");
        CheckTimerSchedule();
        running = true;
        var root = new GameObject("GDNet loopback check");
        var net = root.AddComponent<GameNetworkManager>();
        var server = new TcpServer();
        Setup(server);
        var states = new List<GameNetworkState>();
        var subscription = Game.Events.RegisterEvent<NetworkStateChanged>(change =>
        {
            if (change.Source == net) states.Add(change.State);
        });
        try
        {
            server.Start(0);
            net.Configure("127.0.0.1", Port(server));
            using var cancel = new CancellationTokenSource();
            var first = net.ConnectAsync();
            var second = net.ConnectAsync();
            var leaving = net.ConnectAsync(cancel.Token);
            cancel.Cancel();
            Check((await leaving.SuppressCancellationThrow()).IsCanceled, "取消单个连接等待失败");
            Check(await first && await second && server.Clients.Count == 1, "重复连接未合并");
            Check(states.SequenceEqual(new[] { GameNetworkState.Connecting, GameNetworkState.Connected }), "连接状态顺序异常");
            var client = ClientBase.Instance;
            client.Config.ReconnectCount = 2;
            client.Config.ReconnectInterval = 150;
            var one = net.RequestAsync<string>(GameProtocol.Echo, "first");
            var two = net.RequestAsync<string>(GameProtocol.Echo, "second");
            Check(await two == "second" && await one == "first", "同协议并发 RPC 串包");
            using var stop = new CancellationTokenSource();
            var pending = net.RequestAsync<string>(40402, stop.Token, "ignored");
            var requests = client.RpcAdapter.GetOrAddRpcMethodList(40402).Requests;
            Check(requests.Count == 1, "请求未登记");
            stop.Cancel();
            Check((await pending.SuppressCancellationThrow()).IsCanceled && requests.Count == 0, "取消后请求仍占用令牌");
            bool timedOut = false;
            try { await net.RequestAsync<string>(40402, "ignored"); }
            catch (TimeoutException) { timedOut = true; }
            Check(timedOut && requests.Count == 0, "超时后请求仍占用令牌");
            var interrupted = net.RequestAsync<string>(40402, "ignored");
            server.Clients.Values.Single().Client.Shutdown(SocketShutdown.Both);
            await WaitFor(net, GameNetworkState.Reconnecting);
            Check((await interrupted.SuppressCancellationThrow()).IsCanceled && requests.Count == 0, "断线未取消旧请求");
            Check(await net.ConnectAsync() && await net.RequestAsync<string>(GameProtocol.Echo, "back") == "back", "自动恢复后 RPC 失败");
            int port = Port(server);
            server.Close();
            await WaitFor(net, GameNetworkState.Failed);
            Check(client.CurrReconnect == 0, "GDNet 未结束自动恢复");
            Check(!net.Connected && !client.IsOpenClient, "耗尽重试未释放连接");
            server = new TcpServer();
            Setup(server);
            server.Start(port);
            Check(await net.ConnectAsync(), "重连耗尽后不能手动重试");
            var stale = net.RequestAsync<string>(40402, "ignored");
            net.Disconnect();
            net.Disconnect();
            Check((await stale.SuppressCancellationThrow()).IsCanceled, "主动断开未取消请求");
            var abandoned = net.ConnectAsync();
            net.Configure("127.0.0.1", port);
            Check(!await abandoned && await net.ConnectAsync(), "连接中切服失败");
            await UniTask.DelayFrame(5);
            Check(net.Connected && await net.RequestAsync<string>(GameProtocol.Echo, "new") == "new", "旧连接影响新会话");
            net.Disconnect();
            server.Close();
            await CheckTransport(net, new GcpServer(), TransportType.GCP);
            await CheckTransport(net, new KcpServer(), TransportType.KCP);
            Debug.Log("GDNet TCP/GCP/KCP 回环检查通过，状态顺序 " + string.Join(", ", states));
        }
        finally
        {
            subscription.UnRegister();
            net.Disconnect();
            UnityEngine.Object.Destroy(root);
            if (server.IsRunServer) server.Close();
            running = false;
        }
    }

    private static async UniTask WaitFor(GameNetworkManager net, GameNetworkState state)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 24;
        while (net.State != state)
        {
            if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException($"等待 {state} 超时，当前 {net.State}, GDNet {ClientBase.Instance?.NetworkState}, 尝试 {ClientBase.Instance?.CurrReconnect}, 打开 {ClientBase.Instance?.IsOpenClient}");
            await UniTask.Yield();
        }
    }

    private static int Port<T>(ServerBase<T> server) where T : ClientPeer, new() =>
        ((IPEndPoint)server.Server.LocalEndPoint).Port;

    private static void Setup<T>(ServerBase<T> server) where T : ClientPeer, new()
    {
        server.Config.MaxThread = 1;
        server.OnRpcInvoke = (peer, msg) =>
        {
            if (msg.Protocol == GameProtocol.Echo)
                server.Response(peer, msg.Protocol, new RequestToken(msg.Token), msg.Pars);
        };
    }

    private static async UniTask CheckTransport<T>(GameNetworkManager net, ServerBase<T> server, TransportType transport)
        where T : ClientPeer, new()
    {
        Setup(server);
        try
        {
            server.Start(0);
            net.Configure("127.0.0.1", Port(server), transport);
            for (int i = 0; i < 2; i++)
            {
                Check(await net.ConnectAsync(), $"{transport} 连接失败");
                string text = $"{transport} 第 {i + 1} 次连接 " + new string('测', 2048);
                Check(await net.RequestAsync<string>(GameProtocol.Echo, text) == text, $"{transport} 分片回包错误");
                if (i == 0)
                {
                    var peer = server.Clients.Values.Single();
                    var client = ClientBase.Instance;
                    client.Config.ReconnectInterval = 150;
                    for (int retry = 0; retry < 2; retry++)
                    {
                        // Trigger the same callback used by the UDP heartbeat timeout.
                        client.ConnectLost(SocketError.Disconnecting);
                        await WaitFor(net, GameNetworkState.Reconnecting);
                        Check(await net.ConnectAsync(), $"{transport} 自动重连失败");
                        Check(await net.RequestAsync<string>(GameProtocol.Echo, "back") == "back", $"{transport} 恢复后 RPC 失败");
                        Check(server.Clients.Count == 1 && server.Clients.Values.Single() == peer, $"{transport} 重连丢失原玩家");
                    }
                }
                net.Disconnect();
            }
        }
        finally
        {
            net.Disconnect();
            if (server.IsRunServer) server.Close();
        }
    }
}
