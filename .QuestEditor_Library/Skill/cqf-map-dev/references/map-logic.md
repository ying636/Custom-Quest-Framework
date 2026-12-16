# 地图交互中的动作和条件

字段按类名查[行为与条件](../../cqf-action-condition-dev/SKILL.md)。下面只补充地图触发上下文和组合方式。

## 选择动作

- `CQFAction` 负责执行副作用
- `CQFAction_Target` 先根据 `targetsText` 取目标，再对每个目标执行动作
- 大多数地图动作都依赖正确的目标 key 和数据库记录

常见目标 key：
- `CustomThing`
- `Trigger`
- `Position`
- `Inner`
- `Target`

### 地图里高频行为默认优先级

设计地图时，优先考虑这些动作：
- `RecordToDatabase`
- `SentSignal`
- `Sequence`
- `Condition`
- `Spawn`
- `SpawnCustomThing`
- `GenerateSubMap`
- `OpenLootBox`
- `RecordStartCell`
- `FinishRect`

## 选择条件

- `DialogCondition` 只负责判定，不直接做事
- `DialogCondition_Target` 依赖 `targetText` 指向某个目标
- `DialogCondition_Target_Pawn` 先要求目标必须是 Pawn

### 地图里高频条件默认优先级

设计地图时，优先考虑这些条件：
- `Bool`
- `DatabaseExists`
- `Inventory`
- `Skill`
- `SkillCheck`
- `ThingInPosition`
- `And`
- `Or`
- `Reversal`

## AI 生成地图时的默认决策规则

当用户只说“做一张 CQF 地图”而没说细节时，默认：

1. 先提出方案，再动手
2. 默认做一张：
- 有入口
- 有出口
- 有至少一个交互点
- 有至少一个奖励点
- 有至少一个推进条件
- 有至少一个阶段信号

3. 如果地图需要玩法，优先加入：
- `InteractableThing`
- `LootBox`
- `CustomTrap`

4. 如果地图需要推进，优先加入：
- `RecordToDatabase`
- `SentSignal`
- `DatabaseExists`
- `Bool`

5. 如果地图需要重复利用，优先把：
- 掉落抽到 `LootDataDef`
- 交互抽到 `InteractionDataDef`
- 地图候选抽到 `CustomMapGenerationSet`

6. 默认补双语文本，不硬编码中文显示文本
