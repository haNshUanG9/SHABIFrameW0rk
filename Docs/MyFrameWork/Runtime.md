# 运行与构建

## 启动

项目使用 Unity 2022.3.60f1。`Boot` 负责初始化 YooAsset、更新 DefaultPackage、准备代码和载入 `Enter`。首包的 `PatchWindow` 在资源包可用前通过 Unity Resources 创建。`Boot` 加载程序集后直接载入 `Enter`，由入口创建持久化的 `Game` 根节点。

- 日常开发可在 Boot 组件选择 `EditorSimulateMode`。编辑器使用项目已编译的程序集，避免重复加载。测试离线资源时选择 `OfflinePlayMode`。
- Windows 播放器使用 IL2CPP。Boot 先按 `Assets/ResourceAssets/Config/AOTDLLText.txt` 补充元数据，再按 `HotUpdateDLLText.txt` 加载 `MyFrameWork.dll` 和 `HotUpdate.dll`。GDNet 在 AOT 侧。热更新业务只依赖 `Game.Net`。
- `GameEntry` 挂在 Enter 场景，配置网络和加载页，按地址打开登录页。Controller 由预制体根节点提供。

## 资源所有权

业务通过 `Game.Res` 加载、实例化和查询 `Version`，切场景用 `Game.Scene.LoadAsync`。`Game.Res` 和 `Boot` 共用首包程序集 `MyFrameWork.AssetRuntime` 中的 `PackageAssets` 和 `AssetRef<T>`。`HotUpdate` 与 `MyFrameWork` 不直接引用 YooAsset。首次迁移需重建首包，后续仅变更热更新代码和普通资源时可沿用该首包的 AOT 元数据。

```csharp
using var lease = await Game.Res.LoadAsync<TextAsset>("AOTDLLText");
string text = lease.Asset.text;
var instance = await Game.Res.InstantiateAsync(address, parent);
UnityEngine.Object.Destroy(instance);
```

| 资源 | 谁释放 |
|---|---|
| `LoadAsync<T>` | 调用者持有 `AssetRef<T>`。不再使用时 `Dispose()`，允许重复释放。绑定到长期显示的对象时要保留句柄 |
| `InstantiateAsync` | 资源管理器在实例销毁后的 `LateUpdate` 释放。失活和隐藏保留句柄，避免未激活的对象漏掉 `OnDestroy` |
| `Game.Pool.RentAsync(address, parent)` | 归还用 `Game.Pool.Return(instance)`。`Game.Pool.Clear()` 只销毁闲置实例。租出时先 `OnReset`，再运行 `initialize` 并激活。归还时先失活再 `OnReturn` |
| `UISprite.SetAsync(address)` | 挂在 Image 上。后一次请求生效，旧图和迟到的结果自动释放，复用时可调用 `Clear()` |
| `Game.Audio.PlayBGMAsync(address)` | 默认循环。切歌成功、`StopBGM()` 或管理器销毁时释放 |
| 单场景 | YooAsset 随场景卸载回收成功的场景句柄，失败由框架释放 |

传入取消令牌时，资源层等待共享 I/O 结束再释放当前句柄。UI 关闭会立即结束页面等待。清理缓存可在实例销毁和归还完成后调用 `await Game.Res.UnloadUnusedAsync()`。

## 从旧接口迁移

- 旧的两份配置读取器和 XML 单例已移除。YooAsset 地址指向 `TextAsset`。逐行读取用 `await Game.Res.ReadLinesAsync(address, HandleLine, token)`，保留空行，处理结束或异常时自动释放句柄。整份配置用 `LoadAsync<TextAsset>` 读取后按格式解析。旧的 `StreamingAssets` 文件需要先纳入 YooAsset 收集范围。
- 本地文件工具统一接收完整路径。`FileTool.CreateFile` 对已有文件保留原内容，`GetFiles(directory, "*.txt")` 按模式筛选。读取不存在的文件返回 `null`，列出不存在的目录返回空数组。
- 旧的单例基类、UI 状态机和单独的 FSM 注册入口已移除。游戏状态机直接绑定宿主，需要联动时通过 `machine.BindEvents(architecture)` 订阅枚举事件。`Assets/link.xml` 保留 MonsterLove 运行库，供后续热更新代码使用。
- 无业务调用的 `SL.Wait`、MEC、`UniTimer` 和旧主线程调度组件已移除。业务延时与分组统一使用基于 UniTask 的 [Game.Timers](README.md#复用与计时)，页面关闭时通过 `Lifetime` 取消等待。
- 本次调整包含 AOT 程序集和预制体脚本归属变化。首次部署需更新首包，之后基于对应版本的 AOT 元数据生成补丁。

## GDNet

GDNet 内部的定时任务统一用 `TimerManager.Schedule.AddSchedule`，取消用 `RemoveSchedule(id)`。浮点数传秒，`long` 传毫秒。条件回调返回 `true` 继续，`false` 停止。业务层通过 `Game.Events` 收发网络状态通知，不依赖 GDNet 的计时器。

### 本机联调

在项目根目录用 .NET 10 SDK 启动一个独立服务，看到 `READY` 后再连接。默认使用 `tcp`、端口 `9543` 和 `127.0.0.1`。以下命令选择 KCP。

```powershell
dotnet run --project Server/Server.csproj -c Release -- kcp 9543
```

1. 在 `Assets/ResourceAssets/Scenes/Enter.unity` 的 `GameEntry` 上设置 `serverHost` 为 `127.0.0.1`，`serverPort` 为 `9543`，`transport` 为 `KCP`。保存场景。编辑器模拟模式下直接运行，离线模式先[更新资源包](#生成离线包)。
2. 从 `Boot` 进入登录页，点击登录发起握手。默认连接本机 TCP 9543。注册、登录、背包和战令通过 `GameProtocol.Expedition` 请求结算。游客模式使用独立本地存档。见[业务说明](Expedition.md)。
3. `Ctrl+C` 退出服务。命令行参数依次为协议、端口、绑定的 IPv4 地址。端口 `0` 让系统分配端口，实际地址见 `READY`。一个进程只监听一种协议。命令行的 `udp` 和 `gcp` 都启动 GCP。仅限可信环境联调，账号服务限本机回环，传输未加密，请使用测试密码。

### 连接和请求

场景统一配置后，各页面只使用 `Game.Net`。以下示例在 Controller 的异步方法中运行，`GameProtocol` 位于 `MyFrameWork.Shared`。

```csharp
if (!await Game.Net.ConnectAsync(Lifetime)) return;
var reply = await Game.Net.RequestAsync<string>(GameProtocol.Echo, Lifetime, "你好");
UnityEngine.Debug.Log(reply);
```

业务在 Unity 主线程调用。`Game.Net.Send(protocol, payload)` 用于双方另行约定的单向消息。页面传入 `Lifetime`，关闭页面只取消自己的等待。主动退出使用 `Game.Net.Disconnect()`，可重复调用。切服统一在入口或业务 System 调用 `Game.Net.Configure(host, port, TransportType.KCP)`，旧的两参数调用默认选择 TCP。切服或更换协议会先断开现有连接，当前只维护一条会话。

- `Game.Net.State` 提供 `Disconnected`、`Connecting`、`Connected`、`Reconnecting`、`Failed` 五种状态。`ExpeditionController<T>` 在 `OnCreate` 用 `Listen(Game.Events.RegisterEvent<NetworkStateChanged>(NetworkChanged))` 订阅，关闭时自动解绑，隐藏时忽略提示。连接成功只表示 GDNet 握手完成。
- 首次连接等待上限为 15 秒。重复连接共享结果。已建立的连接意外中断时由 GDNet 尝试恢复，默认最多 10 次，配置间隔为 2 秒，握手和系统连接等待会影响实际耗时。恢复期间调用 `ConnectAsync` 会等这一轮结果。收到服务端明确关闭、重试耗尽或恢复超时后，状态变为 `Failed`，可再次调用 `ConnectAsync`。业务自己决定是否需要重新登录或同步数据。
- 请求默认等待 5 秒，读取第一个返回值并检查类型。超时抛出 `TimeoutException`，调用者取消、断线或切服会结束等待并移除本地请求记录。取消不能撤回已送达服务端的操作。领取奖励等写操作应由服务端去重，框架不会自动重发。
- 播放模式下断开现有连接，执行 **MyFrameWork → 运行 GDNet 回环检查**。测试使用真实 GDNet 服务类和本机临时端口。TCP 覆盖并发握手、请求匹配、取消、超时、断线恢复、重试耗尽、手动重连和切服。GCP 和 KCP 覆盖分片、主动断开再连接、模拟心跳超时回调后连续恢复两次，并检查服务端沿用原玩家对象。请等到控制台出现三种协议回环检查通过的消息。

### 工程边界与协议选择

- [Server/Program.cs](../../Server/Program.cs) 负责监听和处理请求。新业务在服务端实现处理逻辑，响应沿用请求的协议号和 Token，避免同协议的多个请求串包。
- [GameProtocol.cs](../../Assets/MyFrameWork/Shared/GameProtocol.cs) 是两端共用的协议源文件。Unity 将它编入 MyFrameWork，独立服务端通过 `Shared/Shared.csproj` 引用。同目录只放不依赖 Unity 的 C# 约定。新增自定义数据类型还需要两端注册一致的序列化规则。`UserId` 是传输标识，UDP 重连后可能变化，持久业务数据应使用业务账号标识。
- [内嵌包](../../Packages/com.gamedesigner.network/NOTICE.md) 来自 GDNet `a6e2e98`。双端共用传输源码，Unity 复用项目 UniTask。WebGL 需要单独适配。

| 上游客户端 / 服务端 | 适用场景与限制 |
|---|---|
| `TcpClient` / `TcpServer` | 登录、大厅、背包等可靠有序交互。丢包时后续数据可能等待前面的重传 |
| `UdpClient` / `UdpServer` | 这版封装使用 `GcpKernel`，也提供 `GcpClient` / `GcpServer` 别名。按 GDNet 的 GCP 方式处理 UDP 数据，不能把它当作裸 UDP 或和 KCP 互通 |
| `KcpClient` / `KcpServer` | KCP 在 UDP 上提供可靠传输。实时对战可按目标网络条件对比延迟、流量和 CPU，尤其注意弱网重传和有序等待 |

默认先用 TCP。需要优化实时交互时，在目标地区、设备和弱网条件下对比 GCP、KCP 的响应延迟、重传流量和 CPU。切换时两端协议必须一致。若要同时连接大厅和战斗服，还需扩展多会话管理。

## 生成离线包

1. 在当前平台安装匹配的 HybridCLR 9.1.0，选择 IL2CPP。确认 YooAsset 收集器的 DefaultPackage 包含 UI、Scenes、Config、Codes 和所需资源。
2. Windows x64 可直接执行 **MyFrameWork → 构建 Windows x64 首包**，脚本只把 Boot 放入播放器，产物在 `Bundles/Win64-<首包版本>`。已执行此操作可跳到第 4 步。其他平台执行 **MyFrameWork → 生成热更新代码和离线资源**。这会生成 HybridCLR 桥接代码和裁剪后的程序集，校验两份清单，按清单写入 `Assets/ResourceAssets/Codes`，再生成带版本号的离线包和内置索引。脚本入口为 `FrameworkBuild.BuildOffline`。已存在的旧包文件不会被此菜单主动清空。
3. 以 Boot 为第一场景构建播放器。变更 AOT 依赖、桥接签名或原生代码后需要重新构建客户端。只替换热更新 DLL 时也要同步更新 YooAsset 清单与包文件。
4. 执行 **MyFrameWork → 验证热更首包基线**，检查当前平台、版本、清单和 AOT 文件。日常开发使用 `EditorSimulateMode` 可跳过首包构建。
5. 从 Boot 进入空闲登录页，在播放模式执行 **MyFrameWork → 运行登录页回归检查**，覆盖状态回调、定时组暂停取消、对象池复用 32 次、加载页交替开关 24 次和资源回收。另一个菜单 **运行场景往返检查** 会真实切换 `MenuUI` 与 `Enter` 共 5 轮，检查登录页和已跟踪实例数。**运行 UI 与资源压力检查** 会执行 5 轮，每轮开关 100 次 UI、租还 100 次对象、往返场景 5 次，记录托管内存和 GameObject 数量。该检查会清空闲置池、卸载闲置资源并触发垃圾回收。请在独立播放会话中运行，避免与其他检查并发。

`Enter.OnReadyAsync` 在上一轮场景清理结束后执行。场景初始化逻辑写在此处，避免在 `Start` 中提前打开随后会被清理的页面。

当前验证范围是 Windows x64 和本机 GDNet 回环。[补丁构建和发布](Expedition.md#热更新)需要配置项目的 HTTPS 资源目录。上线前仍需正式鉴权服务和加密传输。
