using System;
using KCP;
using Net.System;
using static KCP.KCP;

namespace Net.Plugins
{
    // Both sides use the same window and retransmission settings. The network thread can
    // still be in a tick when Unity closes the session, so guard every native access.
    internal unsafe sealed class KcpChannel : IDisposable
    {
        private readonly object gate = new();
        private IKCPCB* state;
        private Output output;

        internal void Reset(Output send)
        {
            lock (gate)
            {
                Release();
                state = ikcp_create(0, null);
                if (state == null) throw new OutOfMemoryException();
                output = send;
                ikcp_wndsize(state, 128, 128);
                ikcp_nodelay(state, 1, 10, 2, 1);
                state->rx_minrto = 10;
                state->fastresend = 1;
            }
        }

        internal void Update()
        {
            lock (gate)
                if (state != null) ikcp_update(state, (uint)Environment.TickCount, output);
        }

        internal bool Send(ISegment buffer)
        {
            lock (gate)
            fixed (byte* data = &buffer.Buffer[buffer.Offset])
                return state != null && ikcp_send(state, data, buffer.Count) >= 0;
        }

        internal void Input(ISegment buffer)
        {
            lock (gate)
            fixed (byte* data = &buffer.Buffer[buffer.Offset])
                if (state != null) ikcp_input(state, data, buffer.Count);
        }

        internal bool TryReceive(out ISegment message)
        {
            lock (gate)
            {
                message = null;
                int size = state == null ? 0 : ikcp_peeksize(state);
                if (size <= 0) return false;
                message = BufferPool.Take(size);
                fixed (byte* data = &message.Buffer[0])
                    message.Count = ikcp_recv(state, data, size);
                return true;
            }
        }

        private void Release()
        {
            if (state != null) ikcp_release(state);
            state = null;
            output = null;
        }

        public void Dispose() { lock (gate) Release(); }
        ~KcpChannel() => Release();
    }
}
