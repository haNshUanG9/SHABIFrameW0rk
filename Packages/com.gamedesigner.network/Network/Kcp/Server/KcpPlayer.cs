using System;
using System.Net.Sockets;
using Net.Plugins;
using Net.System;

namespace Net.Server
{
    /// <summary>
    /// kcp客户端对象
    /// </summary>
    public unsafe class KcpPlayer : ClientPeerBase
    {
        private readonly KcpChannel channel = new();
        private Socket server;

        internal void Set(Socket socket)
        {
            server = socket;
            channel.Reset(Output);
        }

        private int Output(byte* buffer, int length)
        {
            trafficStatistics.SentBytesPerSecond += length;
            trafficStatistics.SentPacketsPerSecond++;
            var bytes = new ReadOnlySpan<byte>(buffer, length);
#if NET5_0_OR_GREATER
            return server.SendTo(bytes, SocketFlags.None, RemotePoint);
#else
            using var packet = BufferPool.Take(length);
            bytes.CopyTo(packet.Buffer);
            return server.SendTo(packet.Buffer, 0, length, SocketFlags.None, RemotePoint);
#endif
        }

        public override void ReceiveHandler()
        {
            if (ReceiveList.TryDequeue(out var segment))
            {
                using (segment) channel.Input(segment);
            }
            while (channel.TryReceive(out var message))
            {
                try { ReceiveHandler(ref message); }
                finally { BufferPool.Push(message); }
            }
        }

        public override void OnNetworkTick()
        {
            base.OnNetworkTick();
            channel.Update();
        }

        protected override void SendByteData(ISegment buffer)
        {
            if (!channel.Send(buffer)) OnSendErrorHandle?.Invoke(buffer);
        }

        protected override bool CheckIsConnected()
        {
            if (!Connected)
            {
                if (TimerManager.Schedule.ElapsedTime >= ReconnectTimeout)
                    RemoveClient();
                return false;
            }
            return true;
        }

        public override void Dispose()
        {
            try { base.Dispose(); }
            finally { channel.Dispose(); }
        }
    }
}
