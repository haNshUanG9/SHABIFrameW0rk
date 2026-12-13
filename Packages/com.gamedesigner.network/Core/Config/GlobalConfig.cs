namespace Net.Config
{
    public static class GlobalConfig
    {
        /// <summary>
        /// 设置默认调用方法超时时间
        /// </summary>
        public static int MethodInvokeTimeout { get; set; } = 500;
    }
}