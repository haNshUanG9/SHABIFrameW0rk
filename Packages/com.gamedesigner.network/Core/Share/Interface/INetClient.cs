namespace Net.Share
{
    using global::System;

    /// <summary>
    /// 网络客户端接口处理 2019.7.9
    /// </summary>
    public interface INetClient
    {
        /// <summary>
        /// 当连接服务器成功事件
        /// </summary>
        Action OnConnected { get; set; }
        /// <summary>
        /// 当连接失败事件
        /// </summary>
        Action OnConnectFailed { get; set; }
        /// <summary>
        /// 当尝试重连服务器事件
        /// </summary>
        Action<int> OnReconnecting { get; set; }
        /// <summary>
        /// 当连接中断 (异常) 事件
        /// </summary>
        Action OnConnectLost { get; set; }
        /// <summary>
        /// 当断开连接事件
        /// </summary>
        Action OnDisconnected { get; set; }
        /// <summary>
        /// 当接收到网络数据处理事件
        /// </summary>
        OnReceiveDataHandle OnReceiveData { get; set; }
        /// <summary>
        /// 当断线重连成功触发事件
        /// </summary>
        Action OnReconnected { get; set; }
        /// <summary>
        /// 当关闭连接事件
        /// </summary>
        Action OnClosed { get; set; }
        /// <summary>
        /// 当统计网络流量时触发
        /// </summary>
        NetworkDataTraffic OnNetworkDataTraffic { get; set; }
    }
}