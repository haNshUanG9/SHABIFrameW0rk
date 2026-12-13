# 暮野行记 · 落日山径

用 Unity 2022.3.60f1 打开 `Assets/Scenes/Boot.unity`，进入播放模式。编辑器默认使用 YooAsset 模拟模式，Windows 首包默认读内置资源。登录页可直接选择 **游客体验**。

![旅人登录](Screenshots/login.jpg)

## 联机与存档

从工程根目录运行以下命令。开发环境使用 .NET 10 SDK。Windows 压缩包用户也可以直接运行 `Server/Server.exe`。

```powershell
dotnet run --project Server/Server.csproj -c Release -- tcp 9543
```

看到 `READY` 后点击 **注册账号**，设置 3 至 18 位英文字母、数字或下划线组成的账号以及 8 至 64 位测试密码。账号不区分大小写。进入背包后可从右上角退出登录。再次登录会从服务端读取最新进度。

- 游客使用 `PlayerPrefs` 的 `dusk.guest.s1`，首次改变进度时写入。游客进度与账号互相独立。
- 本机账号使用 GDNet TCP 回环。服务端把加盐密码摘要与玩家状态写入 `%LOCALAPPDATA%/MyFrameWork/Expedition`。可通过环境变量 `EXPEDITION_DATA` 指定目录。每个目录仅启动一个服务进程。
- `Enter` 场景的 `GameEntry` 配置连接。切换 GCP 或 KCP 时，两端协议和端口要一致。账号传输没有 TLS，客户端限定 `127.0.0.1`，服务端也限制回环来源。仅用于本机开发，勿使用真实密码。

## 验收一轮游戏

![旅行背包](Screenshots/bag.jpg)

1. 新账号有 3 个远征补给箱。打开一个后，金币从 1,200 变为 1,400，晨曦药剂从 4 变为 5。可切换分类、按品质排序、点选详情、消耗道具和替换信物。
2. 在装备分类选中铜星罗盘并装备。进入赛季战令，领取装备任务，再点每日签到。战令从 2 级升到 4 级，余 90 XP。签到按 UTC 零点刷新，香港时间为早上 8 点。
3. 花费 300 游戏内星晶确认进阶，单领第一个普通奖励，再点一键领取。前四级的八份奖励全部入包，此时有 180 星晶、4 个远征补给箱。每份奖励只可领取一次。进阶不涉及真实支付。
4. 第二页是第 7 至 12 级。使用药剂和远征手记、完成任务可继续升级。退出再登录，核对已领取标记和物品数量。

![赛季战令](Screenshots/pass.jpg)

## 代码入口

| 位置 | 职责 |
| --- | --- |
| [GameEntry](../../Assets/HotUpdate/Logic/GameEntry.cs) | 配置加载页地址并打开登录页，统一使用 `Game.UI.OpenAsync(address)` 和 `Game.UI.Close(address)` |
| [Sign](../../Assets/HotUpdate/Logic/UI/Sign) 和 [Expedition](../../Assets/HotUpdate/Logic/UI/Expedition) | Controller 调用 System，View 绑定控件并重绘。换皮时用相同 Controller 和对应 View 子类，在入口替换预制体地址 |
| [UI](../../Assets/ResourceAssets/UI) 和 [ExpeditionArt](../../Assets/ResourceAssets/ExpeditionArt) | 登录、背包、战令预制体，山景、图标和中文字体。字体许可见 `OFL.txt` |
| [ExpeditionSystem](../../Assets/HotUpdate/Logic/UI/Expedition/ExpeditionSystem.cs) | QFramework 注册玩家 Model 和业务 System。游客走本地规则，账号请求服务端 |
| [ExpeditionRules](../../Assets/MyFrameWork/Shared/ExpeditionRules.cs) | 两端共用物品、等级、任务和奖励。写操作核对存档修订号，旧请求返回最新状态 |
| [ExpeditionStore](../../Server/ExpeditionStore.cs) | 绑定连接与账号，校验请求，成功后原子替换存档 |

Unity 菜单 **MyFrameWork → 运行背包与战令规则检查** 无需启动服务器，覆盖重复领取、旧请求、解锁、签到、耗尽与满级。登录页还可运行 [UI 与 GDNet 回环检查](Runtime.md)。

## 热更新

Unity 菜单 **MyFrameWork → 热更新构建窗口** 可以集中执行以下构建操作。已具备配套首包时，直接点 **一键构建热更补丁**，成功后点 **打开本次输出目录**。窗口只构建本地文件。展开 **首包与手动工具** 可以重建首包或单独处理 DLL。

1. 本次迁移需要重新构建带 `PlayerBaseline` 的首包。旧客户端需要升级，请为新首包配置独立的资源目录，避免旧客户端请求新版本。构建时选择目标平台、IL2CPP 和匹配版本的 HybridCLR。需要联网更新时，在 Boot 组件将 `PlayMode` 设为 `HostPlayMode`，`PatchRoot` 指向直接包含 `DefaultPackage.version` 的 HTTPS 目录。保存场景，并以 Boot 为首场景。默认离线包不会主动访问远程地址。
2. 运行 **MyFrameWork → 生成热更新代码和离线资源**，再构建播放器。归档首包的 `Assets/Resources/PlayerBaseline.json`、`Assets/ResourceAssets/Codes`、配置清单、内置资源和 `Bundles/<平台>/PlayerBaselines/<首包版本>/` 内的裁剪程序集。归档目录留在构建端。不同平台、不同首包的 AOT 元数据不可混用。
3. 修改热更程序集、预制体或图片后，在对应首包的工作区运行 **MyFrameWork → 生成热更补丁（沿用首包 AOT）**。该步骤重新编译 `MyFrameWork.dll` 与 `HotUpdate.dll`，保留 `Codes` 中的 AOT 文件和内置包。构建先核对内置版本、平台、程序集顺序和 AOT 的 SHA-256，再用 HybridCLR 检查热更代码引用的 AOT 成员。校验失败时恢复配套首包归档或重建首包。产物在 `Bundles/<平台>/DefaultPackage/<补丁时间>-for-<首包版本>/`。
4. 将资源包和对应版本的 `.bytes`、`.hash` 发布到配置的目录，最后发布 `DefaultPackage.version`。保留旧版资源供旧客户端使用。重启启用 Host 模式的客户端，确认下载后加载新代码。更新发生在启动时。客户端读取版本后先核对首包标识，不匹配时提示更新客户端并停止。加载代码前还会核对清单及各 AOT 文件。该机制检查兼容性，不验证补丁发布者身份。
5. 原生插件、GDNet AOT 代码、Boot、裁剪依赖或桥接签名变化时应重建首包。共享规则变化还要同步发布独立服务端，保留现有物品和奖励索引的含义。涉及存档结构变化时先做迁移。
