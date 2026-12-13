// 把双端共享的数值规则放在纯 C# 中，游客和服务端都调用 Apply。UI 可根据状态提示可领奖，结算仍会重查限制。
using System;

namespace MyFrameWork.Shared
{
    public enum ExpeditionAction { Register, Login, Refresh, Use, Claim, ClaimAll, Upgrade, Daily, Mission }

    [Serializable]
    public sealed class ExpeditionRequest
    {
        public ExpeditionAction action;
        public string account, password;
        public int index, revision;
    }

    [Serializable]
    public sealed class ExpeditionReply
    {
        public string error, notice;
        public ExpeditionState state;
    }

    [Serializable]
    public sealed class ExpeditionState
    {
        public int revision, xp, claimed, missions, uses, equipped, day;
        public bool premium;
        public int[] bag;
        public int Level => Math.Min(ExpeditionRules.Levels, xp / 100);
        public bool Claimed(int slot) => (claimed & (1 << slot)) != 0;
        public bool Available(int slot) => slot >= 0 && slot < ExpeditionRules.Levels * 2 &&
            slot / 2 < Level && (slot % 2 == 0 || premium) && !Claimed(slot);
        public static ExpeditionState New() => new ExpeditionState
        {
            xp = 240, equipped = -1, bag = new[] { 360, 1200, 3, 4, 1, 2, 1, 1, 1, 1, 5, 3 }
        };
        // 在快照副本上结算。一条请求失败时，原来的背包和奖励标记仍可继续使用。
        public ExpeditionState Copy()
        {
            var copy = (ExpeditionState)MemberwiseClone();
            copy.bag = (int[])bag.Clone();
            return copy;
        }
    }

    // Pure rules shared by the authoritative server and the isolated guest save.
    public static class ExpeditionRules
    {
        public const int Levels = 12, UpgradePrice = 300;
        public static readonly string[] Names = { "星晶", "金币", "远征补给箱", "晨曦药剂", "极光宝匣", "远征手记", "铜星罗盘", "冰川吊坠", "观星镜", "风语羽饰", "松木", "辉光矿石" };
        public static readonly int[] Rare = { 3, 1, 2, 1, 3, 2, 3, 2, 1, 2, 0, 1 };
        public static readonly int[] Rewards = { 2,4, 0,5, 3,0, 11,4, 5,2, 0,9, 2,5, 10,0, 3,4, 0,7, 5,0, 4,6 };
        public static readonly int[] Amounts = { 1,1, 40,2, 2,80, 6,1, 1,3, 60,1, 2,2, 8,80, 3,2, 60,1, 2,100, 1,1 };
        public static int Today => (int)(DateTime.UtcNow.Date.Ticks / TimeSpan.TicksPerDay);
        public static bool Usable(int i) => i >= 2 && i <= 9;
        public static int Category(int i) => i < 2 ? 0 : i <= 5 ? 1 : i <= 9 ? 2 : 3;
        public static int Progress(ExpeditionState s, int i) => i == 0 ? (s.equipped >= 0 ? 1 : 0) : i == 1 ? s.uses : s.Level;
        public static int Goal(int i) => i == 0 ? 1 : i == 1 ? 3 : 6;

        public static ExpeditionReply Apply(ExpeditionState previous, ExpeditionRequest request)
        {
            if (request.action == ExpeditionAction.Refresh) return new ExpeditionReply { state = previous };
            if (previous.revision != request.revision) return Error("进度已刷新，请重新操作", previous);
            var s = previous.Copy();
            int i = request.index;
            string notice;
            switch (request.action)
            {
                case ExpeditionAction.Use:
                    if (!Usable(i) || s.bag[i] <= 0) return Error("物品不可使用");
                    if (Category(i) == 2)
                    {
                        s.equipped = s.equipped == i ? -1 : i;
                        notice = (s.equipped < 0 ? "已卸下 " : "已装备 ") + Names[i];
                        break;
                    }
                    if (s.Level == Levels && (i == 3 || i == 5)) return Error("战令已满级");
                    s.bag[i]--;
                    s.uses++;
                    if (i == 2) { s.bag[1] += 200; s.bag[3]++; notice = "获得 200 金币和 1 瓶晨曦药剂"; }
                    else if (i == 4) { s.bag[0] += 80; s.bag[5]++; notice = "获得 80 星晶和 1 本远征手记"; }
                    else notice = AddXp(s, i == 3 ? 50 : 100);
                    break;
                case ExpeditionAction.Claim:
                    if (!s.Available(i)) return Error("此奖励暂不可领");
                    Grant(s, i);
                    notice = $"已收入背包   {Names[Rewards[i]]} × {Amounts[i]}";
                    break;
                case ExpeditionAction.ClaimAll:
                    int count = 0;
                    for (int slot = 0; slot < Rewards.Length; slot++)
                        if (s.Available(slot)) { Grant(s, slot); count++; }
                    if (count == 0) return Error("没有可领取的奖励");
                    notice = $"已将 {count} 份奖励放入背包";
                    break;
                case ExpeditionAction.Upgrade:
                    if (s.premium || s.bag[0] < UpgradePrice) return Error("已解锁或星晶不足");
                    s.premium = true;
                    s.bag[0] -= UpgradePrice;
                    notice = "已解锁进阶战令，可补领已达等级的奖励";
                    break;
                case ExpeditionAction.Daily:
                    if (s.day >= Today) return Error("今天已签到");
                    s.day = Today;
                    s.bag[2]++;
                    notice = "补给箱 × 1    " + AddXp(s, 100);
                    break;
                case ExpeditionAction.Mission:
                    if (i < 0 || i >= 3 || (s.missions & (1 << i)) != 0 || Progress(s,i) < Goal(i)) return Error("任务尚未完成或已经领取");
                    s.missions |= 1 << i;
                    notice = AddXp(s, 150);
                    break;
                default: return Error("无效操作");
            }
            s.revision++;
            return new ExpeditionReply { state = s, notice = notice };
        }

        public static ExpeditionReply Error(string message, ExpeditionState state = null) => new ExpeditionReply { error = message, state = state };
        private static void Grant(ExpeditionState state, int slot)
        {
            state.claimed |= 1 << slot;
            state.bag[Rewards[slot]] += Amounts[slot];
        }
        private static string AddXp(ExpeditionState state, int amount)
        {
            int gain = Math.Min(Levels * 100 - state.xp, amount);
            state.xp += gain;
            return gain > 0 ? $"战令经验 +{gain}" : "战令已满级";
        }
    }
}
