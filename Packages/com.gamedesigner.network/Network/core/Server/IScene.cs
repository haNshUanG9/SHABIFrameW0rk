using Net.Share;
using Net.System;
using System.Collections.Generic;

namespace Net.Server
{
    /// <summary>
    /// 网络场景接口, 场景类继承此接口以统一对外暴露的场景能力
    /// </summary>
    public interface IScene
    {
        /// <summary>
        /// 场景名称
        /// </summary>
        string Name { get; set; }
        /// <summary>
        /// 场景容纳人数
        /// </summary>
        int Capacity { get; set; }
        /// <summary>
        /// 获取场景当前人数
        /// </summary>
        int Count { get; }
        /// <summary>
        /// 场景(房间)人数是否已满？
        /// </summary>
        bool IsFull { get; }
        /// <summary>
        /// 场景当前帧
        /// </summary>
        uint Frame { get; set; }
        /// <summary>
        /// 操作列表分段值, 当操作列表长度大于此值时, 就会裁剪为多段数据发送
        /// </summary>
        int Split { get; set; }
        /// <summary>
        /// 场景帧数
        /// </summary>
        int FPS { get; }
        /// <summary>
        /// 当前场景线程组对象
        /// </summary>
        ThreadGroup Group { get; set; }
        /// <summary>
        /// 场景计时器事件
        /// </summary>
        TimerSchedule Event { get; }

        /// <summary>
        /// 网络帧同步, 状态同步更新, 帧时间根据服务器主类的SceneTick属性来调整速率
        /// </summary>
        void Update();

        /// <summary>
        /// 添加操作帧, 等待帧时间同步发送
        /// </summary>
        void AddOperation(in Operation opt);

        /// <summary>
        /// 添加操作帧, 等待帧时间同步发送
        /// </summary>
        void AddOperations(List<Operation> opts);

        /// <summary>
        /// 添加操作帧, 等待帧时间同步发送
        /// </summary>
        void AddOperations(in Operation[] opts);

        /// <summary>
        /// 发送操作, 如果超过Split属性则会进行拆分发送
        /// </summary>
        void SendOperations(FastList<Operation> operations);

        /// <summary>
        /// 当封包数据时调用
        /// </summary>
        void OnPacket(int count);

        /// <summary>
        /// 移除所有玩家
        /// </summary>
        void RemoveAll();

        /// <summary>
        /// 执行移除场景
        /// </summary>
        void RemoveScene();

        /// <summary>
        /// 移除场景所有玩家操作
        /// </summary>
        void RemoveOperations();
    }
}
