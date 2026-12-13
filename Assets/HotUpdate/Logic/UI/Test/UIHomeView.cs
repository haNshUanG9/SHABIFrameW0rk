// 场景回归示例的主页面只渲染版本号，版本值由 Controller 注入。
using UnityEngine;
using UnityEngine.UI;

public class UIHomeView : UIView
{
    [SerializeField] private Text version;
    [SerializeField] private GameObject about;
    [SerializeField] private Button openAbout, closeAbout, play;

    protected override void OnBind()
    {
        play.interactable = false; // This sample has no battle scene.
        Listen(openAbout.onClick, () => about.SetActive(true));
        Listen(closeAbout.onClick, () => about.SetActive(false));
    }

    public virtual void ShowVersion(string value) => version.text = "Version : " + value;
}
