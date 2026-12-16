---
name: cqf-action-condition-dev
description: "编写或排查 CQFAction、DialogCondition 及其 XML。用于目标解析、数据库、Quest 信号传参、动态任务描述、交互条件和动作链。"
---

# CQF 行为与条件

先确定触发入口实际传了哪些目标，再把判定交给 `DialogCondition`，把状态变化交给 `CQFAction`。遇到缺失字段先查当前源码根 `.QuestEditor_Library/QuestEditor_Library/ActionAndCondition/`。一个文件可能定义多个类型，按类名搜索。

## 按问题定位

| 任务 | 参考 |
|---|---|
| `targetText`、`targetsText`、MainSite、临时库、交互物默认目标 | [目标与数据库](references/targets.md) |
| 任务收不到信号、丢失触发者、动态任务描述 | [信号与参数](references/signals.md) |
| 顺序、随机、分支、延迟、消息、标记、记录对象和群组 | [流程与记录](references/flow.md) |
| 生成、跨图、职责、物件、容器、事件、视觉与 Lord | [执行动作](references/effects.md) |
| 布尔、技能、背包、位置、与或非等判定 | [条件字段](references/conditions.md) |
| 设计可复用组合、命名或核对失败分支 | [组合示例与检查](references/patterns.md) |
| 编辑器类别、派系字段、搜索和自绘候选项 | [编辑器](references/editor.md) |

按完整类名在 `references/` 检索具体字段。列表里的动作和条件使用 `Class` 指明实际类型，嵌套字段先确认是单对象还是列表。

## 运行时核对

1. 单目标用 `targetText`，多目标用 `targetsText`。`GameTools.GetTarget` 先查上下文。显式实体引用走实体本，其余键先解析地图目标，再查任务、临时和全局数据库。任务外调用先确认 Quest 是否存在。跨阶段使用前先记录对象，临时库只用于当前流程。
2. `CQFAction_Condition` 沿用传入目标。`CQFAction_SentSignal` 合并上下文与显式目标，只发送带 Thing 的项。交互自动信号使用 `SUBJECT`。检查 `addQuestPrefix`、部件范围、监听端以及 `signal.args` 的标签。
3. 分别跑条件通过和拒绝的路径，核对执行次数、写入位置、接收方与玩家可见反馈。每种失败原因单独提示。内部 key 和信号不翻译，显示文本走双语 Key，缺文案时同名占位。
