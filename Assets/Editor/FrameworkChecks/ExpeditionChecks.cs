using System;
using MyFrameWork.Shared;
using UnityEditor;
using UnityEngine;
using ActionId = MyFrameWork.Shared.ExpeditionAction;

public static class ExpeditionChecks
{
    [MenuItem("MyFrameWork/运行背包与战令规则检查")]
    public static void Run()
    {
        var state = ExpeditionState.New();
        ExpeditionReply Send(ActionId action, int index, int revision) => ExpeditionRules.Apply(state,
            new ExpeditionRequest { action = action, index = index, revision = revision });
        void Accept(ActionId action, int index = 0)
        {
            var before = state;
            var reply = Send(action, index, state.revision);
            Check(string.IsNullOrEmpty(reply.error) && reply.state?.revision == before.revision + 1 &&
                  reply.state.bag != before.bag, $"{action} {index} {reply.error}");
            state = reply.state;
        }
        void Reject(ActionId action, int index = 0)
        {
            string snapshot = JsonUtility.ToJson(state);
            var reply = Send(action, index, state.revision);
            Check(!string.IsNullOrEmpty(reply.error) && reply.state == null && JsonUtility.ToJson(state) == snapshot,
                $"非法操作改变进度 {action} {index}");
        }

        Reject(ActionId.Claim, -1);
        Reject(ActionId.Claim, 1);
        Reject(ActionId.Claim, 4);
        Reject(ActionId.Mission);
        Accept(ActionId.Use, 2);
        Check(state.bag[1] == 1400 && state.bag[2] == 2 && state.bag[3] == 5, "开箱结算错误");
        var stale = Send(ActionId.Use, 2, 0);
        Check(!string.IsNullOrEmpty(stale.error) && stale.state == state && state.bag[2] == 2, "旧请求须返回最新进度");
        Accept(ActionId.Use, 6);
        Accept(ActionId.Mission);
        Reject(ActionId.Mission);
        Accept(ActionId.Daily);
        Reject(ActionId.Daily);
        Accept(ActionId.Upgrade);
        Reject(ActionId.Upgrade);
        Accept(ActionId.Claim);
        Reject(ActionId.Claim);
        Accept(ActionId.ClaimAll);
        Reject(ActionId.ClaimAll);
        Check(state.claimed == 255 && state.bag[0] == 180 && state.bag[2] == 4, "双轨奖励或扣款错误");
        while (state.bag[2] > 0) Accept(ActionId.Use, 2);
        Reject(ActionId.Use, 2);
        state.xp = ExpeditionRules.Levels * 100 - 1;
        Accept(ActionId.Use, 3);
        Reject(ActionId.Use, 5);
        Accept(ActionId.ClaimAll);
        Check(state.xp == 1200 && state.claimed == (1 << (ExpeditionRules.Levels * 2)) - 1, "满级或尾页奖励错误");
        Debug.Log("背包与战令规则检查通过");
    }

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }
}
