// 场景回归示例将返回按钮转换为导航意图，供 Controller 决定跳转目标。
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIBattleView : UIView
{
    [SerializeField] private Text score;
    [SerializeField] private Button replay, home;
    public UnityEvent HomeRequested { get; } = new();

    protected override void OnBind()
    {
        score.text = "Score : 0";
        replay.interactable = false; // This sample has no battle scene.
        Listen(home.onClick, HomeRequested.Invoke);
    }
}
