namespace Net.Common
{
    /// <summary>
    /// 帧同步操作指令
    /// </summary>
    public class OperCommand
    {
        /// <summary>
        /// 空指令
        /// </summary>
        public const byte None = 0;
        /// <summary>
        /// 客户端输入操作指令
        /// </summary>
        public const byte Input = 100;
        /// <summary>
        /// 玩家运动命令
        /// </summary>
        public const byte Movement = 101;
        /// <summary>
        /// 创建玩家命令
        /// </summary>
        public const byte CreatePlayer = 102;
        /// <summary>
        /// 玩家攻击命令
        /// </summary>
        public const byte Attack = 103;
        /// <summary>
        /// 同步生命值
        /// </summary>
        public const byte SyncHealth = 104;
        /// <summary>
        /// 玩家攻击到敌人
        /// </summary>
        public const byte Damage = 105;
        /// <summary>
        /// 敌人怪物AI同步指令
        /// </summary>
        public const byte EnemySync = 106;
        /// <summary>
        /// 切换状态
        /// </summary>
        public const byte SwitchState = 107;
        /// <summary>
        /// 同步帧，在帧同步游戏中即使没有玩家操作，也会下发空帧给客户端驱动进程
        /// </summary>
        public const byte SyncFrame = 108;
        /// <summary>
        /// Transform同步指令
        /// <code><see cref="Net.Share.Operation.identity"/> 作为网络物体标识</code>
        /// <code><see cref="Net.Share.Operation.index"/> 作为要实例化registerObjects的物体索引</code>
        /// <code><see cref="Net.Share.Operation.index1"/> 用作NetComponentID区分</code> 
        /// <code><see cref="Net.Share.Operation.index2"/> 作为父子转换组件索引</code>
        /// <code><see cref="Net.Share.Operation.cmd1"/> 作为SyncMode(同步模式)</code>
        /// <code><see cref="Net.Share.Operation.position"/> 作为位置同步</code>
        /// <code><see cref="Net.Share.Operation.rotation"/> 作为旋转同步</code>
        /// <code><see cref="Net.Share.Operation.direction"/> 作为缩放同步</code>
        /// </summary>
        public const byte Transform = 109;
        /// <summary>
        /// NetworkIdentity组件被销毁指令
        /// </summary>
        public const byte Destroy = 110;
        /// <summary>
        /// 当玩家进入场景后通知
        /// </summary>
        public const byte OnPlayerEnter = 113;
        /// <summary>
        /// 当客户端退出游戏, 通知其他客户端删除此客户端所生成的NetworkIdentity物体
        /// </summary>
        public const byte OnPlayerExit = 114;
        /// <summary>
        /// 网络行为组件命令，当你继承NetworkBehaviour组件实现你的网络组件时需要使用这个命令进行同步
        /// </summary>
        public const byte NetworkComponent = 115;
        /// <summary>
        /// 玩家退出游戏
        /// </summary>
        public const byte QuitGame = 116;
        /// <summary>
        /// 进入九宫格区域指令 --必须包含以下指定参数
        /// <code><see cref="Net.Share.Operation.identity"/> 作为actor物体标识</code>
        /// <code><see cref="Net.Share.Operation.actorType"/> 作为actor创建的类型, 使用crcu32计算</code>
        /// <code><see cref="Net.Share.Operation.position"/> 作为可见时的初始化位置</code>
        /// <code><see cref="Net.Share.Operation.rotation"/> 作为可见时初始化旋转</code>
        /// </summary>
        public const byte EnterArea = 117;
        /// <summary>
        /// 退出九宫格区域指令
        /// </summary>
        public const byte ExitArea = 118;
        /// <summary>
        /// 生成指令
        /// </summary>
        public const byte Spawn = 119;
        /// <summary>
        /// 同步位置指令
        /// </summary>
        public const byte SyncPosition = 120;
        /// <summary>
        /// 帧校验指令
        /// </summary>
        public const byte FrameChecksum = 121;
        /// <summary>
        /// 重置同步帧，如果客户端帧错误或者丢失或者客户端重连，需要重置同步帧
        /// </summary>
        public const byte ResetSyncFrame = 122;
    }
}