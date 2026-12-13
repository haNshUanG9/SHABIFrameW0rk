# 构建、验证与发布

Windows 体验包和 YooAsset 热更补丁是两种交付物。体验包放 **GitHub Release**，给玩家整包下载和解压。补丁由启用联网更新的客户端通过独立 HTTPS 资源目录下载。

## 1. 从开发到验收

1. 在 `EditorSimulateMode` 下从 `Boot.unity` 验证改动。快速核对游客路径，业务涉及账号时再启动本机服务端联调。
2. 运行 **MyFrameWork → 运行背包与战令规则检查**。UI 生命周期或网络有改动时，加跑相应回归。[Unity 回归菜单](Runtime.md)
3. 根据改动选择构建类型。

| 改动 | 构建 |
| --- | --- |
| 初次发布、Boot、GDNet AOT 或原生插件改动 | Windows x64 首包 |
| 已有匹配首包，修改登录、背包、战令业务或普通资源 | 热更补丁 |
| 想给体验者一个新版 ZIP | Windows x64 首包 + 独立服务端 |

## 2. 构建首包

1. 在 Unity Hub 安装 **2022.3.60f1** 和 Windows Build Support (IL2CPP)，切到 Windows x64，选择 IL2CPP。按 HybridCLR Installer 装好匹配的运行时。核对 YooAsset `DefaultPackage` 收集了 UI、Scenes、Config 和 Codes。
2. **体验包**使用 `EditorSimulateMode` 或 `OfflinePlayMode` 配置。Windows 下编辑器模拟模式会回落到离线模式。**联网首包**把 Boot 设为 `HostPlayMode`，`PatchRoot` 指向该平台、该首包独立的 HTTPS 目录，直接包含 `DefaultPackage.version`。保存场景。
3. 打开 **MyFrameWork → 热更新构建窗口 → 首包与手动工具 → 构建 Windows x64 首包**。确认替换工作区基线后，依次执行 `GenerateAll`、整理热更和 AOT DLL、构建 YooAsset 内置包、写入并校验 `PlayerBaseline`、构建客户端。
4. 查看 `Bundles/Win64-<首包版本>/Demo.exe`。归档首包构建对应的源码版本、`Assets/Resources/PlayerBaseline.json`、`Assets/ResourceAssets/Codes`、程序集清单、`Assets/StreamingAssets/yoo` 及 `Bundles/<平台>/PlayerBaselines/<首包版本>/` 的裁剪程序集。沿用此首包出补丁时需要恢复整套配套基线。

## 3. 构建和部署热更补丁

1. 在匹配的首包工作区保存代码与资源，打开 **热更新构建窗口 → 一键构建热更补丁**。要排查基线时可以先点「验证首包基线」。
2. 工具按顺序编译热更 DLL，校验平台、内置包版本、程序集清单和 AOT 哈希，再检查热更代码引用的 AOT 成员，整理 `.dll.bytes` 后打 YooAsset 包。原首包 AOT 继续随补丁使用。
3. 输出在 `Bundles/<平台>/DefaultPackage/<时间>-for-<首包版本>/`。这是完整的 YooAsset 版本目录，客户端按已有内置和缓存 Bundle 计算下载差异。对照报告确认变动和包体积。
4. 发布到对应首包的 HTTPS 目录。首次部署上传该版本全部 Bundle；后续只需补齐服务器缺少的 Bundle。上传新版清单 `.bytes`、`.hash`，校验文件可访问，最后切换 `DefaultPackage.version`。历史版本的清单和被引用 Bundle 保留以支持回退。
5. 重启同一首包的客户端，验证发现版本、下载、加载程序集和登录、背包、战令。把其他基线的版本文件作为兼容性测试时只在测试环境进行。回退时切回同一首包的旧版本号，并确认旧清单和资源仍完备。

## 4. 整理 Windows 体验 ZIP

1. 将 Windows 首包输出目录的完整客户端文件放到临时目录的 `Client/`。保留 `Demo.exe`、同目录 DLL、`Demo_Data/` 及随包资源。
2. 在工程根目录使用 .NET 10 SDK 发布本机服务端。

   ```powershell
   dotnet publish Server/Server.csproj -c Release -r win-x64 --self-contained true -o Bundles/Experience/Server
   ```

3. 将运行说明和许可一起整理。GDNet、KCP 和 Unsafe 许可见内嵌包，字体许可见资源目录中的 `OFL.txt`，.NET 许可随运行时分发。发布前确认新增资源的分发权。

   ```text
   DuskTrail-Win64-<首包版本>.zip
   ├── Client/           Windows x64 Unity 客户端与内置资源
   ├── Server/           自包含服务端，入口 Server.exe
   ├── Licenses/         第三方许可和声明
   └── 开始体验.txt       游客、账号启动顺序和端口
   ```

4. 从一个新目录完整解压 ZIP。游客路径应能直接进背包及战令。账号路径先启服务端，看到 `READY` 再启动客户端，注册测试账号，验证退出重登后的进度。核对 ZIP 文件大小与 SHA-256。

   ```powershell
   Get-FileHash .\Bundles\DuskTrail-Win64-<首包版本>.zip -Algorithm SHA256
   ```

## 5. 创建 GitHub Release

1. 把要公开的源码和文档提交到 GitHub。用带明确版本名的标签定位对应提交。`Bundles/`、构建缓存和本地基线属于本地产物。
2. 打开仓库 **Releases → Draft a new release**，选择标签与目标提交，填写版本说明和已验收范围，上传 `DuskTrail-Win64-*.zip`。给试玩用户指向 **Assets** 下的体验 ZIP；GitHub 自动生成的 `Source code` 归档供开发者使用。
3. 检查附件名称、大小和 SHA-256，发布后用 Release 页面链接再下载一次。面向试玩的版本可标记 **Pre-release**。

[试玩说明及具体验收路线](Expedition.md) · [GitHub Releases](https://github.com/haNshUanG9/SHABIFrameW0rk/releases)
