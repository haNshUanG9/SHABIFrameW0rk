using System;
using Net.System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Net.Share
{
    /// <summary>
    /// 远程过程调用方法
    /// </summary>
    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct RpcMethod : IRpcMethod
    {
        /// <summary>
        /// 委托对象
        /// </summary>
        public object target { get; set; }
        /// <summary>
        /// 委托方法
        /// </summary>
        public MethodInfo method { get; set; }
        /// <summary>
        /// 网络命令
        /// </summary>
        public byte cmd { get; set; }

        /// <summary>
        /// 远程过程调用方法
        /// </summary>
        public RpcMethod(object target, MethodInfo method, byte cmd)
        {
            this.cmd = cmd;
            this.target = target;
            this.method = method;
        }

        public void Invoke(object[] pars)
        {
            int beginTick = Environment.TickCount;
            method.Invoke(target, pars);
            int endTick = Environment.TickCount;
            int elapsedTime = endTick - beginTick;
            if (elapsedTime > Config.GlobalConfig.MethodInvokeTimeout)
            {
                NDebug.LogError($"RPC方法:{method} 耗时:{elapsedTime}ms, 请进行优化！不要让一个方法卡住当前线程组的其他客户端轮询，如果方法比较耗时，可以使用异步处理！");
            }
        }

        public override string ToString()
        {
            return $"{method}";
        }
    }
}