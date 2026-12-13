// 存档以账号为键，连接对象只绑定当前登录会话。校验、结算和落盘在同一个临界区进行，以免两条请求各自读取同一份旧状态。
using System;
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using MyFrameWork.Shared;
using Net.Server;

// Local development account service. Each RPC re-reads the persisted revision under the same lock.
internal sealed class ExpeditionStore
{
    private sealed class Account
    {
        public byte[] Salt { get; set; }
        public byte[] Hash { get; set; }
        public ExpeditionState State { get; set; }
    }

    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    private readonly ConditionalWeakTable<ClientPeer, string> sessions = new();
    private readonly string directory;
    private readonly object gate = new();

    internal ExpeditionStore(string directory) => this.directory = Path.GetFullPath(directory);

    internal string Handle(ClientPeer peer, string payload)
    {
        try
        {
            if (peer.RemotePoint is not IPEndPoint endpoint || !IPAddress.IsLoopback(endpoint.Address))
                return Encode(ExpeditionRules.Error("账号服务仅供本机联调"));
            if (string.IsNullOrEmpty(payload) || payload.Length > 2048) return Encode(ExpeditionRules.Error("请求格式错误"));
            var request = JsonSerializer.Deserialize<ExpeditionRequest>(payload, Json);
            if (request == null) return Encode(ExpeditionRules.Error("请求格式错误"));
            lock (gate) return Encode(Execute(peer, request));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Expedition failed ({error.GetType().Name})");
            return Encode(ExpeditionRules.Error("存档读取或写入失败，请重试"));
        }
    }

    private static string Encode(ExpeditionReply reply) => JsonSerializer.Serialize(reply, Json);
    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

    private ExpeditionReply Execute(ClientPeer peer, ExpeditionRequest request)
    {
        if (request.action is ExpeditionAction.Register or ExpeditionAction.Login)
        {
            sessions.Remove(peer);
            string name = (request.account ?? "").Trim().ToLowerInvariant();
            if (!Regex.IsMatch(name, @"\A[a-z0-9_]{3,18}\z") || string.IsNullOrWhiteSpace(request.password) || request.password.Length is < 8 or > 64)
                return ExpeditionRules.Error("账号用 3 至 18 位字母、数字或下划线，密码 8 至 64 位");
            string path = FileFor(name);
            Account user;
            if (request.action == ExpeditionAction.Register)
            {
                if (File.Exists(path)) return ExpeditionRules.Error("该账号已注册，请直接登录");
                var salt = RandomNumberGenerator.GetBytes(16);
                user = new Account { Salt = salt, Hash = Derive(request.password, salt), State = ExpeditionState.New() };
                Save(path, user, false);
            }
            else
            {
                if (!File.Exists(path)) return ExpeditionRules.Error("账号或密码错误");
                user = Read(path);
                if (!CryptographicOperations.FixedTimeEquals(user.Hash, Derive(request.password, user.Salt)))
                    return ExpeditionRules.Error("账号或密码错误");
            }
            sessions.Add(peer, name);
            return new ExpeditionReply { state = user.State };
        }
        if (!sessions.TryGetValue(peer, out var account)) return ExpeditionRules.Error("会话失效，请退出并重新登录");
        var file = FileFor(account);
        var current = Read(file);
        var reply = ExpeditionRules.Apply(current.State, request);
        if (reply.state != null && reply.state != current.State)
        {
            current.State = reply.state;
            Save(file, current, true);
        }
        return reply;
    }

    private string FileFor(string name) => Path.Combine(directory, "player-" + name + ".json");
    private static Account Read(string path) => JsonSerializer.Deserialize<Account>(File.ReadAllText(path), Json);
    private void Save(string path, Account account, bool replace)
    {
        Directory.CreateDirectory(directory);
        var tmp = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(account, Json));
            File.Move(tmp, path, replace);
        }
        finally { File.Delete(tmp); }
    }
}
