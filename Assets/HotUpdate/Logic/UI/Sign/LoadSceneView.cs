// 进度条版加载 UI。它只把同一份进度转成控件值，让加载服务无须关心 Slider 或具体预制体。
using UnityEngine;
using UnityEngine.UI;

public abstract class LoadingView : UIView
{
    public abstract void SetStatus(string message, float progress = 0);
}

public sealed class LoadSceneView : LoadingView
{
    [SerializeField] private Text text;
    [SerializeField] private Button btnEnter;
    [SerializeField] private Slider progress;
    protected override void OnBind()
    {
        btnEnter.interactable = false;
        progress.interactable = false;
        progress.gameObject.SetActive(true);
    }

    public override void SetStatus(string message, float value = 0)
    {
        text.text = message;
        progress.value = Mathf.Clamp01(value);
    }
}
