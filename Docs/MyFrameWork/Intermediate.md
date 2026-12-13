# 中级开发指南

目标是把能运行的页面组织成容易修改的功能。以登录、背包、战令为例，这三个页面共享玩家进度，并通过同一个入口完成游客和账号两种结算。

## 1. 先按职责摆放代码

| 层 | 放什么 | 改动示例 |
| --- | --- | --- |
| View | 序列化控件、转发点击、生成列表格子、渲染状态 | 改战令列数、分页布局、按钮位置 |
| Controller | 接收 View 意图、管理等待和禁用按钮、导航、提示、触发重绘 | 打开背包成功后关闭当前页，关闭时取消等待 |
| System | 组织业务动作、选本地或远程执行、更新 Model | 游客本地结算，账号请求服务端，再合并返回状态 |
| Model | 存放跨页面共享的当前状态 | 玩家名、游客标记、背包和战令进度 |
| Shared 与 Server | 双端规则、协议和服务端结算、验证、存档 | 签到限制、奖励去重、过期进度校验 |

代码从 [ExpeditionPage.cs](../../Assets/HotUpdate/Logic/UI/Expedition/ExpeditionPage.cs)、[ExpeditionSystem.cs](../../Assets/HotUpdate/Logic/UI/Expedition/ExpeditionSystem.cs) 和 [ExpeditionRules.cs](../../Assets/MyFrameWork/Shared/ExpeditionRules.cs) 开始读。`ExpeditionApp` 注册的是共用的业务服务和状态，UI 仍按资源地址打开。

## 2. 按变化范围选择耦合

- **一个页面内的小事**用直接调用。例如展开详情、切换筛选、选择页码。局部选择留在 View 或 Controller，删掉页面时可以一起删掉这些逻辑。
- **多个页面共享的数据和规则**放进同一个业务 Architecture。背包、战令都向 `ExpeditionSystem` 取状态或发起命令，奖励入包由同一次业务结算完成，两个页面可以独立调整展示方式。
- **明确需要结果**用直接调用。例如 `await player.Execute(action, index, token)`。调用者处理结果、失败和等待状态，定位问题能顺着调用链走到处理代码。
- **已经发生的事实，多个独立消费者关心**用 QFramework 类型事件。框架通知走 `Game.Events`，业务域事件走所属 Architecture。订阅与发布使用同一作用域。页面用 `Listen(...)` 托管解绑，隐藏期间如果无需刷新就判断 `IsVisible`。

常见演进是先把小功能跑通，出现第二个消费者时抽出共享状态，相同结算有两个入口时把规则收进 System 或 Shared。UI 开关、资源和网络 API 按 [统一入口](README.md#同一种操作只用一个入口) 使用。

## 3. 跟一次「战令领奖」

1. `PassView` 根据等级和当前页刷新普通、进阶奖励格，点击后发出 `ExpeditionAction` 和奖励索引。
2. `ExpeditionController<T>` 挡住重复提交，保存本轮 `Lifetime`，等待 `ExpeditionSystem` 返回。
3. 游客运行 `ExpeditionRules.Apply` 并写入本地存档，账号通过 `Game.Net.RequestAsync` 请求服务端结算。请求带 `revision`，服务端与当前存档核对。重试后由规则判断是否已领取。
4. System 使用返回的新状态更新 Model，Controller 在页面会话有效时重绘。返回的背包数量和战令标记来自同一次结算。
5. 页面关闭只会取消本地等待。已送到服务端的请求仍可能执行。断线恢复后刷新状态，写操作按业务规则去重。

[战令 View](../../Assets/HotUpdate/Logic/UI/Expedition/PassView.cs) · [服务端存档](../../Server/ExpeditionStore.cs)

## 4. 做不同皮肤和动态列表

Controller 持有 View 契约。以 `SignPanelControl : UIController<SignView>` 为例，手机和平板可以各做一个预制体，根节点挂同一个 Controller 以及自己实现的 `SignView` 子类，入口选不同地址。两套加载页 `LoadScene` 和 `UILoading` 已展示这种用法。

动态列表的 `Content` 由对应 View 管理。当前 `PassView` 在绑定时建立两排奖励格，翻页和领奖重用这些格子。`InventoryView` 负责类别、排序和选中状态，背包数量仍来自 Model。独立反复租用的预制体通过 `Game.Pool` 归还，View 临时建的格子随页面销毁。

## 5. 验收改动

| 改动 | 应验证的结果 |
| --- | --- |
| 新增或换皮页面 | 两个地址都能打开、关闭，Controller 可以驱动对应 View |
| 新增背包或战令规则 | 游客与本机账号各走一次，重复提交不会多发奖励 |
| 跨页面联动 | 奖励入包后切到背包可见，退出重登读到一致状态 |
| 新增异步调用 | 加载失败、页面关闭、断开再连接时有明确反馈 |
| 增加协议或修改存档 | 服务端与客户端一起验证，使用旧存档跑迁移或兼容流程 |

先跑 **MyFrameWork → 运行背包与战令规则检查**，再从 Boot 走真实操作。[打包前回归入口](Runtime.md)
