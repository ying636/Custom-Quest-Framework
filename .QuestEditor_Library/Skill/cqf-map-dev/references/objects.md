# 地图物件 XML 与默认目标

所有自定义物件放在 `<customThings>` 中，每个物件必须指定 `Class`。
基础字段（所有 CustomThingData 共有）：
```xml
<li Class="QuestEditor_Library.CustomThingData_XXX">
  <def>ThingDefName</def>              <!-- ThingDef.defName，必填 -->
  <stuff>Steel</stuff>                 <!-- ⚠️ 有 stuffCategories 时必须写，否则报错 -->
  <position>(x,0,z)</position>         <!-- IntVec3，必填 -->
  <rotation>(0,0,0)</rotation>         <!-- Rot4，默认 North -->
  <customName>CustomNameKey</customName>       <!-- 可选：显示文本走翻译 key -->
  <customDescription>CustomDescKey</customDescription>  <!-- 可选：显示文本走翻译 key -->
  <customInspectText>CustomInspectTextKey</customInspectText>  <!-- 可选：选中物体后的检查文本 key -->
  <color>(1,1,1,1)</color>            <!-- 可选 -->
  <comps>...</comps>                  <!-- 可选：ActionComp 列表 -->
</li>
```

> ⚠️ **stuff 是必填陷阱**：CQF 预制建筑大多有 `stuffCategories`（QE_Cabinet/QE_Bookshelf/QE_Crate/QE_TreasureChest/QE_PressurePlate/QE_Sarcophagus 等），**全部需要写 `<stuff>`**。不写会报 `MakeThing error: ... is madeFromStuff but stuff=null`。只有 `QE_Flash`、`QE_SubMap_Burrow`、`QE_CustomMapEntrance` 等没有 stuffCategories 的才不需要。

## CompCustomText — 自定义名称、描述与检查文本

`CompCustomText` 为带有该组件的 Thing 提供三类运行时文本：

| CustomThingData 字段 | CompCustomText 字段 | 显示位置 |
|----------------------|---------------------|----------|
| `customName` | `useCustomName` + `customName` | 物体名称 |
| `customDescription` | `useCustomDescription` + `customDescription` | 信息页描述 |
| `customInspectText` | `useCustomInspectText` + `customInspectText` | 选中物体时的 Inspect 面板 |

使用规则：
- 目标 ThingDef 必须包含 `CompCustomText`；没有组件时，自定义字段不会生效，三个修改行为会明确记录错误。
- 编辑器的“自定义文本”页签可分别启用三个字段；名称使用单行输入，描述和检查文本支持多行输入。
- `CustomThingData` 保存地图 XML 时只写已启用的文本；生成新地图对象时把字段当翻译 Key 调用 `Translate()`，从存档恢复时保留已保存的实际文本。
- Mod XML 中优先填写翻译 Key，并在中英 `Keyed` 中提供同名条目；英文也可以直接填写原文。
- `CompCustomText.CompInspectStringExtra()` 不应返回尾随换行或空白。原版 `ThingWithComps` 会在不同组件的 Inspect 文本之间自动插入换行，并在开发者模式报告尾随空白错误。
- Thing 子类如果在 `base.GetInspectString()` 后继续追加自己的文本，必须先判断已有内容并使用 `AppendLine()` 分隔；不要直接 `result += text`，否则会与 `customInspectText` 或其他组件文本粘在同一行。

ThingDef 组件示例：
```xml
<comps>
  <li>
    <compClass>QuestEditor_Library.CompCustomText</compClass>
  </li>
</comps>
```

CustomThingData 示例：
```xml
<li Class="QuestEditor_Library.CustomThingData_InteractableThing">
  <def>MyInteractableThing</def>
  <position>(10,0,10)</position>
  <customName>MyThing_Name</customName>
  <customDescription>MyThing_Description</customDescription>
  <customInspectText>MyThing_InspectText</customInspectText>
</li>
```

## 自定义事物默认传递目标速查

自定义事物触发条件或动作时，会自动构造一组目标 key。写 `targetText` / `targetsText` 前，先判断目标是否已经由当前对象默认传入。

| 自定义事物 / 触发点 | 默认传递目标 | 含义 | 常见用途 | 注意 |
|---------------------|--------------|------|----------|------|
| `InteractableThing` 的 `InteractionOperation.conditions` | `Trigger`、`CustomThing` | `Trigger` 是交互 Pawn；`CustomThing` 是当前可交互事物 | 检查技能、背包、状态、站位；记录或操作当前交互物 | 条件和结果动作使用同一类上下文 |
| `InteractableThing` 的 `InteractionResult.conditions/actions` | `Trigger`、`CustomThing` | `Trigger` 是交互 Pawn；`CustomThing` 是当前可交互事物 | 发消息、发信号、消耗物品、生成奖励、记录交互物 | 不要把 `interactionText` 或 `resultName` 当目标 key |
| `LootBox` 的 `Open` 组件动作 | `CustomThing` | 当前打开的战利品箱 | 打开后发信号、销毁、记录箱子 | 开箱生成的 loot 不是自动 `Inner` 目标；`Inner` 主要用于容器 |
| `CustomTrap` 的 `StepOn` | `CustomThing`、`Trigger` | `CustomThing` 是陷阱自身；`Trigger` 是踩中的 Pawn | 爆炸、伤害触发者、记录触发者、陷阱自毁 | 爆炸通常不写 `targetsText`；自毁用 `CustomThing` |
| `CustomTrap` 的 `Signal/Tick/Damaged` | `CustomThing` | 当前陷阱自身 | 定时机关、信号机关、受击触发机关 | 没有 Pawn 触发者时不要引用 `Trigger` |
| `CustomDoor.openingConditions` | `Trigger`、`CustomThing` | `Trigger` 是尝试开门的 Pawn；`CustomThing` 是门 | 门禁判断、钥匙检查、技能检查 | 只有条件阶段有 `Trigger` |
| `CustomDoor.openingActions` | `CustomThing` | 当前门 | 开门后发信号、记录门、触发刷怪 | 开门动作里默认没有 `Trigger`，需要 Pawn 时先在条件或外部逻辑记录 |
| `CustomContainer.openingConditions` | `CustomThing`、`Inner` | `CustomThing` 是容器；`Inner` 是容器内对象 | 检查容器是否有内容、检查被捕获 Pawn | `Inner` 可能为空，条件要考虑空容器 |
| `CustomContainer.openingActions` | `CustomThing`、`Inner` | `CustomThing` 是容器；`Inner` 是打开前取出的内部对象 | 释放对象、记录内部 Pawn、发信号 | `Inner` 是打开前缓存的内容，不是新生成目标 |
| `CompActionWorker` 的 `Spawn/Tick/Signal/Damaged/Open` | `CustomThing` | 组件所在的 parent Thing | 通用触发器、信号联动、定时动作 | 默认没有 `Trigger`；挂在箱子 Open 后也是组件 parent |
| `CompActionWorker` 的 `Destroy` | `CustomThing` | 被销毁对象原位置的 `TargetInfo` | 死亡/摧毁后在原位置生成、发信号 | 此时 `CustomThing` 更像位置目标，不再是可操作 Thing 实体 |
| `GenerationActionWorker` | `Position` | 地图生成时该 worker 的位置 | 地图生成后在指定位置执行动作 | 用于生成阶段；不是普通 `customThings` 交互对象 |
| `FinishRect` 的矩形内动作 | `Position` | 当前遍历到的矩形格子 | 批量地格处理、批量刷雾、批量生成 | `Position` 会随每个格子变化 |
| `DoActionForGroup` 子动作 | `Target` | 当前群组成员 | 批量处理 Pawn 或对象 | 子动作中优先用 `Target`，不要误用 `Trigger` |

默认判断规则：
- 当前对象默认已经传入的 key，不需要再 `RecordToDatabase`
- 跨阶段、延迟、信号后仍要用的对象，才记录到数据库
- 引用 `Trigger` 前先确认触发场景真的有 Pawn 触发者
- 引用 `Inner` 前先确认对象类型会传入内部对象
- 销毁当前自定义事物通常使用 `CustomThing`

## InteractableThing (CustomThingData_InteractableThing)

玩家主动点击交互的对象。多项前置条件可直接并列放在 `conditions`，详见[条件容器](../../cqf-action-condition-dev/references/conditions.md)。交互自动发送的 `SUBJECT` 与结果动作传递的目标不同，见[信号传参](../../cqf-action-condition-dev/references/signals.md)。

```xml
<li Class="QuestEditor_Library.CustomThingData_InteractableThing">
  <def>QE_Flash</def>                  <!-- InteractableThing 或子类 ThingDef -->
  <position>(15,0,8)</position>
  <customName>TerminalNameKey</customName>
  <customDescription>TerminalDescKey</customDescription>
  <operations>
    <li Class="QuestEditor_Library.InteractionOperation">
      <interactionText>InteractKey</interactionText>  <!-- 按钮文本 key -->
      <tickToOperate>200</tickToOperate>               <!-- int 耗时 -->
      <onlyGenerateSingleResult>false</onlyGenerateSingleResult>
      <requiredThings>...</requiredThings>
      <conditions>...</conditions>
      <results>
        <li Class="QuestEditor_Library.InteractionResult">
          <resultName>ResultName</resultName>
          <conditions>...</conditions>
          <actions>
            <li Class="QuestEditor_Library.CQFAction_SentSignal">
              <signal>MySignal</signal>
              <addQuestPrefix>true</addQuestPrefix>
            </li>
          </actions>
        </li>
      </results>
    </li>
  </operations>
  <operationDefs>...</operationDefs>    <!-- 可选：复用 InteractionDataDef -->
</li>
```

默认传递目标：
- `Trigger`：交互者 Pawn
- `CustomThing`：当前可交互事物

使用要点：
- `InteractionOperation.conditions` 和 `InteractionResult.conditions/actions` 都使用这两个默认目标
- 技能、背包、Hediff、Trait 等 Pawn 条件通常检查 `Trigger`
- 记录、销毁或替换当前交互物通常使用 `CustomThing`

## LootBox (CustomThingData_LootBox)

打开时抽奖的奖励箱。

```xml
<li Class="QuestEditor_Library.CustomThingData_LootBox">
  <def>QE_Cabinet</def>                <!-- LootBox 子类 ThingDef -->
  <stuff>Steel</stuff>                 <!-- ⚠️ 必须写 -->
  <position>(23,0,11)</position>
  <lootBoxName>Reward01</lootBoxName>   <!-- 名字，用于自动信号 -->
  <tickToOpen>120</tickToOpen>
  <openReport>Opening</openReport>
  <destroyAfterOpening>true</destroyAfterOpening>
  <openWhenDestroyed>true</openWhenDestroyed>
  <lootDef>LootDataDefName</lootDef>    <!-- 可选：复用模板 -->
  <loots>
    <li Class="QuestEditor_Library.LootData">
      <dataName>Pool1</dataName>
      <chance>0.6</chance>
      <message>LootFoundMessageKey</message>
      <things>
        <li Class="QuestEditor_Library.CQFThingDefCount">
          <thing>Steel</thing>
          <count>40~60</count>
        </li>
      </things>
      <categorys>...</categorys>
      <specialThingDatas>...</specialThingDatas>
      <pawnDatas>...</pawnDatas>
    </li>
  </loots>
</li>
```

自动信号：打开时发出 `Quest{id}.{lootBoxName}`

默认传递目标：
- `CustomThing`：当前打开的战利品箱

使用要点：
- `Open` 类型的 `CompActionWorker` 动作会收到 `CustomThing`
- 开箱生成的战利品不会自动作为 `Inner` 传入
- 需要后续引用箱子时，可记录 `CustomThing`
- 需要引用开箱者 Pawn 时，不要假设默认有 `Trigger`

## CustomTrap (CustomThingData_CustomTrap)

被动触发机关。

```xml
<li Class="QuestEditor_Library.CustomThingData_CustomTrap">
  <def>QE_PressurePlate</def>
  <stuff>Steel</stuff>                 <!-- ⚠️ 有 stuffCategories 时必须写 -->
  <position>(28,0,22)</position>
  <trapName>MyTrap</trapName>
  <trapComps>
    <li>
      <mode>StepOn</mode>              <!-- StepOn/Signal/Tick/Damaged -->
      <inSignal>SomeSignal</inSignal>
      <signalIsOnlyValidInPart>false</signalIsOnlyValidInPart>
      <tick>60000</tick>
      <triggerWhenDamaged>false</triggerWhenDamaged>
      <actions>
        <li Class="QuestEditor_Library.CQFAction_Explosion">
          <radius>2.9</radius>
          <amount>30</amount>
          <damage>Bomb</damage>
        </li>
      </actions>
    </li>
  </trapComps>
</li>
```

默认传递目标：
- `CustomThing`：当前陷阱自身
- `Trigger`：踩中陷阱的 Pawn，仅 `StepOn` 且存在 Pawn 时传入

使用要点：
- `StepOn` 陷阱可用 `Trigger` 伤害、记录或检查触发 Pawn
- `Signal`、`Tick`、`Damaged` 触发通常只有 `CustomThing`，不要直接引用 `Trigger`
- 陷阱自毁使用 `CustomThing`

### 陷阱是否触发后销毁

使用 `CustomTrap` 时必须先判断它是不是一次性机关，不要默认所有陷阱都保留，也不要默认所有陷阱都销毁。

通常规则：
- 压力板、一次性地雷、机关爆点：触发后通常销毁自身，避免重复爆炸或重复刷消息
- 可重复警报、周期性毒气、常驻区域效果：通常不销毁
- 已解除的压力板或机关如果仍会触发提示，可在提示后销毁自身，避免重复提示

动作顺序建议：
- `Message -> Explosion -> Destory`
- 爆炸动作通常不写 `targetsText`，让它使用陷阱触发时的当前上下文
- 销毁自身时，`CQFAction_Destory` 必须明确指向 `CustomThing`

```xml
<li Class="QuestEditor_Library.CQFAction_Message">
  <message>TrapTriggered</message>
  <type>ThreatSmall</type>
</li>
<li Class="QuestEditor_Library.CQFAction_Explosion">
  <radius>2.5</radius>
  <amount>28</amount>
  <damage>Bomb</damage>
</li>
<li Class="QuestEditor_Library.CQFAction_Destory">
  <targetsText>
    <li>CustomThing</li>
  </targetsText>
</li>
```

## Spawner (CustomThingData)

Pawn 生成点。数据存在 `CustomMapDataDef.pawns` 字典中，不在物件 XML 里。
```xml
<li Class="QuestEditor_Library.CustomThingData">
  <def>QE_Spawner_Editor</def>
  <position>(15,0,10)</position>
</li>
```

## CustomMapEntrance (CustomThingData_CustomMapEntrance)

子地图入口。

```xml
<li Class="QuestEditor_Library.CustomThingData_CustomMapEntrance">
  <def>QE_SubMap_Burrow</def>          <!-- CustomMapEntrance 子类 -->
  <position>(23,0,3)</position>
  <exitName>MyExit</exitName>           <!-- 与出口关联 -->
  <opended>true</opended>              <!-- 初始是否开启 -->
  <data>SK_Ruins</data>                <!-- 直接指定地图 -->
  <tagWithChance>                      <!-- 按标签随机选 -->
    <li><tag>Ruins</tag><chance>1</chance></li>
  </tagWithChance>
  <mapDefWithChance>                   <!-- 按定义随机选 -->
    <li><def>SK_Ruins</def><chance>1</chance></li>
  </mapDefWithChance>
  <enterActions>                       <!-- 成功进入子地图后执行 -->
    <li Class="QuestEditor_Library.CQFAction_SentSignal">
      <signal>EnteredRuins</signal>
    </li>
  </enterActions>
</li>
```

- `QE_CustomMapEntrance` 用 `<data>` 直接指定
- `QE_CustomMapEntrance_Chance` 用 `<tagWithChance>`/`<mapDefWithChance>` 随机选

默认传递目标：
- `enterActions` 在进入者成功传送到另一张地图后执行，每次实际进入都会触发一次
- `Trigger`：本次进入者，可以是 Pawn 或其他允许通过入口的 Thing
- `CustomThing`：触发传送的 `CustomMapEntrance`
- 若给入口额外挂 `CompActionWorker`，组件行为仍按组件自己的触发规则执行
- 通过 `CQFAction_ActivateCustomMap`、`CQFAction_SwtichEntranceStatus` 等动作操作入口时，通常需要在动作的 `targetsText` 中指定入口 key

使用要点：
- RimWorld 1.7 的右键进入由原版 `JobDriver_EnterPortal` 完成，成功传送后调用入口的 `OnEntered(Pawn)`；入口运行时行为必须挂在 `OnEntered`，不能只挂在旧的 `TryEnter` / 自定义 JobDriver 路径
- 入口要跨对象联动时，先把入口记录到数据库，再由信号或动作引用
- `LinkEntranceAndExit` 使用 `entranceText` / `exitText` 指向已记录的入口与出口

## CustomMapExit (CustomThingData_CustomMapExit)

子地图出口。

```xml
<li Class="QuestEditor_Library.CustomThingData_CustomMapExit">
  <def>QE_Exit</def>
  <position>(23,0,42)</position>
  <exitName>MyExit</exitName>           <!-- 与入口关联 -->
  <enterActions>                       <!-- 成功离开子地图后执行 -->
    <li Class="QuestEditor_Library.CQFAction_SentSignal">
      <signal>ExitedRuins</signal>
    </li>
  </enterActions>
  <comps>
    <li Class="QuestEditor_Library.ActionComp">
      <compName>EnableOnSignal</compName>
      <mode>Signal</mode>
      <signal>CompleteSignal</signal>
    </li>
  </comps>
</li>
```

出口默认开放，挂 `<comps>+Signal` 可让出口初始关闭、信号激活。

默认传递目标：
- `enterActions` 在进入者成功传送到另一张地图后执行，每次实际进入都会触发一次
- `Trigger`：本次进入者，可以是 Pawn 或其他允许通过出口的 Thing
- `CustomThing`：触发传送的 `CustomMapExit`
- 若给出口额外挂 `CompActionWorker`，组件行为仍按组件自己的触发规则执行
- 被其他动作操作时，通常需要先记录出口 key，再通过 `targetsText` 或专用字段引用

使用要点：
- RimWorld 1.7 的右键离开同样经过原版 `JobDriver_EnterPortal`，成功传送后调用出口的 `OnEntered(Pawn)`；出口运行时行为必须挂在 `OnEntered`，不能只挂在旧的 `Exit(Thing)` 路径
- 出口和入口联动时优先记录 `Entrance` / `Exit` 两个稳定 key
- 需要对进入者执行行为时，直接在 `enterActions` 中使用 `Trigger` 密匙

## CustomDoor (CustomThingData_CustomDoor)

可设开门条件和动作的门。

```xml
<li Class="QuestEditor_Library.CustomThingData_CustomDoor">
  <def>CQF_CustomDoor</def>
  <stuff>Steel</stuff>
  <position>(23,0,17)</position>
  <openingConditions>...</openingConditions>
  <openingActions>...</openingActions>
</li>
```

默认传递目标：
- `openingConditions`：`Trigger`、`CustomThing`
- `openingActions`：`CustomThing`

使用要点：
- 开门条件里 `Trigger` 是尝试开门的 Pawn，可用于钥匙、技能、身份检查
- 开门动作里默认只有 `CustomThing`，也就是门自身
- 如果开门后动作需要知道是谁开的门，需要提前用其他流程记录 Pawn，不能在 `openingActions` 里直接假设有 `Trigger`

## CustomContainer (CustomThingData_CustomContainer)

容纳 Pawn 或物品的容器。

```xml
<li Class="QuestEditor_Library.CustomThingData_CustomContainer">
  <def>QE_Cage</def>
  <stuff>Steel</stuff>
  <position>(23,0,17)</position>
  <tickToOpen>150</tickToOpen>
  <openingConditions>...</openingConditions>
  <openingActions>...</openingActions>
  <innerThings>                        <!-- 内部物品 LootData -->
    <li Class="QuestEditor_Library.LootData">
      <dataName>Inside</dataName>
      <chance>1</chance>
      <things>...</things>
    </li>
  </innerThings>
</li>
```

默认传递目标：
- `CustomThing`：当前容器
- `Inner`：容器内对象，打开时会先缓存打开前的 `ContainedThing`

使用要点：
- `openingConditions` 和 `openingActions` 都可使用 `CustomThing`、`Inner`
- `Inner` 适合用于检查、释放、记录被关押 Pawn 或内部物品
- `Inner` 可能为空，空容器逻辑要用条件保护
- `openingActions` 里的 `Inner` 是打开前缓存的内部对象，不是打开后新生成的对象

## ZoneCore (CustomThingData_ZoneCore)

区域拼装核心。数据在 `CustomMapDataDef.zoneCores` 中。
```xml
<li Class="QuestEditor_Library.CustomThingData">
  <def>QE_ZoneCore</def>
  <position>(23,0,23)</position>
</li>
```

默认传递目标：
- `ZoneCore` 本身主要服务于地图拼装筛选，不是常规交互动作执行器
- 若在区域生成、生成后执行或组件动作里需要引用某个核心，通常应显式记录数据库 key

使用要点：
- 不要假设 `ZoneCore` 会像交互物一样提供 `Trigger`
- 需要跨区域联动时，优先用 `generationKey`、信号和数据库记录管理

## CompActionWorker — 通用事件组件

挂在物件 `<comps>` 下，不是独立条目。

```xml
<li Class="QuestEditor_Library.ActionComp">
  <compName>MyComp</compName>
  <mode>Signal</mode>                  <!-- Signal/Tick/Damaged/Destroy/Spawn/MapGeneration/Open -->
  <signal>SomeSignal</signal>
  <signalIsOnlyValidInPart>false</signalIsOnlyValidInPart>
  <tick>2500</tick>
  <actions>
    <li Class="QuestEditor_Library.CQFAction_Message">
      <message>ActionTriggeredMessageKey</message>
    </li>
  </actions>
</li>
```

默认传递目标：
- `Spawn`、`Tick`、`Signal`、`Damaged`、`Open`：`CustomThing` 是组件所在的 parent Thing
- `Destroy`：`CustomThing` 是被销毁对象原位置的 `TargetInfo`

使用要点：
- 组件动作默认没有 `Trigger`
- `Destroy` 触发时对象可能已经不可作为实体操作，应把 `CustomThing` 当原位置使用
- 想在组件动作中操作其他对象，应先用数据库记录目标 key
- `Open` 触发常见于战利品箱打开后，默认目标仍是箱子本体

## ThingData — 普通物品的批量存储

普通物品（不是 CQF 自定义物件）存放在 `CustomMapDataDef.thingDatas` 中。

ThingData 有三种位置字段，分别对应不同场景：

| 字段 | 用途 | 手动编写 |
|------|------|----------|
| `position` | 单物品坐标。编辑器保存时，如果只有一个物品则用此字段 | ✅ 默认用这个 |
| `allRect` | 批量合并坐标（CellRect 列表）。编辑器保存时，如果发现多个完全相同的物品（def/stuff/颜色/品质等一致），会合并成一个 ThingData + allRect | ⚠️ 非必要不使用，优先用 position 逐个写 |
| `allPositions` | **内部临时缓存**。在编辑器收集过程中暂存重复物品的位置，保存前转成 allRect 后清空。**不进 XML** | ❌ 永远不要手动写 |

```xml
<li Class="QuestEditor_Library.ThingData">
  <def>Steel</def>                      <!-- ThingDef.defName -->
  <stuff>Steel</stuff>                 <!-- 有 stuff 时可选 -->
  <position>(0,0,0)</position>         <!-- 单物品时使用 -->
  <count>50</count>                    <!-- 堆叠数 -->
  <hitPoint>100</hitPoint>
  <quality>Normal</quality>
  <color>(1,1,1,1)</color>
</li>
```

**保存时的合并流程**：
1. 编辑器从地图收集物品时，同类物品（`Equals_Def` 完全匹配）的第一个创建 ThingData 并设置 `position`，后续相同物品的坐标追加到 `allPositions`
2. 收集完毕后，如果有 `allPositions`（即有重复物品），则将 `position` 也并入 `allPositions`，然后整体转为 `allRect`，再将 `allPositions` 清空，`position` 置零
3. 最终写入 XML 时：有 `allRect` 则写 `allRect`，没有则写 `position`

**生成时的读取顺序**（`GenStep_CustomMap.SpawnThings`）：
1. 有 `allPositions` → 使用显式位置列表；此字段仍参与地图复制、旋转和压缩，不是仅为旧存档保留的迁移字段
2. 没有 `allPositions`，有 `allRect` → 展开所有格子
3. 两者都没有 → 用 `position`（单物品回退）

---
