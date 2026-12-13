using System;
using Net.System;
using Net.Share;

namespace Net.Adapter
{
    /// <summary>
    /// 网络事件监听适配器
    /// </summary>
    public class ListenerAdapter : IEventAdapter
    {
        public void OnClosed()
        {
            NDebug.Log("客户端关闭了连接");
        }

        public void OnConnected()
        {
            NDebug.Log("成功连接服务器");
        }

        public void OnConnectFailed()
        {
            NDebug.LogError("连接服务器失败");
        }

        public void OnConnectLost()
        {
            NDebug.LogError("连接中断了");
        }

        public void OnDisconnected()
        {
            NDebug.Log("主动断开连接!");
        }

        public void OnReconnected()
        {
            NDebug.Log("重连服务器成功!");
        }

        public void OnReconnecting(int reconnectCount)
        {
            NDebug.Log($"尝试重新连接服务器! 第{reconnectCount}次");
        }

        public void OnQueuing(int totalCount, int count)
        {
            NDebug.Log("排队:" + count);
        }

        public void OnQueueEnded()
        {
            NDebug.Log("排队结束");
        }

        public void OnServerFull()
        {
            NDebug.Log("服务器爆炸了!");
        }

        public void OnUpdateVersion(Version version)
        {
            NDebug.Log($"服务器版本更新:{version}");
        }
    }
}
