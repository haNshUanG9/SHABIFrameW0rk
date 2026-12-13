// 客户端与独立服务端编译同一份协议号约定，避免某一端改了编号后收到错误处理器或超时。
namespace MyFrameWork.Shared
{
    public enum TransportType { TCP = 0, GCP = 1, KCP = 2 }

    public static class GameProtocol
    {
        public const uint Echo = 40401;
        public const uint Expedition = 40410;
    }
}
