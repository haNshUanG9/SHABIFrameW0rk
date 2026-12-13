// 场景入口只配置全局服务并打开首个业务页面。按 YooAsset 地址打开可以让不同预制体复用同一个 Controller，也让页面生命周期归 Game.UI 管。
using Cysharp.Threading.Tasks;
using UnityEngine;
using MyFrameWork.Shared;

public sealed class GameEntry : Enter
{
    [SerializeField] private string serverHost;
    [SerializeField] private int serverPort;
    [SerializeField] private TransportType transport = TransportType.TCP;

    protected override async UniTask OnReadyAsync()
    {
        if (!string.IsNullOrWhiteSpace(serverHost)) Game.Net.Configure(serverHost, serverPort, transport);
        Game.Scene.SetLoadingPage("LoadScene");
        await Game.UI.OpenAsync("SignPanel");
    }
}
