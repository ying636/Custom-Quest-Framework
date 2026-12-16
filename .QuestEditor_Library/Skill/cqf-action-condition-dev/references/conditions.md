# 条件字段与 XML

## DialogCondition 分类

### 状态类

- `DialogCondition_Bool`
- `DialogCondition_QuestState`
- `DialogCondition_QuestIsGenerated`

### 数据库 / 群组类

- `DialogCondition_DatabaseExists`
- `DialogCondition_GroupExists`

### Pawn 属性类

- `DialogCondition_Skill`
- `DialogCondition_SkillCheck`
- `DialogCondition_Hediff`
- `DialogCondition_Trait`
- `DialogCondition_Age`
- `DialogCondition_PrisonerOrSlave`
- `DialogCondition_Thought`

### 物品 / 容器 / 位置类

- `DialogCondition_Inventory`
- `DialogCondition_ThingInPosition`
- `DialogCondition_ContainerIsFull`
- `DialogCondition_CapturedPawn`

### 逻辑容器类

- `DialogCondition_And`
- `DialogCondition_Or`
- `DialogCondition_Reversal`

### 概率类

- `DialogCondition_Chance`

示例只演示字段结构。省略号和占位值须按上下文替换。类名、字段和序列化方式以目标版本的 `ActionAndCondition` 与对应 `SaveToXElement` 为准。

## 按类型查字段

### DialogCondition_Bool

作用：
- 检查布尔值是否成立

输入目标：
- 不依赖目标

关键参数：
- `boolName`（`string`）：要检查的布尔值 key
- `failReason`（`string`）：失败时显示文本

适合：
- 阶段锁
- 一次性事件门

常见坑：
- 不区分任务 bool 和全局 bool 的来源语义

```xml
<li Class="QuestEditor_Library.DialogCondition_Bool">
  <boolName>MyBoolKey</boolName>       <!-- [NoTranslate] 键名 -->
  <failReason>Not completed</failReason>
</li>
```

### DialogCondition_DatabaseExists

作用：
- 检查数据库里是否存在某个 key

输入目标：
- 不直接用 `targetText`
- 直接按 `targetKey` 去指定数据库查

关键参数：
- `targetKey`（`string`）：数据库 key
- `needSpawned`（`bool`）：若记录的是对象，是否要求它仍存在 / 已生成
- `checkQuestDatabase`（`bool`）：查任务数据库
- `checkTemporaryDatabase`（`bool`）：查临时数据库
- `checkGlobalDatabase`（`bool`）：查全局数据库
- `failReason`（`string`）：失败时显示文本

适合：
- 检查对象是否已记录
- 检查关键位置是否已准备好

常见坑：
- 数据明明写进 quest database，却只查 temporary

```xml
<li Class="QuestEditor_Library.DialogCondition_DatabaseExists">
  <targetKey>MyRecordedKey</targetKey>  <!-- [NoTranslate] 数据库 key -->
  <checkQuestDatabase>true</checkQuestDatabase>      <!-- 检查任务数据库 -->
  <checkTemporaryDatabase>false</checkTemporaryDatabase>
  <checkGlobalDatabase>false</checkGlobalDatabase>
  <needSpawned>true</needSpawned>                    <!-- 要求目标仍存活/生成 -->
</li>
```

### DialogCondition_GroupExists

作用：
- 检查目标或群组是否存在

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：当前检查目标 key
- `targetKey`（`string`）：group 的 key
- `needSpawned`（`bool`）：是否要求成员仍然存在
- `failReason`（`string`）：失败时显示文本

适合：
- 多目标流程
- 批量敌人流程

```xml
<li Class="QuestEditor_Library.DialogCondition_GroupExists">
  <targetText>Trigger</targetText>
  <targetKey>GroupKey</targetKey>      <!-- 群组 key -->
  <needSpawned>true</needSpawned>
  <failReason>Group not found</failReason>
</li>
```

### DialogCondition_QuestState

作用：
- 检查某个任务状态

关键参数：
- `quest`（`QuestScriptDef` / `Def`）：任务定义
- `state`（`string` / `enum-like`）：任务状态
- `failReason`（`string`）：失败时显示文本

适合：
- 任务阶段门

```xml
<li Class="QuestEditor_Library.DialogCondition_QuestState">
  <quest>QuestScriptDefName</quest>    <!-- QuestScriptDef.defName -->
  <state>Ongoing</state>               <!-- 可选：Ongoing/Ended/Success/Fail -->
  <failReason>Quest not active</failReason>
</li>
```

### DialogCondition_Skill

作用：
- 固定技能门槛

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：要检查哪个 Pawn
- `skill`（`SkillDef` / `Def`）：技能定义
- `level`（`int`）：门槛值
- `needToBeGreater`（`bool`）：`>=` 还是 `<=`
- `failReason`（`string`）：失败时显示文本

适合：
- 开锁
- 挖掘
- 分析

```xml
<li Class="QuestEditor_Library.DialogCondition_Skill">
  <skill>Crafting</skill>              <!-- SkillDef.defName -->
  <level>4</level>                     <!-- int 等级 -->
  <needToBeGreater>true</needToBeGreater>  <!-- bool >= 还是 <= -->
  <failReason>Need better skill</failReason>
</li>
```

### DialogCondition_SkillCheck

作用：
- 概率型技能检定

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：要检查哪个 Pawn
- `skill`（`SkillDef` / `Def`）：技能定义
- `checkModifier`（`float`）：检定修正值，影响成功率
- `failReason`（`string`）：失败时显示文本

适合：
- 破解
- 说服
- 风险交互

常见坑：
- 把它当固定门槛；它本质是检定

```xml
<li Class="QuestEditor_Library.DialogCondition_SkillCheck">
  <skill>Medicine</skill>
  <checkModifier>0.5</checkModifier>   <!-- float 难度修正 -->
  <failReason>Check failed</failReason>
</li>
```

### DialogCondition_Hediff

作用：
- 检查目标是否有某个 Hediff 及其严重度

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：目标 Pawn key
- `hediff`（`HediffDef` / `Def`）：Hediff 定义
- `severity`（`float`）：严重度门槛
- `needToBeGreater`（`bool`）：是否要求大于等于该严重度
- `failReason`（`string`）：失败时显示文本

适合：
- 状态门
- 感染 / 中毒分支

```xml
<li Class="QuestEditor_Library.DialogCondition_Hediff">
  <targetText>Trigger</targetText>
  <hediff>HediffDefName</hediff>
  <severity>0.5</severity>             <!-- float 最低严重度 -->
  <needToBeGreater>true</needToBeGreater>
  <failReason>Missing hediff</failReason>
</li>
```

### DialogCondition_Trait

作用：
- 检查 Trait 及程度

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：目标 Pawn key
- `trait`（`TraitDef` / `Def`）：Trait 定义
- `degree`（`int`）：Trait 程度
- `needToBeGreater`（`bool`）：是否按大于等于判定
- `accurate`（`bool`）：是否严格按 degree 精确匹配
- `failReason`（`string`）：失败时显示文本

适合：
- 特性分支
- 人物专属选项

```xml
<li Class="QuestEditor_Library.DialogCondition_Trait">
  <targetText>Trigger</targetText>
  <trait>Kind</trait>                  <!-- TraitDef.defName -->
  <degree>0</degree>                   <!-- int 程度 -->
  <needToBeGreater>true</needToBeGreater>
  <accurate>false</accurate>           <!-- bool 精确匹配 -->
  <failReason>Wrong trait</failReason>
</li>
```

### DialogCondition_Inventory

作用：
- 检查目标背包物品

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：目标 Pawn key
- `requirations`（`List<CQFThingDefCount>`）：需要的物品列表
- `failReason`（`string`）：失败时显示文本

适合：
- 交付
- 门禁卡
- 祭品

常见坑：
- 只检查有无，不处理消耗；消耗要另用 `ConsumeInInventory`

```xml
<li Class="QuestEditor_Library.DialogCondition_Inventory">
  <targetText>Trigger</targetText>
  <requirations>
    <li Class="QuestEditor_Library.CQFThingDefCount">
      <thing>Steel</thing>
      <count>5</count>
    </li>
  </requirations>
  <failReason>Missing items</failReason>
</li>
```

库存条件与消耗配对时必须使用相同的固定 `count`。两者会各自调用一次 `RandomInRange`，范围数量可能导致检查值与实际消耗值不一致。

### DialogCondition_ThingInPosition

作用：
- 检查目标是否位于某位置

输入目标：
- `targetText`
- `positionName`

关键参数：
- `targetText`（`string`）：被检查对象
- `positionName`（`string`）：目标位置 key
- `failReason`（`string`）：失败时显示文本

适合：
- 站位机关
- 放置谜题
- 运输逻辑

```xml
<li Class="QuestEditor_Library.DialogCondition_ThingInPosition">
  <targetText>Trigger</targetText>     <!-- 被检查的目标 key -->
  <positionName>CustomThing</positionName>  <!-- 位置 key -->
  <failReason>Not in position</failReason>
</li>
```

### DialogCondition_ContainerIsFull

作用：
- 检查容器是否有内容

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：目标容器 key
- `failReason`（`string`）：失败时显示文本

适合：
- 容器状态判断

```xml
<li Class="QuestEditor_Library.DialogCondition_ContainerIsFull">
  <targetText>CustomThing</targetText>
  <failReason>Container is empty</failReason>
</li>
```

### DialogCondition_CapturedPawn

作用：
- 检查捕获容器中是否有 Pawn

输入目标：
- `targetText`

关键参数：
- `targetText`（`string`）：目标容器 key
- `failReason`（`string`）：失败时显示文本

适合：
- 捕获后续流程

```xml
<li Class="QuestEditor_Library.DialogCondition_CapturedPawn">
  <targetText>CustomThing</targetText>
  <failReason>No captured pawn</failReason>
</li>
```

### DialogCondition_Chance

作用：
- 概率判定

关键参数：
- `chance`（`float`）：概率值，通常为 `0~1`
- `failReason`（`string`）：失败时显示文本

适合：
- 结果随机分支

```xml
<li Class="QuestEditor_Library.DialogCondition_Chance">
  <chance>0.5</chance>                 <!-- float 概率 0~1 -->
  <failReason>Bad luck</failReason>
</li>
```

### DialogCondition_And

作用：
- 所有子条件都满足才通过

关键参数：
- `condition`（`List<DialogCondition>`）：子条件列表

适合：
- 高级门禁
- 多前置要求

```xml
<li Class="QuestEditor_Library.DialogCondition_And">
  <condition>
    <li Class="QuestEditor_Library.DialogCondition_Bool">
      <boolName>CondA</boolName>
    </li>
    <li Class="QuestEditor_Library.DialogCondition_Bool">
      <boolName>CondB</boolName>
    </li>
  </condition>
</li>
```

### DialogCondition_Or

作用：
- 任一条件满足即通过

关键参数：
- `condition`（`List<DialogCondition>`）：子条件列表

适合：
- 多解法
- 备用入口

```xml
<li Class="QuestEditor_Library.DialogCondition_Or">
  <condition>...</condition>
</li>
```

### DialogCondition_Reversal

作用：
- 反转一个条件

关键参数：
- `condition`（`DialogCondition`）：要被反转的单个条件

适合：
- “未完成时才允许”
- “没有某物时才显示”

```xml
<li Class="QuestEditor_Library.DialogCondition_Reversal">
  <condition>...</condition>
</li>
```


## 如何选择条件容器

`InteractionOperation` 和 `InteractionResult` 的 `conditions` 内并列两项即要求两项都通过。嵌套逻辑组合时，`And` 与 `Or` 的 `condition` 是列表，`Reversal` 的 `condition` 是单个对象，直接在该节点上指定 `Class`。

条件类 XML 的节点**必须与 C# 字段名完全一致**，差一个字母或多一个 `s` 就会报 `doesn't correspond to any field`。

| 所在类 | C# 字段名 | XML 节点名 | 常见错误 |
|--------|-----------|------------|----------|
| `DialogCondition_And` | `condition` | `<condition>` | ❌ 写成 `<conditions>`（多 s） |
| `DialogCondition_Or` | `condition` | `<condition>` | ❌ 写成 `<conditions>`（多 s） |
| `DialogCondition_Reversal` | `condition` | `<condition>` | ✅ 容易写对 |
| `InteractionOperation` | `conditions` | `<conditions>` | ✅ 本就带 s |
| `InteractionResult` | `conditions` | `<conditions>` | ✅ 本就带 s |
| `CustomDoor` | `openingConditions` | `<openingConditions>` | ❌ 简写成 `<conditions>` |
| `CustomContainer` | `openingConditions` | `<openingConditions>` | ❌ 简写成 `<conditions>` |

**核心规则**：XML 节点名 = C# 字段名。写 XML 时先看一眼源码的字段名，不要凭语义猜测单复数。

正确写法对比：
```xml
<!-- ✅ DialogCondition_And 内嵌条件用 <condition>（单数，字段名就是 condition） -->
<li Class="QuestEditor_Library.DialogCondition_And">
  <condition>
    <li Class="QuestEditor_Library.DialogCondition_Bool">
      <boolName>DoorUnlock</boolName>
    </li>
    <li Class="QuestEditor_Library.DialogCondition_DatabaseExists">
      <targetKey>KeyCard</targetKey>
      <checkQuestDatabase>true</checkQuestDatabase>
    </li>
  </condition>
</li>

<!-- ✅ InteractionOperation 的条件列表用 <conditions>（复数，字段名就是 conditions） -->
<li Class="QuestEditor_Library.InteractionOperation">
  <interactionText>OpenDoor</interactionText>
  <conditions>
    <li Class="QuestEditor_Library.DialogCondition_Bool">
      <boolName>DoorUnlock</boolName>
    </li>
  </conditions>
  ...
</li>
```
