#if UNITY_EDITOR || FRAMEWORK_CHECKS
using System;
using Common;
using Cysharp.Threading.Tasks;
using MonsterLove.StateMachine;
using UnityEngine;

// Same probe can run in Editor and in a test-only HybridCLR patch.
public sealed class RuntimeProbe : MonoBehaviour, IResetable
{
    private enum Phase { Ready = -1, Playing = 20 }
    private string trace;
    private int updates, data, enabledData, returns, resets;
    private void Ready_Enter() => trace += "enter ";
    private void Ready_Exit() => trace += "exit ";
    private void Ready_Finally() => trace += "finally ";
    private void Playing_Enter() => trace += "play";
    private void Playing_Update() => updates++;
    private void OnEnable() => enabledData = data;
    public void OnReset() { data = 0; resets++; }
    public void OnReturn() { Check(!gameObject.activeSelf, "归还时仍激活"); returns++; }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static async UniTask CheckAsync()
    {
        var root = new GameObject("FSM lifecycle test");
        try
        {
            var host = root.AddComponent<RuntimeProbe>();
            var machine = StateMachine<Phase>.Initialize(host, Phase.Ready);
            var subscription = machine.BindEvents(Game.Events);
            Game.Events.SendEvent(Phase.Playing);
            Check(machine.LastState == Phase.Ready && machine.State == Phase.Playing &&
                host.trace == "enter exit finally play", "状态回调顺序错误");
            await UniTask.DelayFrame(2);
            Check(host.updates > 0, "状态机没有派发 Update");
            subscription.UnRegister();
            Game.Events.SendEvent(Phase.Ready);
            Check(machine.State == Phase.Playing, "解绑后仍收到切换事件");
            machine.ChangeState(Phase.Ready);
            Check(machine.State == Phase.Ready, "主动切换失败");
            machine.BindEvents(Game.Events);
            Destroy(host);
            await UniTask.DelayFrame(2);
            Game.Events.SendEvent(Phase.Playing);
            Check(machine.State == Phase.Ready, "宿主销毁后仍收到事件");
        }
        finally { Destroy(root); }

        var timers = Game.Timers;
        int ticks = 0, count = timers.Count;
        const string group = "framework-checks";
        var repeat = timers.Repeat(0, () => ticks++, 3, group: group);
        timers.Pause(group);
        await timers.Frames(2);
        Check(ticks == 0, "暂停组仍触发");
        timers.Resume(group);
        await repeat;
        Check(ticks == 3, "重复次数错误");
        var pending = timers.Until(() => false, group: group);
        timers.Pause(group);
        timers.Cancel(group);
        Check(await pending.SuppressCancellationThrow(), "暂停时取消失效");
        using var life = new System.Threading.CancellationTokenSource();
        var delay = timers.Delay(60, life.Token);
        life.Cancel();
        Check(await delay.SuppressCancellationThrow() && timers.Count == count, "定时任务残留");

        var pool = Game.Pool;
        GameObject item = null;
        try
        {
            item = await pool.RentAsync("LoadScene", initialize: go =>
            {
                Check(!go.activeInHierarchy, "首次租用提前激活");
                go.AddComponent<RuntimeProbe>().data = 77;
            });
            var probe = item.GetComponent<RuntimeProbe>();
            Check(probe.enabledData == 77, "初始化晚于首次激活");
            pool.Return(item);
            for (int i = 1; i <= 32; i++)
            {
                var next = await pool.RentAsync("LoadScene", initialize: go =>
                {
                    Check(!go.activeSelf && probe.data == 0, "重置晚于初始化");
                    probe.data = i;
                });
                Check(next == item && probe.enabledData == i && probe.resets == i && probe.returns == i, "池复用顺序错误");
                if (i < 32) pool.Return(item);
            }
            pool.Return(item);
            bool rejected = false;
            try { pool.Return(item); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "重复归还未拒绝");
            try { await pool.RentAsync("LoadScene", initialize: _ => throw new InvalidOperationException("probe")); }
            catch (InvalidOperationException ex) when (ex.Message == "probe") { }
            await UniTask.DelayFrame(3);
            Check(!item, "初始化失败的对象仍存活");
        }
        finally { if (item) Destroy(item); }
        Debug.Log("RuntimeProbe PASS FSM, timers, pool x32");
    }
}
#endif
