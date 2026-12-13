namespace Net.Share
{
    /// <summary>
    /// 可靠传输状态
    /// </summary>
    public enum StreamState
    {
        /// <summary>
        /// 发送中
        /// </summary>
        Sending,
        /// <summary>
        /// 下载中
        /// </summary>
        Download,
        /// <summary>
        /// 发送失败
        /// </summary>
        FailSend,
        /// <summary>
        /// 完成
        /// </summary>
        Complete,
        /// <summary>
        /// 尝试重传
        /// </summary>
        Retransmission
    }

    /// <summary>
    /// 可靠文件发送进度委托
    /// </summary>
    /// <param name="progress">当前进度</param>
    /// <param name="state">当前状态</param>
    public delegate void CallProgress(int progress, StreamState state);

    /// <summary>
    /// 可靠传输进度值
    /// </summary>
    public struct StreamProgress
    {
        /// <summary>
        /// 进度名称
        /// </summary>
        public string name;
        /// <summary>
        /// 进度值
        /// </summary>
        public float progress;
        /// <summary>
        /// 当前状态
        /// </summary>
        public StreamState state;

        /// <summary>
        /// 构造
        /// </summary>
        /// <param name="progress"></param>
        /// <param name="state"></param>
        public StreamProgress(float progress, StreamState state) : this()
        {
            this.progress = progress;
            this.state = state;
        }

        public StreamProgress(string name, float progress, StreamState state) : this(progress, state)
        {
            this.name = name;
        }
    }
}