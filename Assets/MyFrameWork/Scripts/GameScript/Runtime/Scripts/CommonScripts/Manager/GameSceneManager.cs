using System;
using System.ComponentModel;
using Common;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

public interface ILoadingPage
{
    void SetProgress(float progress);
}

public sealed class GameSceneManager : Manager<GameSceneManager>
{
    private string loadingPageAddress;
    public bool IsLoading { get; private set; }
    public void SetLoadingPage(string address)
    {
        if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("加载页地址不能为空", nameof(address));
        loadingPageAddress = address;
    }
    public async UniTask LoadAsync(GameSceneType type)
    {
        if (IsLoading) throw new InvalidOperationException("正在切换场景");
        var address = loadingPageAddress;
        if (address == null) throw new InvalidOperationException("未设置加载页");
        IsLoading = true;
        ControlBehaviour overlay = null;
        try
        {
            overlay = await Game.UI.OpenAsync(address, UILayer.Top, blockBack: true);
            if (overlay is not ILoadingPage loadingPage)
                throw new InvalidOperationException($"UI {address} 的 Controller 未实现 ILoadingPage");
            await Game.Res.LoadSceneAsync(type.GetDescription(nameInstead: false), progress =>
            {
                if (overlay && Game.UI.Get(address) == overlay) loadingPage.SetProgress(progress);
            });
            Game.UI.CloseAll(overlay);
        }
        finally
        {
            IsLoading = false;
            if (overlay && Game.UI.Get(address) == overlay) Game.UI.Close(address);
        }
    }
    public static GameSceneType GetScene() => MyTools.StringToEnum<GameSceneType>(SceneManager.GetActiveScene().name);
    public static bool CurrentSceneIsGameScene() => GetScene() == GameSceneType.GameScene1;
}
public enum GameSceneType
{
    [Description("Enter")] Enter,
    [Description("MenuUI")] MenuUI,
    [Description("GameScene1")] GameScene1,
    [Description("Boot")] Boot,
}
