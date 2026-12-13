# MyFrameWork 业务开发速查

[初级：从预制体到页面](Junior.md) · [中级：组织同一个业务](Intermediate.md) · [高级：架构与运行时](Advanced.md) · [构建与发布](Release.md)

从 `Assets/Scenes/Boot.unity` 启动。`GameEntry` 是热更新业务入口，负责打开登录页、设置加载页地址和配置 GDNet。快速原型直接在 Controller 里处理业务。需要共享数据时，把业务移到 QFramework 的 System 和 Model，页面的调用方式保持一致。

[启动独立 GDNet 服务，配置 TCP、GCP 或 KCP 并测试回包](Runtime.md#gdnet)

[运行登录、背包与战令，查看界面和热更步骤](Expedition.md)

框架入口统一使用 `Game.UI`、`Game.Res`、`Game.Audio`、`Game.Net`、`Game.Scene`、`Game.Pool`、`Game.Timers` 和 `Game.Events`。资源由 `Game.Res` 按地址加载，[资源所有权](Runtime.md#资源所有权)说明了何时释放。

## 同一种操作只用一个入口

| 需求 | 业务写法 |
|---|---|
| 读取随包更新的配置 | `using var config = await Game.Res.LoadAsync<TextAsset>(address)`，通过 `config.Asset.text` 取内容 |
| 本地文本存档 | `Common.FileTool.WriteFile(path, text)` 覆盖，`WriteLine(path, line)` 追加。路径由 `Path.Combine(Application.persistentDataPath, fileName)` 生成 |
| 频繁复用场景对象 | `await Game.Pool.RentAsync(address, parent)` 和 `Game.Pool.Return(instance)`。根节点实现 `Common.IResetable`，激活前自动重置 |
| 等待与切回主线程 | 业务计时走 `Game.Timers`，页面传入 `Lifetime`。后台任务切回主线程用 `await UniTask.SwitchToMainThread()` |
| 跨页面状态 | 在业务 Architecture 里通过 `RegisterModel`、`RegisterSystem` 管理。引用框架服务统一通过 `Game` 获取 |
| 游戏对象状态机 | 使用 `MonsterLove.StateMachine`。在宿主组件初始化一次 `var machine = StateMachine<Phase>.Initialize(this, Phase.Ready)`，切换用 `machine.ChangeState(Phase.Playing)`。`Phase` 是业务自己定义的 `int` 枚举 |

页面显示和关闭只走 UI 生命周期。框架内部的 `Manager<T>.Shared` 负责组件实例，GDNet 缓存自己的单例只供网络层使用。

## 复用与计时

对象池保持一个入口。挂在根节点的 `Common.IResetable.OnReset()` 负责清掉上次数据，`initialize` 写入本次数据。两步都在对象激活前执行，首次租出甚至早于 `Awake`。需要依赖的组件可在 Inspector 绑定或在 `OnReset` 中取得。归还时先失活，再调用可选的 `OnReturn()`，最后入池。回调抛出异常的对象会销毁。不要在回调中自行激活或归还对象。

```csharp
var item = await Game.Pool.RentAsync(address, content,
    initialize: go => go.transform.localPosition = position, token: Lifetime);
// 从列表移除时归还一次
Game.Pool.Return(item);
```

`Game.Timers` 在主线程运行。业务顺序直接用 `await` 表达，等待至少到下一帧。时间以秒为单位，`unscaled: true` 可在 `Time.timeScale == 0` 时继续计时。`Repeat` 每帧最多执行一次，省略 `count` 会持续到取消。分组只控制已经开始的等待，同组任务共享暂停和恢复，页面生命周期令牌负责取消整个调用链。

```csharp
var token = Lifetime;
await Game.Timers.Frames(2, token);
await Game.Timers.Until(() => IsVisible, token);
await Game.Timers.Delay(0.2f, token, unscaled: true);
await Game.Timers.Repeat(1f, RefreshCountdown, count: 5, token: token, group: "pass");
```

其他回调可调用 `Game.Timers.Pause("pass")`、`Resume("pass")` 或 `Cancel("pass")`。取消会在下一帧结束等待并抛出 `OperationCanceledException`，暂停中的任务也会响应。`Game.Timers.Count` 用于检查尚未结束的等待数。

## 游戏状态与分治

在宿主上初始化一次 `StateMachine<Phase>.Initialize(this, Phase.Ready)`。状态回调沿用 `Ready_Enter`、`Ready_Update`、`Ready_Exit`、`Ready_Finally` 的命名。`int` 枚举可以使用不连续的值。局部逻辑直接调用 `machine.ChangeState(Phase.Playing)`。需要跨模块控制时，把同一台状态机绑定到所属的 Architecture，再由 System 发送枚举事件。

```csharp
var subscription = machine.BindEvents(ExpeditionApp.Interface);
ExpeditionApp.Interface.SendEvent(Phase.Playing);
// 提前结束监听时调用，宿主销毁也会自动解绑
subscription.UnRegister();
```

相同 Architecture 下订阅同一枚举的宿主都会收到广播。每个独立流程使用自己的枚举。需要跟随页面关闭时，用 Controller 的 `Listen(machine.BindEvents(...))` 管理订阅。页面开关继续由 `Game.UI` 管理。

## 做一个设置弹窗

1. 将 [SettingsPanel.cs](Templates/SettingsPanel.cs) 和 [SettingsView.cs](Templates/SettingsView.cs) 放到 `Assets/HotUpdate/Logic/UI/Settings/`。
2. 在同一个预制体根节点挂 `SettingsPanel` 和 `SettingsView`。把关闭按钮拖给 View 的 `closeButton`，Inspector 的 `On Click` 留空。
3. 保存为 `Assets/ResourceAssets/UI/SettingsPanel/SettingsPanel.prefab`。DefaultPackage 使用文件名寻址，保持包内地址唯一。
4. 按 YooAsset 地址打开弹窗。框架从预制体根节点读取 Controller。在编辑器模拟模式下可以立即测试。离线模式先[更新资源包](Runtime.md)。

```csharp
await Game.UI.OpenAsync("SettingsPanel", UILayer.Middle);
Game.UI.Close("SettingsPanel");
```

## Controller 如何复用

`SignPanelControl` 依赖 `SignView` 的表单、校验、提示和事件接口。具体的按钮、清空输入、切换注册表单和分辨率适配都在 `SignPanelView`。另外做平板版时，新预制体挂同一个 Controller 和 `SignView` 的另一个子类。调用处按设备选择地址，再用 `Game.UI.OpenAsync(address)` 打开。Controller 用 `CloseSelf()` 关闭当前实例，换肤后也沿用同一份代码。

可直接查看两套加载页。`LoadScene` 挂 `LoadSceneView` 显示进度条，`UILoading` 挂 `LoadingTextView` 显示文字进度。两者继承 `LoadingView`，共用 `LoadSceneUIControl`。在入口用 `Game.Scene.SetLoadingPage("UILoading")` 就能换样式。`PatchWindow2` 只保留布局，供回归检查验证缺少 Controller 时的回滚。启动时使用的是 `Resources/UI/PatchWindow`。

| 位置 | 负责的事情 |
|---|---|
| View 的 `OnBind` / `OnUnbind` | 绑定控件，维护列表、布局和动画。通过 `Listen` 绑定的监听自动解除 |
| Controller 的 `OnCreate` / `OnDispose` | 通过 `Listen` 绑定 View 和跨模块事件，按需释放自己持有的资源 |
| `OnOpen` / `OnClose` | 初始化或收尾本轮数据。`Lifetime` 在关闭时取消 |
| `OnShow` / `OnHide` | 恢复显示或临时遮住。只在打开时初始化输入，避免返回时清空 |

页面在未激活时完成 `OnBind`、`OnCreate` 和 `OnOpen`，随后激活并调用 `OnShow`。不要在 `Awake` 中初始化这些回调需要的数据。异步写回前检查先前保存的 `Lifetime`，只在事件入口使用 `.Forget()`。

## 事件

View 用 `Listen(button.onClick, ...)` 接收控件输入，通过 `UnityEvent` 表达页面意图。Controller 在 `OnCreate` 里用 `Listen` 绑定，关闭页面时自动解绑。需要返回结果的登录、领奖等操作直接调用 System。

跨模块广播统一使用 QFramework 的 `SendEvent<T>` 和 `RegisterEvent<T>`。框架通知用 `Game.Events`。业务模块内部用所属的 Architecture，发布和订阅要在同一作用域。以下代码摘自网络状态通知的用法。

```csharp
// 网络管理器发布
Game.Events.SendEvent(new NetworkStateChanged(this, state));

// Controller 在 OnCreate 中订阅并托管解绑
Listen(Game.Events.RegisterEvent<NetworkStateChanged>(NetworkChanged));
```

普通对象保存 `RegisterEvent` 的返回值，在结束监听时调用 `subscription.UnRegister()`。页面隐藏期间仍保持订阅，按需检查 `IsVisible`。

## 导航与列表

| 操作 | 行为 |
|---|---|
| `await Game.UI.OpenAsync(address)` | 每个地址一个实例。并发调用共享创建结果，再次打开会置前。同一实例的层级和 `blockBack` 由第一次打开决定，后续调用须传相同配置 |
| `Game.UI.Get(address)` / `Game.UI.IsOpen(address)` | 不触发加载。被遮住的页面仍然算打开，可读取 `IsVisible` |
| `Game.UI.Close(address)` | 从历史中移除、收尾并销毁。加载中关闭会取消本次等待，重复关闭返回 `false` |
| `Game.UI.Back()` | 按 Top、Middle、Base 顺序返回，保留最后一个根页面。`blockBack` 阻止穿透 |
| `await Game.Scene.LoadAsync(GameSceneType.MenuUI)` | 打开加载遮罩，显示加载进度。成功后关闭旧页面，失败保留旧页面 |

Base 同时显示一个页面。Middle 和 Top 叠在页面之上。战令的正式入口是 `PassPanel`。`PassView` 在 `OnBind` 中根据列数创建两排奖励格，翻页和领奖只重绘已有的格子。背包 `InventoryView` 也使用 `LootCell` 和预制体中的 `Content`。`TestTXZController` 是旧示例。

资源所有权、联网和打包步骤见 [运行与构建](Runtime.md)。
