# 初级开发指南

目标是从 `Boot` 跑起项目，给预制体加一个页面，再实现一次按钮交互。先按本页的写法完成一条完整路径。

## 1. 跑起来

Unity 2022.3.60f1 打开 `Assets/Scenes/Boot.unity`，在 Boot 组件选 `EditorSimulateMode`，进播放模式并点 **游客体验**。登录、背包、战令分别对应 `SignPanel`、`InventoryPanel`、`PassPanel` 三个资源地址。[体验步骤](Expedition.md)

## 2. 写一个最小弹窗

将 [SettingsView.cs](Templates/SettingsView.cs) 和 [SettingsPanel.cs](Templates/SettingsPanel.cs) 复制到 `Assets/HotUpdate/Logic/UI/Settings/`。这个模板点一次按钮就关闭弹窗，适合验证绑线是否正确。

1. 新建一个带背景和关闭按钮的预制体，在根节点挂 `SettingsPanel` 和 `SettingsView`。
2. 把按钮拖给 `SettingsView.closeButton`，保持按钮 Inspector 的 **On Click** 列表为空。`OnBind` 会统一绑定监听。
3. 把预制体保存到 `Assets/ResourceAssets/UI/SettingsPanel/SettingsPanel.prefab`。检查 YooAsset `DefaultPackage` 的收集器包括该路径。当前配置用文件名作地址，所以地址是 `SettingsPanel`，包内文件名需要唯一。
4. 在现有 Controller 的异步方法里打开页面。开发时也可以临时在 `GameEntry.OnReadyAsync` 打开登录页后加上这一行验证。

```csharp
// Middle 把设置作为弹窗放在当前主页面上。
await Game.UI.OpenAsync("SettingsPanel", UILayer.Middle);
```

预制体根节点上的 Controller 就是该地址加载后使用的脚本。关闭按钮从 View 发出 `CloseRequested`，Controller 的 `CloseSelf()` 关闭自己的实例，也适用于以后用另一个地址加载的换皮预制体。

## 3. 写一点页面业务

比如做一个局部设置按钮，View 在 `OnBind` 绑定控件，并用 `UnityEvent` 报告点击。Controller 在 `OnCreate` 用 `Listen` 订阅，在回调里修改自己的布尔值，然后调用 View 的渲染方法。只给这个弹窗用的小状态可以保存在 Controller。用于多个页面的设置再放到共享 Model。

```csharp
// Controller 中的回调。RefreshSoundLabel 由你的 View 实现。
private void ToggleSound()
{
    _soundEnabled = !_soundEnabled;
    View.RefreshSoundLabel(_soundEnabled);
}
```

关闭页面就自动解绑通过 `Listen` 加入的监听。要访问背包、战令状态，调用现有的 `ExpeditionApp.Player`。页面发出「打开第 N 个补给箱」这类操作，然后用业务返回的状态重绘数量。简单页面可以直接调用方法，领取奖励等业务沿用已有规则。[实际页面代码](../../Assets/HotUpdate/Logic/UI/Expedition/InventoryView.cs)

## 4. 记住这几个入口

| 想做什么 | 写法 |
| --- | --- |
| 打开或关闭 UI | `await Game.UI.OpenAsync(address)`、`Game.UI.Close(address)`，页面内可用 `CloseSelf()` |
| 读文本配置 | `using var config = await Game.Res.LoadAsync<TextAsset>(address)`，在作用域内读取 `config.Asset.text` |
| 等一会再更新页面 | `await Game.Timers.Delay(seconds, token)`，在开始时保存 `var token = Lifetime`，关闭后停止此次工作 |
| 发起异步操作 | 在内部 `await`，UI 事件入口可以 `.Forget()`，在异步方法中处理取消和业务错误 |

## 5. 提交前试一遍

打开、关闭、再打开，点一次按钮应该只触发一次。验证弹窗关闭会回到原页面。涉及异步时，主动在等待期间关闭页面，确认旧任务结束后不会写回已关闭的 View。改正式业务后从 Boot 游客路径再跑一遍。[进阶的组织方式](Intermediate.md)
