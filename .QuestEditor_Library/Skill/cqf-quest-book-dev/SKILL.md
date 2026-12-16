---
name: cqf-quest-book-dev
description: "制作和调试 CQF QuestBookDef 任务书、章节、步骤、目标子类、奖励、Quest 绑定、编辑器与进度检查。"
metadata:
  short-description: CQF任务书系统参考
---

# CQF 任务书

沿 `QuestBookDef → QuestBookChapter → QuestBookStep → QuestBookObjective` 找到定义。进度从 `GameComponent_QuestBook` 中相应的 `QuestBookInstance` 和目标状态检查。普通任务中的 `QuestNode` 或动作信号另查[行为与条件](../cqf-action-condition-dev/SKILL.md)。

按问题查[架构与源码位置](references/architecture.md)对应章节。

- 定义、步骤链接与完成条件看第 1–4 节。进度不更新看第 9–10 节，先确认实例和步骤都已激活。
- 新增目标看第 5–7 节。子类负责自己的检查和参数，`Draw` 绘制通用界面，`DrawSpecial` 扩展专属字段。目标类型在添加时确定。
- 信号目标在收到事件时走 `Process`。只有 `RequiresCheck` 为真的目标才参与每日或手动 `Check`。手动检查无法补发错过的信号。
- 奖励和行为看第 8 节。实际发放用 `CQFThingDefCount`，`QuestBookRewardInfo` 只控制详情展示。验证时分别确认发放、完成动作和后续步骤激活。
- 编辑器与代码目录看第 11–12 节。
