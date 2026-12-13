using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Net.Client;
using MyFrameWork.Shared;
using Net.Share;
using UnityEngine;

public enum GameNetworkState { Disconnected, Connecting, Connected, Reconnecting, Failed }

public readonly struct NetworkStateChanged
{
    public readonly GameNetworkManager Source;
    public readonly GameNetworkState State;
    public NetworkStateChanged(GameNetworkManager source, GameNetworkState state)
    {
        Source = source;
        State = state;
    }
}

// The manager, state listeners and all public calls run on Unity's main thread.
public sealed class GameNetworkManager : Manager<GameNetworkManager>
{
    private sealed class Session
    {
        public readonly ClientBase Client;
        public Session(TransportType transport)
        {
            Client = transport switch
            {
                TransportType.TCP => new TcpClient(),
                TransportType.GCP => new GcpClient(),
                TransportType.KCP => new KcpClient(),
                _ => throw new ArgumentOutOfRangeException(nameof(transport))
            };
            Client.UseUnityThread = true;
        }

        public UniTaskCompletionSource<bool> Ready = new();
        public int Generation;
        public uint NextToken;
        public bool Lost;
        public volatile bool Retired;
        public double Deadline;
    }

    private Session current;
    private string host;
    private int port;
    private bool disposed;
    public GameNetworkState State { get; private set; }
    public bool IsLoopback => host == "127.0.0.1";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(host);
    public bool Connected => State == GameNetworkState.Connected && current != null && current.Client.Connected;

    public TransportType Transport { get; private set; }
    public void Configure(string server, int serverPort) => Configure(server, serverPort, TransportType.TCP);

    public void Configure(string server, int serverPort, TransportType transport)
    {
        if (!Enum.IsDefined(typeof(TransportType), transport)) throw new ArgumentOutOfRangeException(nameof(transport));
        if (string.IsNullOrWhiteSpace(server)) throw new ArgumentException(nameof(server));
        if (serverPort < 1 || serverPort > 65535) throw new ArgumentOutOfRangeException(nameof(serverPort));
        host = server.Trim();
        port = serverPort;
        Transport = transport;
        Disconnect();
    }

    public UniTask<bool> ConnectAsync() => ConnectAsync(CancellationToken.None);

    // One caller may leave without aborting the connection shared with other pages.
    public async UniTask<bool> ConnectAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (disposed) throw new ObjectDisposedException(nameof(GameNetworkManager));
        if (!IsConfigured) throw new InvalidOperationException("请先配置 GDNet 服务器地址和端口");
        if (Connected) return true;
        if (current == null)
        {
            var session = current = new Session(Transport) { Deadline = Time.realtimeSinceStartupAsDouble + 15 };
            session.Client.OnConnectLost += () => session.Lost = true;
            var ready = session.Ready.Task;
            SetState(GameNetworkState.Connecting);
            if (!session.Retired) StartClientAsync(session, host, port).Forget();
            return await ready.AttachExternalCancellation(token);
        }
        var waiting = current;
        if (State == GameNetworkState.Connected) BeginRecovery(waiting);
        if (waiting.Retired) return false;
        return await waiting.Ready.Task.AttachExternalCancellation(token);
    }

    private async UniTask StartClientAsync(Session session, string server, int serverPort)
    {
        try
        {
            // GDNet's initial socket connect is synchronous. Only publish its result on Unity's thread.
            await UniTask.SwitchToThreadPool();
            if (session.Retired) return;
            var connect = session.Client.Connect(server, serverPort);
            await UniTask.SwitchToMainThread();
            if (session.Retired) { CloseClient(session.Client); connect.Forget(); return; }
            bool ok = await connect;
            await UniTask.SwitchToMainThread();
            if (session.Retired) return;
            if (!ok || !session.Client.Connected) { EndSession(GameNetworkState.Failed); return; }
            FinishConnection(session);
        }
        catch (Exception error)
        {
            await UniTask.SwitchToMainThread();
            if (session.Retired) return;
            EndSession(GameNetworkState.Failed);
            Debug.LogException(error);
        }
    }

    private void BeginRecovery(Session session)
    {
        session.Generation++;
        session.Ready = new UniTaskCompletionSource<bool>();
        // GDNet owns reconnects (including the previous user ID). Bound a stalled recovery too.
        var config = session.Client.Config;
        session.Deadline = Time.realtimeSinceStartupAsDouble + config.ReconnectCount * (config.ReconnectInterval / 1000d + 10);
        SetState(GameNetworkState.Reconnecting);
    }

    private void FinishConnection(Session session)
    {
        var ready = session.Ready;
        session.Client.Call(new byte[1]);
        SetState(GameNetworkState.Connected);
        ready.TrySetResult(session == current && Connected);
    }

    private void Update()
    {
        var session = current;
        if (session == null) return;
        var client = session.Client;
        client.Update();
        if (session.Retired) return;
        if (State != GameNetworkState.Connected && Time.realtimeSinceStartupAsDouble >= session.Deadline)
        {
            EndSession(GameNetworkState.Failed);
            return;
        }
        if (State == GameNetworkState.Connecting) return;
        // Close() stops GDNet's worker queue, so OnClosed alone cannot report exhaustion.
        if (!client.IsOpenClient) { EndSession(GameNetworkState.Failed); return; }
        if (State == GameNetworkState.Connected && (session.Lost || !client.Connected)) BeginRecovery(session);
        session.Lost = false;
        if (!session.Retired && State == GameNetworkState.Reconnecting && client.Connected &&
            client.NetworkState == NetworkState.Reconnected) FinishConnection(session);
    }

    private ClientBase Connection
    {
        get
        {
            if (!Connected) throw new InvalidOperationException("GDNet 未连接");
            if (!current.Client.CheckCall()) throw new InvalidOperationException("GDNet 发送队列已满");
            return current.Client;
        }
    }
    public void Send(uint protocol, params object[] args) => Connection.Call(protocol, args);
    public UniTask<T> RequestAsync<T>(uint protocol, params object[] args) =>
        RequestAsync<T>(protocol, CancellationToken.None, args);

    public async UniTask<T> RequestAsync<T>(uint protocol, CancellationToken token, params object[] args)
    {
        token.ThrowIfCancellationRequested();
        var client = Connection;
        var session = current;
        int generation = session.Generation;
        // Register before sending. GDNet's default timeout runs on its network loop, which stops on Close.
        var requests = client.RpcAdapter.GetOrAddRpcMethodList(protocol).Requests;
        var pending = new RpcModelAsync { Intercept = true };
        uint id;
        do { id = ++session.NextToken; } while (id == 0 || !requests.TryAdd(id, pending, replace: false));
        try
        {
            client.Call(NetCmd.CallRpc, protocol, SyncSerialize.False, new RequestToken(id), args);
            double deadline = Time.realtimeSinceStartupAsDouble + RequestTimeout.FiveSeconds.Timeout / 1000d;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                if (session.Retired || generation != session.Generation || !Connected)
                    throw new OperationCanceledException("GDNet 连接已中断");
                var reply = Volatile.Read(ref pending.model);
                if (reply != null)
                {
                    var values = reply.Pars;
                    if (values == null || values.Length == 0 || !(values[0] is T value))
                        throw new InvalidOperationException($"GDNet RPC {protocol} 返回值应为 {typeof(T).Name}");
                    return value;
                }
                if (Time.realtimeSinceStartupAsDouble >= deadline) throw new TimeoutException($"GDNet RPC {protocol} 超时");
                await UniTask.Yield();
            }
        }
        finally { requests.TryRemove(id, out _); }
    }

    public void Disconnect() => EndSession(GameNetworkState.Disconnected);

    private void EndSession(GameNetworkState state)
    {
        var session = current;
        current = null;
        if (session != null)
        {
            session.Retired = true;
            CloseClient(session.Client);
        }
        SetState(state);
        session?.Ready.TrySetResult(false);
    }

    private static void CloseClient(ClientBase client)
    {
        if (!client.IsOpenClient) return;
        try { client.Close(isWait: false); }
        catch (Exception error) { Debug.LogException(error); }
    }

    private void SetState(GameNetworkState state)
    {
        if (state == State) return;
        State = state;
        Game.Events.SendEvent(new NetworkStateChanged(this, state));
    }

    private void OnDestroy()
    {
        disposed = true;
        Disconnect();
    }
}
