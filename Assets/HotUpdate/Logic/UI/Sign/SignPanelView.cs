// 抽象 SignView 约定表单意图、值读取和提示。具体实现绑定预制体控件，换皮时只替换这个实现；最终账号校验由服务端负责。
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public abstract class SignView : UIView
{
    public UnityEvent LoginRequested { get; } = new();
    public UnityEvent ContinueRequested { get; } = new();
    public UnityEvent QuitRequested { get; } = new();
    public abstract string Account { get; }
    public abstract string Password { get; }
    public abstract bool Register { get; }
    public abstract void ShowLogin();
    public abstract void ShowTip(string message);
    public abstract bool Validate();
    public abstract void ClearSecrets();
    public abstract void SetBusy(bool value);
}

public sealed class SignPanelView : SignView
{
    public Button submit, toggle, guest, quit;
    public InputField account, password, repeat;
    public Text title, tip, submitLabel, toggleLabel, caption;
    public CanvasGroup form;
    public override string Account => account.text.Trim();
    public override string Password => password.text;
    private bool register;
    public override bool Register => register;
    protected override void OnBind()
    {
        Listen(submit.onClick, LoginRequested.Invoke);
        Listen(guest.onClick, ContinueRequested.Invoke);
        Listen(quit.onClick, QuitRequested.Invoke);
        Listen(toggle.onClick, () => Mode(!register));
    }
    public override void ShowLogin() => Mode(false);
    public override void ShowTip(string message) => tip.text = message;
    public override void ClearSecrets() { password.text = repeat.text = ""; }
    private void Mode(bool create)
    {
        register = create;
        ClearSecrets();
        title.text = create ? "创建账号" : "旅人登录";
        caption.text = create ? "使用测试密码，仅限本机联调" : "登录后同步本机服务器进度";
        repeat.gameObject.SetActive(create);
        toggleLabel.text = create ? "返回登录" : "注册账号";
        tip.text = "";
        account.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, create ? 99 : 75);
        password.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, create ? 17 : -15);
        SetBusy(false);
    }
    // 表单校验用于尽早提示输入错误。服务端还会独立检查账号和密码。
    public override bool Validate()
    {
        if (Account.Length < 3 || Account.Length > 18 || !System.Text.RegularExpressions.Regex.IsMatch(Account, "^[a-zA-Z0-9_]+$"))
            ShowTip("账号为 3 至 18 位字母、数字或下划线");
        else if (string.IsNullOrWhiteSpace(Password) || Password.Length < 8 || Password.Length > 64) ShowTip("请输入 8 至 64 位密码");
        else if (register && Password != repeat.text) ShowTip("两次输入的密码不一致");
        else { tip.text = ""; return true; }
        return false;
    }
    public override void SetBusy(bool value)
    {
        form.interactable = !value;
        submitLabel.text = value ? "正在进入…" : register ? "注册并进入" : "登  录";
    }
}
