using System;

namespace Net.Share
{
    /// <summary>
    /// 网络状态处理接口
    /// </summary>
    public interface INetworkHandler
    {
        /// <summary>
        /// 当连接成功
        /// </summary>
        void OnConnected();
        /// <summary>
        /// 当连接失败
        /// </summary>
        void OnConnectFailed();
        /// <summary>
        /// 当连接中断
        /// </summary>
        void OnConnectLost();
        /// <summary>
        /// 当主动断开连接
        /// </summary>
        void OnDisconnected();
        /// <summary>
        /// 当尝试重连
        /// </summary>
        /// <param name="reconnectCount">当前重连次数</param>
        void OnReconnecting(int reconnectCount);
        /// <summary>
        /// 当重连成功
        /// </summary>
        void OnReconnected();
        /// <summary>
        /// 当关闭连接
        /// </summary>
        void OnClosed();
        /// <summary>
        /// 当排队时调用
        /// </summary>
        /// <param name="totalCount">总排队人数</param>
        /// <param name="count">前面排队人数</param>
        void OnQueuing(int totalCount, int count);
        /// <summary>
        /// 当排队结束调用
        /// </summary>
        void OnQueueEnded();
        /// <summary>
        /// 当服务器爆炸，积极拒绝客户端连接
        /// </summary>
        void OnServerFull();
        /// <summary>
        /// 当更新版本, 服务器版本和客户端版本不一致时调用
        /// </summary>
        /// <param name="version">服务器的版本号</param>
        void OnUpdateVersion(Version version);
    }
}
