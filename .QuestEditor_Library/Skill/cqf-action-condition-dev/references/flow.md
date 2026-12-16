# 流程、信号、记录与区域动作

流程控制、信号状态、消息、对话与数据库记录。按 `CQFAction_` 全名检索。

示例只演示字段结构。省略号和占位值须按上下文替换。类名、字段和序列化方式以目标版本的 `ActionAndCondition` 与对应 `SaveToXElement` 为准。

## 流程控制类

### CQFAction_Sequence

作用：
- 顺序执行一串动作

输入目标：
- 不额外取目标
- 直接把当前 `targets` 原样传给所有子动作

关键参数：
- `actions`（`List<CQFAction>`）：子动作列表，按顺序执行

适合：
- 固定流程
- 标准事件链
- 开门后连续做三四件事

典型组合：
- `Message -> RecordToDatabase -> SentSignal`
- `SetBool -> Message -> Spawn`

常见坑：
- 以为它会自动做条件判断；实际上它只负责顺序执行

```xml
<li Class="QuestEditor_Library.CQFAction_Sequence">
  <actions>...</actions>             <!-- List<CQFAction> 子动作 -->
</li>
```

### CQFAction_Random

作用：
- 从动作列表里随机选一个执行

输入目标：
- 继承当前 `targets`

关键参数：
- `actions`（`List<CQFAction>`）：候选动作列表，随机挑一个执行

适合：
- 随机奖励
- 随机事件
- 随机支线效果

常见坑：
- 想做加权概率时不要只用它；需要加权时通常用多个 `Chance` 或外部概率控制

```xml
<li Class="QuestEditor_Library.CQFAction_Random">
  <actions>...</actions>
</li>
```

### CQFAction_Condition

作用：
- 条件全部满足时才执行动作列表

输入目标：
- 条件和动作都使用当前 `targets`
- 它不会创建新目标，也不会自动记录目标

关键参数：
- `conditions`（`List<DialogCondition>`）：需要全部通过的条件列表
- `actions`（`List<CQFAction>`）：条件通过后执行的动作列表

适合：
- 运行时分支
- 条件通过才生成内容
- 条件通过才发信号

典型组合：
- `DatabaseExists -> SpawnCustomThing`
- `Bool -> SentSignal`
- `SkillCheck -> Message / Spawn / SentSignal`

常见坑：
- 把“失败后要执行什么”也写进这里；它只处理“满足时执行”
- 以为条件里的目标会自动变成动作目标；实际上条件和动作只是共享当前传入的 `targets`
- 需要失败分支时，应另写一个互斥的 `CQFAction_Condition`

```xml
<li Class="QuestEditor_Library.CQFAction_Condition">
  <actions>...</actions>             <!-- 条件满足时执行 -->
  <conditions>...</conditions>       <!-- List<DialogCondition> 条件列表 -->
</li>
```

### CQFAction_Chance

作用：
- 按概率执行一个动作

输入目标：
- 当前 `targets`

关键参数：
- `action`（`CQFAction`）：被概率包裹的单个动作
- `chance`（`float`）：概率值，通常为 `0~1`

适合：
- 稀有掉落
- 机关额外效果
- 偶发奖励 / 惩罚

常见坑：
- `chance` 不是百分比文本，`0.5` 才是 50%

```xml
<li Class="QuestEditor_Library.CQFAction_Chance">
  <action>...</action>               <!-- CQFAction 子动作 -->
  <chance>0.5</chance>               <!-- float 概率 0~1 -->
</li>
```

### CQFAction_Loop

作用：
- 循环执行动作列表

输入目标：
- 当前 `targets`

关键参数：
- `loopCount`（`int`）：循环次数
- `actions`（`List<CQFAction>`）：每次循环都执行的动作列表

适合：
- 连续生成
- 连续判定
- 固定次数刷波次

常见坑：
- 循环里如果动作自身会累积副作用，要确认是否真的需要重复多次

```xml
<li Class="QuestEditor_Library.CQFAction_Loop">
  <loopCount>3</loopCount>           <!-- int 循环次数 -->
  <actions>...</actions>
</li>
```

### CQFAction_DelayExecute

作用：
- 延迟一段时间后执行动作列表

输入目标：
- 当前 `targets`

关键参数：
- `delayTime`（`int`）：延迟 tick 数
- `actions`（`List<CQFAction>`）：延迟后执行的动作列表

适合：
- 延时爆炸
- 延时刷怪
- 延时提示

常见坑：
- 延迟后目标可能已不存在，因此依赖对象时应先记录数据库

```xml
<li Class="QuestEditor_Library.CQFAction_DelayExecute">
  <delayTime>2500</delayTime>        <!-- int 延迟 tick -->
  <actions>...</actions>
</li>
```

## 信号 / 状态类

### CQFAction_SentSignal

作用：
- 发送一个信号

输入目标：
- 保留上下文目标，补充 `targetsText` 解析到的目标，只将含 Thing 的项按原键写入 `SignalArgs`。见[信号传参](signals.md)。

关键参数：
- `signal`（`string`）：信号名，内部标识，不翻译
- `signalIsOnlyValidInPart`（`bool`）：是否只在当前地图部件内视为有效
- `addQuestPrefix`（`bool`）：是否自动拼上 `Quest{id}.`

适合：
- 开门
- 激活出口
- 推进阶段
- 通知任务节点

典型组合：
- `InteractableThing -> SentSignal`
- `LootBox(Open) -> SentSignal`
- `Trap -> SentSignal`

常见坑：
- 发了信号，但没人监听
- 忘了 `addQuestPrefix`
- 把显示文本拿来当稳定信号名

```xml
<li Class="QuestEditor_Library.CQFAction_SentSignal">
  <signal>MyEvent</signal>           <!-- [NoTranslate] 信号名 -->
  <addQuestPrefix>true</addQuestPrefix>  <!-- bool 自动加 Quest{id}. 前缀 -->
  <signalIsOnlyValidInPart>false</signalIsOnlyValidInPart>  <!-- bool 仅当前地图部件 -->
</li>
```

### CQFAction_SetBool

作用：
- 设置任务布尔值

输入目标：
- 不依赖目标

关键参数：
- `keyOfBool`（`string`）：当前任务数据库里的布尔值 key
- `valueOfBool`（`bool`）：设置成 `true` 或 `false`

适合：
- 阶段锁
- 一次性事件标记

常见坑：
- 想跨任务持久化时不要用它，要用 `SetGlobalBool`

```xml
<li Class="QuestEditor_Library.CQFAction_SetBool">
  <keyOfBool>BossDefeated</keyOfBool>  <!-- [NoTranslate] 键名 -->
  <valueOfBool>true</valueOfBool>       <!-- bool 值 -->
</li>
```

### CQFAction_SetGlobalBool

作用：
- 设置全局布尔值

输入目标：
- 不依赖目标

关键参数：
- `keyOfBool`（`string`）：全局布尔值 key
- `valueOfBool`（`bool`）：设置成 `true` 或 `false`

适合：
- 全局剧情状态
- 跨任务解锁

常见坑：
- 本地图临时流程不要滥用全局布尔值

```xml
<li Class="QuestEditor_Library.CQFAction_SetGlobalBool">
  <keyOfBool>GlobalEvent</keyOfBool>
  <valueOfBool>true</valueOfBool>
</li>
```

### CQFAction_SetRelation — 设置两个 Pawn 之间的亲缘关系

```xml
<li Class="QuestEditor_Library.CQFAction_SetRelation">
  <relation>Parent</relation>          <!-- PawnRelationDef.defName -->
  <targetA>Trigger</targetA>           <!-- [NoTranslate] 目标 key -->
  <targetB>CustomThing</targetB>
</li>
```

### CQFAction_AddQuestTag — 给目标添加任务标签（使其能收发信号）

```xml
<li Class="QuestEditor_Library.CQFAction_AddQuestTag">
  <tag>QuestKey</tag>                 <!-- [NoTranslate] -->
</li>
```

## 消息 / 对话类

### CQFAction_Message

作用：
- 给玩家显示消息

输入目标：
- 会利用当前 `targets` 做命名参数替换

关键参数：
- `message`（`string`）：消息 key 或文本
- `type`（`MessageTypeDef` / `Def`）：消息类型

适合：
- 反馈
- 警告
- 成功 / 失败提示

典型组合：
- `Condition -> Message`
- `Spawn -> Message`

常见坑：
- 文本硬编码中文
- 忘记它会基于目标做格式化，导致 key 写错

```xml
<li Class="QuestEditor_Library.CQFAction_Message">
  <message>Some text here</message>    <!-- 消息文本（支持翻译 key） -->
  <type>PositiveEvent</type>           <!-- MessageTypeDef.defName -->
</li>
```
type 可选：PositiveEvent / NegativeEvent / NeutralEvent / ThreatBig / ThreatSmall / TaskCompletion / RejectInput / CautionInput / SilentInput

### CQFAction_StartDialog

作用：
- 强制启动正式对话

输入目标：
- 用 `interviewerText / intervieeText` 分别找两个 Thing

关键参数：
- `dialog`（`DialogManagerDef` / `Def`）：对话管理器
- `interviewerText`（`string`）：发起者 key
- `intervieeText`（`string`）：被对话者 key

适合：
- 剧情弹出对话
- 事件强制转入对话树

常见坑：
- 两个目标 key 反了
- 没提前保证对应对象已存在

```xml
<li Class="QuestEditor_Library.CQFAction_StartDialog">
  <dialog>MyDialog</dialog>            <!-- DialogManagerDef.defName -->
  <interviewerText>Trigger</interviewerText>
  <intervieeText>CustomThing</intervieeText>
</li>
```

### CQFAction_EndGame — 结束游戏并显示消息

```xml
<li Class="QuestEditor_Library.CQFAction_EndGame">
  <message>Game over text</message>
</li>
```

### CQFAction_GainMood — 给目标添加心情

```xml
<li Class="QuestEditor_Library.CQFAction_GainMood">
  <thought>ThoughtDefName</thought>    <!-- ThoughtDef.defName -->
  <stage>0</stage>                     <!-- int 阶段索引 -->
</li>
```

### CQFAction_GainExperience — 给目标添加技能经验

```xml
<li Class="QuestEditor_Library.CQFAction_GainExperience">
  <skill>Crafting</skill>              <!-- SkillDef.defName，留空=随机 -->
  <experienceRange>500~1000</experienceRange>  <!-- FloatRange -->
</li>
```

## 数据库记录类

### CQFAction_RecordToDatabase

作用：
- 把目标写入数据库

输入目标：
- 从 `targetsText` 取目标

关键参数：
- `targetsText`（`List<string>`）：要记录哪些目标 key，可以是一个或多个
- `recordKey`（`string`）：存到数据库中的新名字
- `recordToQuestBase`（`bool`）：是否写入任务数据库
- `recordToTemporaryBase`（`bool`）：是否写入临时数据库
- `recordToGlobalBase`（`bool`）：是否写入全局数据库

适合：
- 记录入口
- 记录出口
- 记录钥匙
- 记录 Boss
- 记录关键位置

典型组合：
- `RecordToDatabase -> DatabaseExists`
- `RecordToDatabase -> SentSignal`

常见坑：
- 后续读取时要用 `recordKey`，不是原 `targetsText`
- 三种数据库别乱选

```xml
<li Class="QuestEditor_Library.CQFAction_RecordToDatabase">
  <recordKey>MyKey</recordKey>         <!-- [NoTranslate] 存储 key -->
  <recordToQuestBase>true</recordToQuestBase>     <!-- bool 任务数据库 -->
  <recordToTemporaryBase>false</recordToTemporaryBase>
  <recordToGlobalBase>false</recordToGlobalBase>
</li>
```

### CQFAction_GetThingToRecord

作用：
- 从目标位置上取 Thing，再按记录逻辑写数据库

输入目标：
- 从 `targetsText` 取一个位置或可转成位置的目标

关键参数：
- `targetsText`（`List<string>`）：要取对象的位置 key
- `recordKey`（`string`）：记录到数据库的 key
- `recordToQuestBase`（`bool`）：是否写入任务数据库
- `recordToTemporaryBase`（`bool`）：是否写入临时数据库
- `recordToGlobalBase`（`bool`）：是否写入全局数据库

适合：
- 记住当前位置上的门
- 记住某位置新刷出的对象

常见坑：
- 如果目标位置上没有目标 Thing，就不会得到预期结果

```xml
<li Class="QuestEditor_Library.CQFAction_GetThingToRecord">
  <recordKey>DoorKey</recordKey>
  <recordToQuestBase>true</recordToQuestBase>
</li>
```

### CQFAction_GetCellToRecord

作用：
- 把目标转换成位置后记录

输入目标：
- 从 `targetsText` 取目标，再转成 Cell

关键参数：
- `targetsText`（`List<string>`）：要转换成位置的目标 key
- `recordKey`（`string`）：记录到数据库的 key
- `recordToQuestBase`（`bool`）：是否写入任务数据库
- `recordToTemporaryBase`（`bool`）：是否写入临时数据库
- `recordToGlobalBase`（`bool`）：是否写入全局数据库

适合：
- 记住入口格
- 记住触发点
- 记住刷怪点

```xml
<li Class="QuestEditor_Library.CQFAction_GetCellToRecord">
  <recordKey>EntrancePos</recordKey>
  <recordToQuestBase>true</recordToQuestBase>
</li>
```

### CQFAction_RecordStartCell

作用：
- 记录矩形区域起点

输入目标：
- 从 `targetsText` 取位置

关键参数：
- `targetsText`（`List<string>`）：起点来源 key
- `recordKey`（`string`）：起点存储 key

适合：
- 先记区域起点，再交给 `FinishRect`

```xml
<li Class="QuestEditor_Library.CQFAction_RecordStartCell">
  <recordKey>RoomStart</recordKey>
</li>
```

### CQFAction_FinishRect

作用：
- 结合之前记录的起点，对矩形区域执行动作

输入目标：
- `targetsText` 负责当前终点
- `recordKey` 负责起点

关键参数：
- `targetsText`（`List<string>`）：当前终点来源 key
- `recordKey`（`string`）：之前用 `RecordStartCell` 存的起点 key
- `actions`（`List<CQFAction>`）：对整个矩形区域内格子执行的动作

适合：
- 整房间刷雾
- 整房间刷火
- 批量地格处理

常见坑：
- 忘记先记录起点

```xml
<li Class="QuestEditor_Library.CQFAction_FinishRect">
  <recordKey>RoomStart</recordKey>
  <actions>...</actions>
</li>
```

### CQFAction_RecordToGroup

作用：
- 记录目标到群组

输入目标：
- 从 `targetsText` 取目标

关键参数：
- `targetsText`（`List<string>`）：要加入群组的目标 key
- `recordKey`（`string`）：群组名

适合：
- 批量敌人
- 批量对象
- 批量出口 / 陷阱

```xml
<li Class="QuestEditor_Library.CQFAction_RecordToGroup">
  <recordKey>EnemyGroup</recordKey>
</li>
```

### CQFAction_DoActionForGroup — 对群组内所有目标执行动作

```xml
<li Class="QuestEditor_Library.CQFAction_DoActionForGroup">
  <recordKey>EnemyGroup</recordKey>
  <actions>...</actions>
</li>
```
