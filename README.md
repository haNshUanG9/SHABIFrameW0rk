# MyFrameWork · 暮野行记

MyFrameWork 是一个 Unity 游戏开发框架。本仓库用「暮野行记」示范登录、背包和战令。页面通过 YooAsset 地址打开，使用 QFramework 组织共享业务，通过 GDNet 联调客户端与服务端，由 HybridCLR 加载热更新代码。小功能可以直接写在 Controller，跨页面业务再移到 System 和 Model。两种规模使用同一套框架 API。

![暮野行记登录页](Docs/MyFrameWork/Screenshots/login.jpg)

## 下载体验包

在 [GitHub Releases](https://github.com/haNshUanG9/SHABIFrameW0rk/releases) 下载 `DuskTrail-Win64-*.zip` 并完整解压。Windows x64 体验包包含 `Client/Demo.exe`、`Server/Server.exe`、内置资源和第三方许可证。

1. **游客体验**。直接启动 `Client/Demo.exe`，点 **游客体验**，即可访问背包和战令。
2. **注册与登录**。先启动 `Server/Server.exe`，看到 `READY` 再打开客户端。用测试账号注册，体验退出重登后的进度恢复。服务仅用于本机回环，使用 TCP `127.0.0.1:9543`。
3. **验收一轮**。在背包打开补给箱，为角色装备信物，再进入战令签到和领取任务奖励。[完整体验路线](Docs/MyFrameWork/Expedition.md#验收一轮游戏)

## 从源码运行

1. 克隆本仓库，用 Unity Hub 打开仓库根目录。使用 Unity **2022.3.60f1**，打 Windows 首包还需安装 Windows Build Support (IL2CPP)。首次打开等待 Package Manager 和资源导入完成。
2. 打开 `Assets/Scenes/Boot.unity`，确认 Boot 组件为 `EditorSimulateMode`，进入播放模式。YooAsset 用模拟资源包，Unity 使用已编译的代码，可以直接验证业务。
3. 需要账号联调时安装 **.NET 10 SDK**，在工程根目录执行 `dotnet run --project Server/Server.csproj -c Release -- tcp 9543`。连接配置在 `Enter` 场景的 `GameEntry` 组件中。[运行与联调](Docs/MyFrameWork/Runtime.md)

## 按角色阅读

| 面向 | 从这里开始 |
| --- | --- |
| 初级程序员 | 从绑定按钮、按地址打开页面到编写一段业务逻辑。[初级开发指南](Docs/MyFrameWork/Junior.md) |
| 中级程序员 | 用背包与战令划分 View、Controller、System、Model 和双端规则，处理状态、耦合和职责。[中级开发指南](Docs/MyFrameWork/Intermediate.md) |
| 高级程序员 | 阅读程序集边界、资源句柄、UI 生命周期、GDNet 会话和热更基线。[高级开发指南](Docs/MyFrameWork/Advanced.md) |
| 构建与发布 | 从开发验证到 Windows 首包、热更补丁、体验 ZIP 和 GitHub Release。[构建与发布流程](Docs/MyFrameWork/Release.md) |

## 日常工作顺序

**改代码或预制体 → 从 Boot 播放验证 → 运行对应回归检查 → 构建 → 验收产物 → 发布。**

在 **MyFrameWork → 热更新构建窗口**，首次发布或变更 AOT 时展开 **首包与手动工具**，选择 **构建 Windows x64 首包**。基于现有首包改热更代码或普通资源时，点 **一键构建热更补丁**。Windows 体验包走内置资源，联网首包通过 `HostPlayMode` 和 HTTPS 资源地址更新。[打包顺序与发布边界](Docs/MyFrameWork/Release.md)

## 源码导航

| 位置 | 内容 |
| --- | --- |
| [`Assets/HotUpdate/Logic/`](Assets/HotUpdate/Logic) | `GameEntry` 和登录、背包、战令业务 |
| [`Assets/MyFrameWork/`](Assets/MyFrameWork) | 框架服务、资源运行时和双端共用协议、规则 |
| [`Assets/S/`](Assets/S) | 首包装载、资源更新和热更程序集入口 |
| [`Assets/Editor/`](Assets/Editor) | 构建窗口、首包基线校验和回归检查 |
| [`Packages/com.gamedesigner.network/`](Packages/com.gamedesigner.network/NOTICE.md) | GDNet 内嵌运行时和上游许可说明 |
| [`Server/`](Server) | 本机服务端，处理账号、背包和战令存档 |
