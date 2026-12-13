using System;
using Common;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Run against the project's real prefabs after Boot opens the sign-in page.
public static class FrameworkChecks
{
    [MenuItem("MyFrameWork/运行登录页回归检查", true)]
    private static bool CanRun() => EditorApplication.isPlaying;

    [MenuItem("MyFrameWork/运行登录页回归检查")]
    private static void Run() => CheckAsync().Forget();

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private readonly struct ProbeMessage { }

    private static void CheckFiles()
    {
        var folder = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
        var file = System.IO.Path.Combine(folder, "check.txt");
        try
        {
            FileTool.WriteFile(file, "旧内容");
            FileTool.WriteFile(file, "第一行" + Environment.NewLine);
            FileTool.CreateFile(file);
            FileTool.WriteLine(file, "第二行");
            var lines = FileTool.ReadAllLines(file);
            Check(lines.Length == 2 && lines[0] == "第一行" && lines[1] == "第二行", "文件覆盖或追加失败");
            Check(FileTool.GetFiles(folder, "*.txt").Length == 1, "文件筛选失败");
        }
        finally
        {
            FileTool.DeleteFile(file);
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder);
        }
        Check(FileTool.ReadAllText(file) == null, "文件删除失败");
    }

    public static async UniTask CheckAsync()
    {
        CheckFiles();
        int received = 0;
        var subscription = Game.Events.RegisterEvent<ProbeMessage>(_ => received++);
        try
        {
            ExpeditionApp.Interface.SendEvent(new ProbeMessage());
            Check(received == 0, "事件跨 Architecture 泄漏");
            Game.Events.SendEvent(new ProbeMessage());
        }
        finally { subscription.UnRegister(); }
        Game.Events.SendEvent(new ProbeMessage());
        Check(received == 1, "事件订阅或解绑失败");
        var ui = Game.UI;
        var login = ui.Get("SignPanel");
        Check(login && login.IsVisible && !Game.Scene.IsLoading, "请从 Boot 进入登录页后再运行");
        Check(await ui.OpenAsync("SignPanel") == login, "登录页重复创建");
        Check(!ui.Back(), "返回不应关闭唯一的根页面");
        await UniTask.DelayFrame(3);
        int before = Game.Res.TrackedInstances;
        try
        {
            var home = await ui.OpenAsync("UIHome");
            Check(home is UIHomeWindow && !login.IsVisible, "旧首页未走统一入口");
            await RuntimeProbe.CheckAsync();
            var binding = new SerializedObject(home.GetComponent<UIHomeView>());
            var about = (GameObject)binding.FindProperty("about").objectReferenceValue;
            var button = (UnityEngine.UI.Button)binding.FindProperty("openAbout").objectReferenceValue;
            about.SetActive(false);
            button.onClick.Invoke();
            Check(about.activeSelf, "View 未绑定按钮");
            about.SetActive(false);
            Check(ui.Close("UIHome") && login.IsVisible, "关闭旧首页未恢复登录页");
            button.onClick.Invoke();
            Check(!about.activeSelf, "关闭后 View 仍响应按钮");
            Check(await ui.OpenAsync("UIBattle") is UIBattleWindow, "旧战斗面板未走统一入口");
            Check(ui.Close("UIBattle") && login.IsVisible, "关闭旧战斗面板未恢复登录页");
            var first = ui.OpenAsync("LoadScene", UILayer.Top, blockBack: true);
            var second = ui.OpenAsync("LoadScene", UILayer.Top, blockBack: true);
            var overlay = await first;
            Check(overlay is LoadSceneUIControl && await second == overlay && login.IsVisible && !ui.Back(), "并发打开或遮罩返回错误");
            Check(ui.Close("LoadScene") && !ui.Close("LoadScene"), "重复关闭错误");
            var page = await ui.OpenAsync("LoadScene");
            Check(!login.IsVisible && ui.IsOpen("SignPanel") && page.IsVisible, "页面隐藏错误");
            Check(ui.Back() && login.IsVisible, "返回没有恢复登录页");
            var pending = ui.OpenAsync("LoadScene");
            bool completed = pending.Status == UniTaskStatus.Succeeded;
            ui.Close("LoadScene");
            var cancelled = await pending.SuppressCancellationThrow();
            Check(completed || cancelled.IsCanceled, "关闭后加载仍在继续");
            var replacement = await ui.OpenAsync("LoadScene");
            Object.Destroy(replacement.gameObject);
            await UniTask.DelayFrame(3);
            Check(!ui.IsOpen("LoadScene") && login.IsVisible, "外部销毁未清理");
            var loading = await ui.OpenAsync("UILoading", UILayer.Top, blockBack: true);
            Check(loading is LoadSceneUIControl && loading.GetComponent<LoadingTextView>(), "文字加载页未复用 Controller");
            ((ILoadingPage)loading).SetProgress(0.5f);
            var label = loading.GetComponentInChildren<UnityEngine.UI.Text>();
            Check(label.font && label.text.Contains("50"), "文字加载页未更新进度");
            Check(ui.Close("UILoading"), "文字加载页未关闭");
            bool rejected = false;
            try { await ui.OpenAsync("PatchWindow2"); }
            catch (InvalidOperationException e) when (e.Message.Contains(nameof(ControlBehaviour))) { rejected = true; }
            Check(rejected && !ui.IsOpen("PatchWindow2") && !ui.Close("PatchWindow2"), "错误预制体未回滚");
            var lines = new System.Collections.Generic.List<string>();
            await Game.Res.ReadLinesAsync("HotUpdateDLLText", lines.Add);
            Check(lines.Contains("HotUpdate.dll"), "配置逐行读取失败");
            using var lease = await Game.Res.LoadAsync<GameObject>("LoadScene");
            Check(lease.Asset, "资源读取失败");
            lease.Dispose();
            lease.Dispose();
            bool disposed = false;
            try { _ = lease.Asset; }
            catch (ObjectDisposedException) { disposed = true; }
            Check(disposed, "释放后仍可访问资源");
            using var cancelledLoad = new System.Threading.CancellationTokenSource();
            cancelledLoad.Cancel();
            var aborted = await Game.Res.LoadAsync<GameObject>("LoadScene", cancelledLoad.Token).SuppressCancellationThrow();
            Check(aborted.IsCanceled, "资源取消失效");
            var item = await Game.Pool.RentAsync("LoadScene");
            Game.Pool.Return(item);
            var reused = await Game.Pool.RentAsync("LoadScene");
            Check(item == reused, "对象池未复用");
            Object.Destroy(reused);
            await UniTask.DelayFrame(4);
            for (int i = 0; i < 24; i++)
            {
                string address = i % 2 == 0 ? "LoadScene" : "UILoading";
                var instance = await ui.OpenAsync(address);
                Check(instance.IsVisible && ui.Close(address) && login.IsVisible, "反复开关后可见性异常");
                await UniTask.NextFrame();
            }
            await UniTask.DelayFrame(3);
            await Game.Res.UnloadUnusedAsync();
            Check(Game.Res.TrackedInstances == before, "临时实例句柄未释放");
            Debug.Log("MyFrameWork UI 与资源回归检查通过");
        }
        finally
        {
            ui.Close("LoadScene");
            ui.Close("UILoading");
            ui.Close("PatchWindow2");
            ui.Close("UIHome");
            ui.Close("UIBattle");
        }
    }

    [MenuItem("MyFrameWork/运行场景往返检查", true)]
    private static bool CanRunScenes() => CanRun();

    [MenuItem("MyFrameWork/运行场景往返检查")]
    private static void RunScenes() => CheckScenesAsync().Forget();

    public static async UniTask CheckScenesAsync()
    {
        Check(Game.UI.IsOpen("SignPanel") && !Game.Scene.IsLoading, "请从 Boot 进入登录页后再运行");
        await UniTask.DelayFrame(3);
        int before = Game.Res.TrackedInstances;
        var ui = Game.UI;
        for (int i = 0; i < 5; i++)
        {
            await Game.Scene.LoadAsync(GameSceneType.MenuUI);
            Check(!ui.IsOpen("SignPanel") && !Game.Scene.IsLoading, "离开入口场景后旧页面未关闭");
            await Game.Scene.LoadAsync(GameSceneType.Enter);
            for (int frame = 0; frame < 300 && !ui.IsOpen("SignPanel"); frame++) await UniTask.NextFrame();
            await UniTask.DelayFrame(4);
            Check(ui == Game.UI && ui.IsOpen("SignPanel") && ui.Get("SignPanel").IsVisible, "返回场景后登录页未恢复");
            Check(!ui.IsOpen("LoadScene") && Game.Res.TrackedInstances == before, "切场景后加载页或实例句柄残留");
        }
        Debug.Log($"场景往返检查通过，5 轮后仍跟踪 {before} 个实例");
    }

    private const string StressMenu = "MyFrameWork/运行 UI 与资源压力检查";
    private static bool stressing;

    [MenuItem(StressMenu, true)]
    private static bool CanStress() => CanRun() && !stressing;

    [MenuItem(StressMenu)]
    private static void RunStress() => StressAsync().Forget();

    public static async UniTask StressAsync()
    {
        Check(CanStress() && Game.UI.IsOpen("SignPanel") && !Game.Scene.IsLoading, "请从 Boot 进入空闲登录页后运行");
        stressing = true;
        try
        {
            await CheckTimerCleanup();
            await UniTask.DelayFrame(3);
            int instances = Game.Res.TrackedInstances;
            int timers = Game.Timers.Count;
            for (int round = 1; round <= 5; round++)
            {
                for (int i = 0; i < 100; i++)
                {
                    var item = await Game.Pool.RentAsync("LoadScene");
                    Game.Pool.Return(item);
                    var page = await Game.UI.OpenAsync(i % 2 == 0 ? "LoadScene" : "UILoading");
                    Check(page.IsVisible && Game.UI.Back(), "压力检查中页面返回失败");
                    if (i % 5 == 0) await UniTask.NextFrame();
                }
                Game.Pool.Clear();
                await UniTask.DelayFrame(4);
                await Game.Res.UnloadUnusedAsync();
                await CheckScenesAsync();
                await Resources.UnloadUnusedAssets();
                GC.Collect();
                Check(Game.Res.TrackedInstances == instances && Game.Timers.Count == timers, "压力检查后实例或任务残留");
                Debug.Log($"压力检查 {round}/5，实例 {instances}，等待 {timers}，托管内存 {GC.GetTotalMemory(false)} 字节，" +
                    $"GameObject {Resources.FindObjectsOfTypeAll<GameObject>().Length}");
            }
        }
        finally { stressing = false; }
    }

    private static async UniTask CheckTimerCleanup()
    {
        var timers = Game.Timers;
        int count = timers.Count;
        float scale = Time.timeScale;
        int ticks = 0;
        const string group = "framework-checks-scaled";
        try
        {
            Time.timeScale = 0;
            var paused = timers.Repeat(0.01f, () => ticks++, group: group);
            await timers.Delay(0.07f, unscaled: true);
            timers.Cancel(group);
            Check(await paused.SuppressCancellationThrow() && ticks == 0, "缩放时间与真实时间混用");
        }
        finally
        {
            Time.timeScale = scale;
            timers.Cancel(group);
        }
        bool failed = false;
        try { await timers.Repeat(0, () => throw new InvalidOperationException("probe")); }
        catch (InvalidOperationException e) when (e.Message == "probe") { failed = true; }
        Check(failed && timers.Count == count, "计时回调异常后任务残留");
    }
}
