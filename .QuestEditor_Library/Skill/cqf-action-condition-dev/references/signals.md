# 信号传参与动态任务描述

## 交互后没有收到预期目标

先确认信号来源，再核对标签和参数。

| 来源 | 实际行为 |
|---|---|
| `InteractionOperation` 完成交互 | 向 `thing.questTags` 调用 `SendQuestTargetSignals`，使用 `interactionText` 和 `thing.Named("SUBJECT")`。这条自动信号没有 `Trigger`、`CustomThing` 两个标签。 |
| 结果动作中的 `CQFAction_SentSignal` | 继承 `CQFAction_Target`。`Work` 复制上下文，再按键写入 `GameTools.GetTargets` 从 `targetsText` 解析的目标。同名项以后者为准。`RealWork` 只把 `HasThing` 的目标按 `Thing.Named(key)` 写入 `SignalArgs`。纯坐标不会发出。 |
| `QuestNode_DoCQFActions` 创建的 `QuestPart_DoCQFActions` | 先比较 `signal.tag` 与 `inSignal`。每次命中后新建字典，按非空 `label` 接收 `Thing` 或 `TargetInfo`，再传给动作链。其他类型及空标签会被跳过。 |

需要玩家和交互物时检查结果动作实际传入的 `Trigger` 与 `CustomThing`。需要格子时先在可跨阶段读取的数据库中记录，再由接收端按键获取，见[目标解析](targets.md)。排错时分别报告信号未命中、参数类型不支持和目标解析失败。

## 信号名与监听范围

- `addQuestPrefix` 默认开启，有 Quest 时发送 `Quest{id}.信号名`。接收节点用 `HardcodedSignalWithQuestID` 或 slate 的 `inSignal`。核对最终字符串，防止重复前缀。
- 开启 `signalIsOnlyValidInPart` 时检查地图部件生成阶段改写的信号名。可交互物生成时可附加定义名和生成序号。检查监听方是否使用相同后缀。
- 修改信号动作的持久化时保留 `base.ExposeData()`，确保继承的目标字段能保存和恢复。

## 动态任务描述

`CQFAction_AddQuestDescription` 需要有效 Quest 和非空 `description`。它添加 `QuestPart_DescriptionPart`，设置独立的 `inSignalEnable` 和 `Always` 监听模式，发送持有 Thing 的命名目标。参数名沿用目标键，例如 `Target` 对应 `{Target_label}`。查描述替换时先看启用信号和参数，再查翻译 Key。
