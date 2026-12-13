namespace Net.Share
{
    /// <summary>
    /// 网络状态
    /// </summary>
	public enum NetworkState : byte
    {
        /// <summary>
        /// 无状态
        /// </summary>
        None,
        /// <summary>
        /// 连接成功
        /// </summary>
        Connected,
        /// <summary>
        /// 连接失败
        /// </summary>
        ConnectFailed,
        /// <summary>
        /// 尝试重连
        /// </summary>
        Reconnecting,
        /// <summary>
        /// 尝试重连失败
        /// </summary>
        ReconnectingFailed,
        /// <summary>
        /// 断开连接
        /// </summary>
        Disconnected,
        /// <summary>
        /// 连接中断 (连接异常)
        /// </summary>
        ConnectLost,
        /// <summary>
        /// 连接已被关闭
        /// </summary>
        ConnectClosed,
        /// <summary>
        /// 正在连接服务器中...
        /// </summary>
        Connection,
        /// <summary>
        /// 断线重连成功
        /// </summary>
        Reconnected,
        /// <summary>
        /// 当进入排队时调用
        /// </summary>
        Queuing,
        /// <summary>
        /// 当排队结束时调用
        /// </summary>
        QueueEnded,
    }
}