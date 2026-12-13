using System;
using System.Net.Sockets;
using Net.Plugins;
using Net.System;

namespace Net.Client
{
    /// <summary>
    /// kcp客户端
    /// </summary>
    public unsafe class KcpClient : ClientBase
    {
        private readonly KcpChannel channel = new();

        protected override void OnSocketConnect(string ipAddress, int port)
        {
            base.OnSocketConnect(ipAddress, port);
            channel.Reset(Output);
        }

        private int Output(byte* buffer, int length)
        {
            trafficStatistics.SentBytesPerSecond += length;
            trafficStatistics.SentPacketsPerSecond++;
            var bytes = new ReadOnlySpan<byte>(buffer, length);
#if NET5_0_OR_GREATER
            return Client.Send(bytes, SocketFlags.None);
#else
            using var packet = BufferPool.Take(length);
            bytes.CopyTo(packet.Buffer);
            return Client.Send(packet.Buffer, 0, length, SocketFlags.None);
#endif
        }

        public override void ReceiveHandler()
        {
            var socket = Client;
            if (socket == null) return;
            if (!socket.Connected)
            {
                if (Connected) ConnectLost(SocketError.Disconnecting);
                return;
            }
            if (socket.Poll(performance, SelectMode.SelectRead))
            {
                using var segment = BufferPool.Take(Config.ReceiveBufferSize);
                segment.Count = socket.Receive(segment.Buffer, 0, segment.Length, SocketFlags.None, out var error);
                if (error != SocketError.Success || segment.Count == 0)
                {
                    if (Connected) ConnectLost(error);
                    return;
                }
                channel.Input(segment);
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

        public override void Close(bool isWait = true, int millisecondsTimeout = 100)
        {
            try { base.Close(isWait, millisecondsTimeout); }
            finally { channel.Dispose(); }
        }
    }
}
