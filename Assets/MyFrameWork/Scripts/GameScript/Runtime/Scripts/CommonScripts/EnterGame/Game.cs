using System;
using QFramework;

public static class Game
{
    private sealed class FrameworkApp : Architecture<FrameworkApp>
    {
        protected override void Init() { }
    }

    public static IArchitectureEvents Events => FrameworkApp.Interface;
    internal static UISystem Root;
    public static UISystem UI => Root ? Root : throw new InvalidOperationException("UISystem 尚未初始化");
    public static ResourcesManager Res => ResourcesManager.Shared;
    public static AudioManager Audio => AudioManager.Shared;
    public static GameNetworkManager Net => GameNetworkManager.Shared;
    public static GameSceneManager Scene => GameSceneManager.Shared;
    public static GameTimers Timers => GameTimers.Shared;
    public static ObjectPool Pool => ObjectPool.Shared;
    internal static CoroutineStarter Coroutines => CoroutineStarter.Shared;
}
