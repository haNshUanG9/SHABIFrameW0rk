// 文字版加载 UI 和进度条版共用 Controller。省略号使用 unscaledTime，以便暂停游戏时间时仍能提示正在加载。
using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingTextView : LoadingView
{
    [SerializeField] private Text info;
    private string status;
    private int dots;
    private float nextTick;

    public override void SetStatus(string message, float progress = 0)
    {
        status = message;
        Render();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + 0.25f;
        dots = (dots + 1) % 4;
        Render();
    }

    private void Render() => info.text = status + new string('.', dots);
}
