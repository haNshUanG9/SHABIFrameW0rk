using System;
using System.Reflection;
using System.Collections.Generic;
using Net.System;
using Net.Adapter;

namespace Net.Share
{
    public class MemberData
    {
        public MemberInfo member;
        public Rpc rpc;
        public RpcMethodPtr ptr;

        public override string ToString()
        {
            return $"{member}";
        }
    }

    public class MemberDataList
    {
        public List<MemberData> members = new();
    }

    public struct RPCMethodPtr : IRpcMethod
    {
        public byte cmd { get; set; }
        public object target { get; set; }
        public MethodInfo method { get; set; }
        public RpcMethodPtr ptr;

        public RPCMethodPtr(object target, MethodInfo method, byte cmd, RpcMethodPtr ptr) : this()
        {
            this.target = target;
            this.cmd = cmd;
            this.ptr = ptr;
            this.method = method;
        }

        public void Invoke(params object[] pars)
        {
            int beginTick = Environment.TickCount;
            ptr.Invoke(target, pars);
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