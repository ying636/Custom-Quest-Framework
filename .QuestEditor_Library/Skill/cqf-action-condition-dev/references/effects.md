# 地图、实体、物件与其他动作

生成、传送、事件、子地图、实体状态、物件、容器、视觉和 Lord。按 `CQFAction_` 全名检索。

示例只演示字段结构。省略号和占位值须按上下文替换。类名、字段和序列化方式以目标版本的 `ActionAndCondition` 与对应 `SaveToXElement` 为准。

## 生成 / 刷出类

### CQFAction_Spawn

作用：
- 用 `LootData` 在目标位置生成内容

输入目标：
- 从 `targetsText` 取位置 / 地图上下文

关键参数：
- `targetsText`（`List<string>`）：生成位置来源 key
- `datas`（`List<LootData>`）：生成模板列表，每项可继续定义物品、Pawn、类别、specialThing

适合：
- 掉落
- 奖励
- 场景物生成

常见坑：
- 这不是生成 CQF 特殊对象的首选；特殊对象优先用 `SpawnCustomThing`

```xml
<li Class="QuestEditor_Library.CQFAction_Spawn">
  <datas>
    <li Class="QuestEditor_Library.LootData">
      <dataName>Reward</dataName>
      <chance>1</chance>
      <things>
        <li Class="QuestEditor_Library.CQFThingDefCount">
          <thing>Steel</thing>
          <count>50</count>
        </li>
      </things>
    </li>
  </datas>
</li>
```

### CQFAction_SpawnCustomThing

作用：
- 在目标位置生成 CQF 自定义物件

输入目标：
- 从 `targetsText` 取位置

关键参数：
- `data`（`CustomThingData`）：一整段自定义物件定义
- `key`（`string`）：可选，生成后记录到数据库的 key

适合：
- 刷门
- 刷箱子
- 刷陷阱
- 刷入口出口

常见坑：
- 普通物品掉落不要滥用它
- `data` 本身内部字段也必须完整，尤其 `def / position / stuff`

```xml
<li Class="QuestEditor_Library.CQFAction_SpawnCustomThing">
  <data>...</data>                     <!-- CustomThingData 完整定义 -->
  <key>RecordKey</key>                 <!-- [NoTranslate] 可选：记录 key -->
</li>
```

### CQFAction_SpawnAndAddToInventory — 生成并加入目标背包

```xml
<li Class="QuestEditor_Library.CQFAction_SpawnAndAddToInventory">
  <datas>...</datas>
</li>
```

### CQFAction_SpawnAndAddToContainer — 生成并加入容器

```xml
<li Class="QuestEditor_Library.CQFAction_SpawnAndAddToContainer">
  <datas>...</datas>
</li>
```

### CQFAction_ReleaseFromContainer — 从容器释放 Pawn

```xml
<li Class="QuestEditor_Library.CQFAction_ReleaseFromContainer">
  <!-- 无额外参数，基于 targetsText 获取目标容器 -->
</li>
```

## 地图 / 子地图类

### CQFAction_GenerateSubMap

作用：
- 生成子地图

输入目标：
- 从 `targetsText` 取地图上下文

关键参数：
- `targetsText`（`List<string>`）：地图上下文来源 key
- `pos`（`IntVec3`）：子地图生成锚点
- `set`（`CustomMapGenerationSet`）：子地图候选集合

适合：
- 地下室
- 内部设施
- 隐藏房间

典型组合：
- `InteractableThing -> GenerateSubMap`
- `GenerateSubMap -> LinkEntranceAndExit`

常见坑：
- 只生成地图，不补入口出口和后续流程

```xml
<li Class="QuestEditor_Library.CQFAction_GenerateSubMap">
  <set>...</set>                       <!-- CustomMapGenerationSet -->
  <pos>(10,0,10)</pos>                 <!-- IntVec3 子地图起始位置 -->
</li>
```

### CQFAction_LinkEntranceAndExit

作用：
- 把入口和出口绑定到一起

输入目标：
- 从当前 targets 或数据库取入口 / 出口

关键参数：
- `entranceText`（`string`）：指向入口对象的 key
- `exitText`（`string`）：指向出口对象的 key

适合：
- 子地图入口出口配对

常见坑：
- 两边 key 记录不一致

```xml
<li Class="QuestEditor_Library.CQFAction_LinkEntranceAndExit">
  <entranceText>Entrance</entranceText>
  <exitText>Exit</exitText>
</li>
```

### CQFAction_ActivateCustomMap — 激活一个 CustomMapEntrance

```xml
<li Class="QuestEditor_Library.CQFAction_ActivateCustomMap">
  <!-- 基于 targetsText 获取入口对象 -->
</li>
```

### CQFAction_SwtichEntranceStatus — 开关入口状态

```xml
<li Class="QuestEditor_Library.CQFAction_SwtichEntranceStatus">
  <!-- 基于 targetsText 获取入口对象，切换开启/关闭 -->
</li>
```

## Pawn 状态操作类

### CQFAction_Hediff

作用：
- 给目标 Pawn 添加或设置 Hediff

输入目标：
- 从 `targetsText` 取 Pawn

关键参数：
- `targetsText`（`List<string>`）：目标 Pawn key 列表
- `hediff`（`HediffDef` / `Def`）：Hediff 定义
- `severity`（`float`）：严重度
- `bodyPart`（`BodyPartDef` / `Def`）：指定身体部位，可选
- `customLabel`（`string`）：自定义显示名，可选

适合：
- 中毒
- 感染
- 剧情状态

```xml
<li Class="QuestEditor_Library.CQFAction_Hediff">
  <hediff>CQF_CustomHediff</hediff>    <!-- HediffDef.defName -->
  <severity>1.0</severity>             <!-- float 严重度 -->
  <bodyPart>Head</bodyPart>            <!-- BodyPartDef.defName，可选 -->
  <customLabel>Custom label</customLabel>  <!-- 可选 -->
</li>
```

### CQFAction_SetCustomHediff — 设置自定义 Hediff（含组件和颜色）

```xml
<li Class="QuestEditor_Library.CQFAction_SetCustomHediff">
  <hediff>CQF_CustomHediff</hediff>
  <label>Custom Label</label>
  <desc>Custom description</desc>
  <color>(1,0,0,1)</color>
  <comps>...</comps>
</li>
```

### CQFAction_Trait — 给目标添加特性

```xml
<li Class="QuestEditor_Library.CQFAction_Trait">
  <trait>Kind</trait>                  <!-- TraitDef.defName -->
  <degree>0</degree>                   <!-- int 程度 -->
</li>
```

### CQFAction_RemoveTrait — 移除特性

```xml
<li Class="QuestEditor_Library.CQFAction_RemoveTrait">
  <trait>Kind</trait>
  <degree>0</degree>
</li>
```

### CQFAction_UpgradeTrait — 升级特性

```xml
<li Class="QuestEditor_Library.CQFAction_UpgradeTrait">
  <trait>Kind</trait>
  <initDegree>0</initDegree>
  <message>Upgrade message</message>
  <initMessage>Init message</initMessage>
</li>
```

### CQFAction_Ability — 给目标添加能力

```xml
<li Class="QuestEditor_Library.CQFAction_Ability">
  <ability>AbilityDefName</ability>
</li>
```

### CQFAction_SetDuty

作用：
- 设置目标 Pawn 的 Duty

输入目标：
- 从 `targetsText` 取 Pawn

关键参数：
- `targetsText`（`List<string>`）：目标 Pawn key 列表
- `duty`（`DutyDef` / `Def`）：要设置的 Duty

适合：
- 驻守
- 巡逻
- 切换行为模式

```xml
<li Class="QuestEditor_Library.CQFAction_SetDuty">
  <duty>QE_Duty_Guard</duty>           <!-- DutyDef.defName -->
</li>
```

### CQFAction_SetXenotype — 设置异种基因

```xml
<li Class="QuestEditor_Library.CQFAction_SetXenotype">
  <xenotype>XenotypeDefName</xenotype>
</li>
```

### CQFAction_StartMentalState — 让目标进入精神状态

```xml
<li Class="QuestEditor_Library.CQFAction_StartMentalState">
  <state>MentalStateDefName</state>
  <stateTargetText>Trigger</stateTargetText>  <!-- 可选，社交战斗时目标 -->
</li>
```

### CQFAction_Faction — 设置目标派系

```xml
<li Class="QuestEditor_Library.CQFAction_Faction">
  <faction>FactionDefName</faction>
</li>
```

## 传送 / 移动类

### CQFAction_Skip

作用：
- 把目标 Thing 传送到另一个目标位置

输入目标：
- `skipedTargetText`
- 被传送对象
- `targetLocationText`
- 目标位置

关键参数：
- `skipedTargetText`（`string`）：被传送对象 key
- `targetLocationText`（`string`）：目标位置 key

适合：
- 传送机关
- 拉人进房间

```xml
<li Class="QuestEditor_Library.CQFAction_Skip">
  <skipedTargetText>Trigger</skipedTargetText>
  <targetLocationText>CustomThing</targetLocationText>
</li>
```

### CQFAction_SkipToPlayerMap

作用：
- 把目标传回玩家地图

输入目标：
- `skipedTargetText`

关键参数：
- `skipedTargetText`（`string`）：被传送对象 key

适合：
- 副本结算回传
- 从子地图送回主基地

```xml
<li Class="QuestEditor_Library.CQFAction_SkipToPlayerMap">
  <skipedTargetText>Trigger</skipedTargetText>
</li>
```

## 伤害 / 环境类

### CQFAction_Explosion

作用：
- 在目标位置产生爆炸

输入目标：
- 优先使用当前动作链上下文
- 在 `CustomTrap.trapComps.actions` 中通常不要显式写 `targetsText`
- 陷阱触发时，上下文已经提供陷阱对象、触发者或触发位置相关目标

关键参数：
- `radius`（`float`）：爆炸半径
- `amount`（`int`）：伤害值
- `damage`（`DamageDef` / `Def`）：伤害类型

推荐写法：
```xml
<li Class="QuestEditor_Library.CQFAction_Explosion">
  <radius>2.5</radius>
  <amount>28</amount>
  <damage>Bomb</damage>
</li>
```

常见坑：
- 在陷阱里额外写不存在的 `targetsText` key，导致爆炸位置取错
- 把字段写成 `damageDef`；正确字段是 `damage`
- 把爆炸放在销毁自身之后，导致后续目标上下文不稳定

```xml
<li Class="QuestEditor_Library.CQFAction_Explosion">
  <radius>2.9</radius>                 <!-- float 爆炸半径 -->
  <amount>30</amount>                  <!-- int 伤害值 -->
  <damage>Bomb</damage>                <!-- DamageDef.defName -->
</li>
```

### CQFAction_Lightning — 在目标位置召唤闪电

```xml
<li Class="QuestEditor_Library.CQFAction_Lightning">
  <!-- 无额外参数 -->
</li>
```

### CQFAction_TakeDamage — 直接对目标造成伤害

```xml
<li Class="QuestEditor_Library.CQFAction_TakeDamage">
  <damage>Bullet</damage>              <!-- DamageDef.defName -->
  <amount>15</amount>                  <!-- float 伤害值 -->
</li>
```

### CQFAction_Destory

作用：
- 销毁目标对象

输入目标：
- 从 `targetsText` 取要销毁的目标
- 陷阱、交互物、门、箱子等对象自己的动作链中，销毁自身通常使用 `CustomThing`

关键参数：
- `targetsText`（`List<string>`）：要销毁的目标 key

推荐写法：
```xml
<li Class="QuestEditor_Library.CQFAction_Destory">
  <targetsText>
    <li>CustomThing</li>
  </targetsText>
</li>
```

适合：
- 一次性陷阱触发后销毁自身
- 交互物完成使命后移除
- 已解除机关提示后移除，避免重复触发

常见坑：
- 类名拼写是 `Destory`，不是 `Destroy`
- 销毁陷阱自身时写成 `Trigger`，结果销毁触发 Pawn
- 不写 `targetsText`，导致目标不明确
- 把销毁动作放在爆炸、消息、信号等依赖上下文的动作前面

```xml
<li Class="QuestEditor_Library.CQFAction_Destory">
  <targetsText>
    <li>CustomThing</li>              <!-- 销毁当前陷阱 / 交互物自身 -->
  </targetsText>
</li>
```
陷阱自销毁时使用 `CustomThing`，不要写 `Trigger`。

### CQFAction_Fog — 给目标位置添加迷雾

```xml
<li Class="QuestEditor_Library.CQFAction_Fog">
</li>
```

### CQFAction_FloodUnfog — 清除迷雾

```xml
<li Class="QuestEditor_Library.CQFAction_FloodUnfog">
</li>
```

### CQFAction_Pollute — 污染目标区域

```xml
<li Class="QuestEditor_Library.CQFAction_Pollute">
</li>
```

## 事件 / 任务类

### CQFAction_Incident — 触发一个事件

```xml
<li Class="QuestEditor_Library.CQFAction_Incident">
  <incident>IncidentDefName</incident>
</li>
```

### CQFAction_Quest — 发放一个任务

```xml
<li Class="QuestEditor_Library.CQFAction_Quest">
  <quest>QuestScriptDefName</quest>
</li>
```

### CQFAction_SetGameCondition — 添加地图环境状态

```xml
<li Class="QuestEditor_Library.CQFAction_SetGameCondition">
  <condition>GameConditionDefName</condition>
  <duration>60000</duration>           <!-- IntRange tick -->
  <permanent>false</permanent>         <!-- bool 是否永久 -->
</li>
```

### CQFAction_SetGameConditionWithActions — 添加地图环境状态（带动作触发）

```xml
<li Class="QuestEditor_Library.CQFAction_SetGameConditionWithActions">
  <condition>GameConditionDefName</condition>
  <duration>60000</duration>
  <actions>...</actions>
  <useTick>true</useTick>
  <tick>2500</tick>
</li>
```

### CQFAction_ChangeGoodwillOfFaction — 改变派系好感

```xml
<li Class="QuestEditor_Library.CQFAction_ChangeGoodwillOfFaction">
  <fixedFaction>FactionDefName</fixedFaction>  <!-- 可选，指定派系 -->
  <isIncrease>true</isIncrease>                 <!-- bool 增加/减少 -->
  <value>30</value>                              <!-- int 数值 -->
  <sendLetter>true</sendLetter>                  <!-- bool 发信件 -->
</li>
```

## 容器 / 物品操作类

### CQFAction_OpenLootBox

作用：
- 强制打开战利品箱

输入目标：
- 从 `targetsText` 取目标箱子

关键参数：
- `targetsText`（`List<string>`）：目标箱子 key 列表

适合：
- 连锁开箱
- 信号触发奖励

```xml
<li Class="QuestEditor_Library.CQFAction_OpenLootBox">
  <!-- 基于 targetsText 获取目标箱子 -->
</li>
```

### CQFAction_ConsumeInInventory — 消耗目标背包中的物品

```xml
<li Class="QuestEditor_Library.CQFAction_ConsumeInInventory">
  <targetsText>
    <li>Trigger</li>
  </targetsText>
  <requirations>
    <li Class="QuestEditor_Library.CQFThingDefCount">
      <thing>Steel</thing>
      <count>5</count>
    </li>
  </requirations>
</li>
```

### CQFAction_Replace — 替换目标物件

```xml
<li Class="QuestEditor_Library.CQFAction_Replace">
  <!-- 自定义替换逻辑 -->
</li>
```

### CQFAction_SetCustomName — 修改目标的自定义名称

```xml
<li Class="QuestEditor_Library.CQFAction_SetCustomName">
  <targetsText>
    <li>CustomThing</li>
  </targetsText>
  <text>MyThing_NewName</text>         <!-- 翻译 Key 或英文原文 -->
</li>
```

### CQFAction_SetCustomDescription — 修改目标的自定义描述

```xml
<li Class="QuestEditor_Library.CQFAction_SetCustomDescription">
  <targetsText>
    <li>CustomThing</li>
  </targetsText>
  <text>MyThing_NewDescription</text>  <!-- 翻译 Key 或英文原文 -->
</li>
```

### CQFAction_SetCustomInspectText — 修改目标的 Inspect 文本

```xml
<li Class="QuestEditor_Library.CQFAction_SetCustomInspectText">
  <targetsText>
    <li>CustomThing</li>
  </targetsText>
  <text>MyThing_NewInspectText</text>  <!-- 翻译 Key 或英文原文，可包含多行 -->
</li>
```

三个行为的共同规则：
- `ActionCategory` 均为 `ThingChange`。
- 只对 `targetsText` 找到且带有 `CompCustomText` 的 Thing 生效，并自动启用对应的 `useCustom...` 开关。
- `text` 在执行时调用 `Translate()`；需要双语时提供 Keyed 翻译。
- `text` 为空、目标不是 Thing 或目标缺少 `CompCustomText` 时会记录错误，不会静默跳过。
- 行为适合在交互结果、信号动作、组件触发动作或任务节点中动态更新物体提示。

### CQFAction_AddThingActionTrigger — 给目标附加被动触发动作

```xml
<li Class="QuestEditor_Library.CQFAction_AddThingActionTrigger">
  <key>TriggerKey</key>
  <mode>Damaged</mode>                 <!-- ActionTriggerMode -->
  <actions>...</actions>
</li>
```

### CQFAction_PostGenerationExecute — 地图生成后执行动作

```xml
<li Class="QuestEditor_Library.CQFAction_PostGenerationExecute">
  <actions>...</actions>
</li>
```

## 视觉特效类

### CQFAction_DoEffect — 执行特效

```xml
<li Class="QuestEditor_Library.CQFAction_DoEffect">
</li>
```

### CQFAction_MakeMoteStatic — 创建静态粒子

```xml
<li Class="QuestEditor_Library.CQFAction_MakeMoteStatic">
</li>
```

### CQFAction_ThrowMote — 抛射粒子效果

```xml
<li Class="QuestEditor_Library.CQFAction_ThrowMote">
</li>
```

## Lord / 集群类

### CQFAction_Lord_Visit — 让 Lord 执行访问殖民地行为

```xml
<li Class="QuestEditor_Library.CQFAction_Lord_Visit">
  <lordName>MyLord</lordName>
  <faction>FactionDefName</faction>
  <durationTicks>50000</durationTicks>
</li>
```
