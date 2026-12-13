# 高级开发指南

目标是能沿着程序集、资源句柄和网络请求定位问题，并判断一次改动需要热更还是重发首包。

## 1. 启动和程序集边界

```text
Boot (Assembly-CSharp) → PatchOperation → YooAsset DefaultPackage
                       → 校验 PlayerBaseline → HybridCLR 加载 AOT 补充元数据
                       → 加载 MyFrameWork.dll → 加载 HotUpdate.dll
                       → 加载 Enter 场景 → GameEntry → Game.UI 打开登录
```

| 位置 | 边界 |
| --- | --- |
| `Assembly-CSharp` | `Boot`、更新流程、首包基线。在热更代码出现之前运行 |
| `MyFrameWork.AssetRuntime` | AOT 资源适配层，持有 YooAsset 句柄。Boot 与可热更的框架调用同一套底层 API |
| `GameDesignerInUnity` | GDNet 嵌入程序集，保留传输及序列化能力，属于 AOT |
| `MyFrameWork` | `Game` 入口、UI 与资源门面、网络适配、QFramework、双端规则 |
| `HotUpdate` | `GameEntry`、View 与 Controller、业务 Architecture |
| `Server` / `Shared` | .NET 服务端编译嵌入的 GDNet 源码，以及客户端共用的协议和规则 |

程序集加载顺序以 `HotUpdateDLLText.txt` 为准。Boot 从独立的 Resources 读取首包基线，对照包内清单和 AOT 哈希。`EditorSimulateMode` 直接用编辑器已经加载的程序集。检查程序集引用和热更边界时，从 [Boot](../../Assets/S/Boot.cs)、[MyFrameWork.asmdef](../../Assets/MyFrameWork/MyFrameWork.asmdef)、[HotUpdate.asmdef](../../Assets/HotUpdate/HotUpdate.asmdef) 入手。

## 2. 资源管理和生命周期

`Game.Res` 将请求交给 `PackageAssets`，统一从 `DefaultPackage` 加载。资源地址来自 YooAsset 收集规则，当前业务 UI 以文件名寻址。给同一种 UI 新增预制体外观时，变更资源地址就能复用 Controller。

| 场景 | 所有权与释放时点 |
| --- | --- |
| 读取 `TextAsset`、音频、图片等 | `LoadAsync<T>` 返回 `AssetRef<T>`。只取字符串可以立即释放。继续使用 `Sprite` 等 Unity 对象时，持有引用直到解绑或换图 |
| 资源实例 | `InstantiateAsync` 通过跟踪组件把资源引用留到实例销毁。销毁、取消或创建失败走框架的收尾路径 |
| 页面 | 通过 `Game.UI.OpenAsync` 获取，同地址共享打开过程。`Close` 从历史移除、取消本轮 `Lifetime` 并释放页面。`Hide` 只改变可见性 |
| 对象池 | 租出的实例由使用者归还，池保留闲置实例以供复用。通过池清理闲置资源 |
| 场景 | 通过 `Game.Scene` 串行组织切换与加载遮罩。成功后清理旧页面及资源，失败时保留原有会话 |

生命周期重点看 `OnBind`、`OnCreate`、`OnOpen` 先于显示后的 `OnShow`。需在绑定时使用的控件直接序列化绑定，避免依赖尚未执行的 `Awake`。取消时检查操作自己的令牌和所属页面，排查「旧请求覆写新界面」时同时核对资源、回调和实例的所有者。[资源适配层源码](../../Assets/MyFrameWork/AssetRuntime/PackageAssets.cs) · [资源释放和 UI 回归](Runtime.md#资源所有权)

## 3. GDNet 双端和连接语义

`GameEntry` 配置 `Game.Net`。`GameNetworkManager` 维护一条会话，向业务暴露连接、请求、单向消息、状态通知。选择传输时两端必须一致。

| 传输 | 本工程用法 |
| --- | --- |
| TCP | 体验包默认。登录、背包、战令等可靠有序交互走 TCP 9543 |
| UDP/GCP | GDNet 的 UDP 客户端与服务端使用 GCP 处理传输，命令行 `udp` 是 `gcp` 的别名 |
| KCP | GDNet 的可靠 UDP 实现，独立客户端/服务端配置，需要测试弱网下的延迟、重传和 CPU |

- **连接与线程**。Unity 业务在主线程调 `Game.Net`。并发连接共享一次握手。重连结果通过状态事件通知，切服会清理旧连接和待处理请求。GDNet 握手成功后业务仍需确认账号会话及进度。
- **关联与取消**。请求依靠协议号与 Token 对上回复。超时、关闭页面或断线会结束本地等待。写请求可能已经在服务端完成，恢复后刷新或按修订号及领取标记确认结果。
- **客户端与服务端边界**。协议约定放在 `GameProtocol.cs`，规则放在 `ExpeditionRules.cs`，服务端以账号和连接维护会话，验证修改并写入存档。传输的 `UserId` 只用于连接语义。
- **部署边界**。体验中的账号服务限制在回环地址，使用测试密码。正式远程账号服务需设计鉴权、加密、会话及服务部署。资源 HTTPS 地址和 GDNet 连接地址各自配置。

[GameNetworkManager.cs](../../Assets/MyFrameWork/Scripts/GameScript/Runtime/Scripts/CommonScripts/Manager/GameNetworkManager.cs) · [双端联调和回环测试](Runtime.md#gdnet) · [GDNet 集成说明](../../Packages/com.gamedesigner.network/NOTICE.md)

## 4. 判定构建范围

- **热更补丁**。修改 `HotUpdate`、可热更的 `MyFrameWork` 或 YooAsset 资源，并通过当前基线的 AOT 检查。
- **新首包**。涉及 Boot、AOT 资源层、GDNet AOT、原生插件、HybridCLR 桥接签名，或新代码用到当前首包裁剪后不存在的依赖时重新构建播放器。
- **双端发布**。改协议、共用规则或服务端存档时，先明确兼容区间，再协调上线客户端和服务端。

归档以平台与首包版本为键。补丁关联准确的首包版本，客户端下载前拦截基线不兼容的版本。AOT 检查是构建阶段的兼容性门槛，最终依据仍是已发布首包的实机回归。[完整构建与发布流程](Release.md)
