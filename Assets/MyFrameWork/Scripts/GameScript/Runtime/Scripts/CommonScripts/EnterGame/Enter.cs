using Common;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class Enter : MonoBehaviour
{
    protected void Start() => StartGameAsync().Forget();
    protected abstract UniTask OnReadyAsync();

    private async UniTask StartGameAsync()
    {
        if (!Game.Root)
        {
            var parent = new GameObject("Game");
            DontDestroyOnLoad(parent);
            SetParent(parent.transform);
            var root = await Game.Res.InstantiateAsync("UISystem", parent.transform);
            Game.Root = root.GetComponent<UISystem>();
            if (!Game.Root) throw new MissingComponentException("UISystem");
        }
        // Start can run before YooAsset completes the transition and closes the old pages.
        while (Game.Scene.IsLoading)
        {
            await UniTask.NextFrame();
            if (!this) return;
        }
        await OnReadyAsync();
    }

    private static void SetParent(Transform parent)
    {
        Attach<TextInputManager>(parent);
        Attach<AudioManager>(parent);
        Attach<GameSceneManager>(parent);
        int gameLayer = LayerMask.NameToLayer("Game");
        if (gameLayer >= 0) Game.Scene.gameObject.layer = gameLayer;
        Attach<UpdateCheckManager>(parent);
        Attach<ResourcesManager>(parent);
        Attach<UndoRedoManager>(parent);
        Attach<ApplicationQuitManager>(parent);
        Attach<CoroutineStarter>(parent);
        Attach<GameNetworkManager>(parent);
        Attach<GameTimers>(parent);
        Attach<ObjectPool>(parent);
    }

    private static void Attach<T>(Transform parent) where T : Manager<T> =>
        Manager<T>.Shared.transform.SetParent(parent, false);
}
