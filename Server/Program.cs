// 服务进程解析监听地址和协议并分派请求。回环默认值便于开发，业务身份与存档由 ExpeditionStore 管理。
using System;
using System.Net;
using System.Threading;
using MyFrameWork.Shared;
using Net.Server;
using Net.Share;

// Run one transport per process. All endpoints share the same message handler.
internal static class Program
{
    private static int Main(string[] args)
    {
        var protocol = args.Length == 0 ? "tcp" : args[0].ToLowerInvariant();
        if (protocol == "udp") protocol = "gcp";
        int port = 9543;
        var address = IPAddress.Loopback;
        if (args.Length > 3 || protocol is not ("tcp" or "gcp" or "kcp") ||
            (args.Length > 1 && (!int.TryParse(args[1], out port) || port < 0 || port > 65535)) ||
            (args.Length > 2 && (!IPAddress.TryParse(args[2], out address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)))
        {
            Console.Error.WriteLine("Usage: Server [tcp|gcp|udp|kcp] [port] [bind-ipv4]");
            return 2;
        }
        try
        {
            Net.System.NDebug.BindLogAll(null, Console.Error.WriteLine, Console.Error.WriteLine);
            Net.Helper.AssemblyHelper.AddHashType<string>();
            switch (protocol)
            {
                case "tcp": Run<ClientPeerBase>(new TcpServer(), address, port); break;
                case "gcp": Run<GcpClient>(new GcpServer(), address, port); break;
                case "kcp": Run<KcpPlayer>(new KcpServer(), address, port); break;
            }
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    private static void Run<T>(ServerBase<T> server, IPAddress address, int port) where T : ClientPeer, new()
    {
        using var stop = new ManualResetEventSlim();
        void OnCancel(object sender, ConsoleCancelEventArgs args) { args.Cancel = true; stop.Set(); }
        Console.CancelKeyPress += OnCancel;
        server.BindAddress = address;
        server.Config.MaxThread = 1;
        var accounts = new ExpeditionStore(Environment.GetEnvironmentVariable("EXPEDITION_DATA") ??
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyFrameWork", "Expedition"));
        server.OnRpcInvoke = (peer, message) =>
        {
            if (message.Token == 0 || message.Pars is not [string text]) return;
            if (message.Protocol == GameProtocol.Echo || message.Protocol == GameProtocol.Expedition)
            {
                var result = message.Protocol == GameProtocol.Echo ? text : accounts.Handle(peer, text);
                server.Response(peer, message.Protocol, new RequestToken(message.Token), result);
            }
        };
        try
        {
            server.Start(port);
            Console.WriteLine($"READY {server.GetType().Name} {server.Server.LocalEndPoint}");
            if (Console.IsInputRedirected)
                _ = System.Threading.Tasks.Task.Run(() => { while (Console.ReadLine() is string line) if (line == "stop") { stop.Set(); break; } });
            stop.Wait();
        }
        finally
        {
            Console.CancelKeyPress -= OnCancel;
            if (server.IsRunServer) server.Close();
        }
    }
}
