# 动作链设计与验证

## 参数阅读规则

在 CQF 里，真正决定 XML 可写字段的不是类名直觉，而是源码里的：
- `SaveToXElement()`
- `ExposeData()`

因此写 XML 时遵守：
- 不要猜字段名
- 不要把翻译文本字段和内部 key 混用
- `targetsText`、`recordKey`、`signal` 通常是内部标识，不是显示文本
- `targetText` 指向单个目标 key
- `targetsText` 指向目标 key 列表

参数理解的统一方式：
- `输入目标`
- 这个动作 / 条件会从哪里取目标
- `关键参数`
- XML 里最核心的字段
- `参数含义`
- 字段到底控制什么
- `典型组合`
- 和哪些动作 / 条件最常连用
- `常见坑`
- 最容易配错的地方

## 典型组合

### 组合 1：记录后再判断

链路：
- `CQFAction_RecordToDatabase`
- `DialogCondition_DatabaseExists`

适合：
- 先记住入口 / 钥匙 / Boss / 位置
- 后续再判定是否存在

### 组合 2：条件通过后发信号

链路：
- `DialogCondition_*`
- `CQFAction_SentSignal`

适合：
- 开门
- 激活出口
- 推阶段

### 组合 3：交付物品换奖励

链路：
- `DialogCondition_Inventory`
- `CQFAction_ConsumeInInventory`
- `CQFAction_Spawn` 或 `CQFAction_GainMood`

适合：
- 提交材料
- 交换物资
- 祭品

### 组合 4：技能检定决定后果

链路：
- `DialogCondition_SkillCheck`
- `CQFAction_Condition`
- 成功 / 失败动作链

适合：
- 破解
- 侦查
- 修理

### 组合 5：阶段布尔值控制流程

链路：
- `CQFAction_SetBool`
- `DialogCondition_Bool`

适合：
- 剧情阶段
- 一次性事件
- 任务推进

### 组合 6：群组批量处理

链路：
- `CQFAction_RecordToGroup`
- `CQFAction_DoActionForGroup`

适合：
- 一批敌人
- 一批对象
- 一批出口 / 陷阱

## 设计运行时逻辑时的默认顺序

1. 先定目标
- 谁是 `Trigger`
- 谁是 `CustomThing`
- 是否需要额外 key

2. 再定条件
- 这个逻辑是否应该先判定

3. 再定动作
- 成功后做什么
- 失败后做什么

4. 再定数据库
- 哪些对象或位置需要跨阶段保留

5. 再定信号
- 是否要通知下一步

## 常见坑

- 把 `Condition` 当成 `Action`
- 把 `Action` 当成显示条件
- 没记录对象就直接引用数据库 key
- `recordKey` 命名混乱，后续动作接不上
- 发了信号但没人监听
- 发送信号时没有携带目标 `SignalArgs`
- `QuestPart_DoCQFActions` 接收信号后丢弃了 `signal.args`
- `CQFAction_SentSignal` 未继承 `CQFAction_Target`，导致不能通过 `targetsText` 获取数据库目标
- 用显式数据库目标替换全部信号上下文目标，导致 `Trigger`、`CustomThing` 等参数丢失
- 直接修改 `quest.description` 添加动态描述，而没有使用 `QuestPart_DescriptionPart`
- 忘记 `addQuestPrefix`
- `targetsText` 写了不存在的 key
- 长期状态写进临时数据库
- 需要通用逻辑时却把它硬绑进地图对象
- 靠猜字段名写 XML，而不查真实字段

## 命名建议

### recordKey

建议使用稳定、语义化命名：
- `MainEntrance`
- `BossPawn`
- `KeyTerminal`
- `ExitCell`
- `RewardChest`

避免：
- `aaa`
- `test`
- `key1`
- 中文和英文随意混搭

### signal

建议按“阶段 / 对象 / 结果”命名：
- `Stage1Started`
- `BossRoomUnlocked`
- `TerminalActivated`
- `ExitEnabled`
