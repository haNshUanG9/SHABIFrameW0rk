using System;

namespace Net.Share
{
    public class RpcWorkParameter
    {
        public object state;
        public IRpcMethod method;
        public object[] pars;

        public RpcWorkParameter(object state, IRpcMethod method, object[] pars)
        {
            this.state = state;
            this.method = method;
            this.pars = pars;
        }

        public void RpcWorkCallback(object state)
        {
            Invoke();
        }

        public void Invoke()
        {
            var len = pars.Length;
            var array = new object[len + 1];
            array[0] = state;
            Array.Copy(pars, 0, array, 1, len);
            method.Invoke(array);
        }
    }
}
