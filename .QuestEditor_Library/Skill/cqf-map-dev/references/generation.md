# 地图生成与站点生命周期

1.7 的人物进出通知使用 `Map.events.ThingSpawned/ThingDespawned`，由 `MapComponent_CustomMapData` 管理订阅和清理；1.6 保留版本专用补丁。新增地图行为先查原版事件、组件回调和 CQF 调用入口，确认没有等价接口再加 Harmony 补丁。

## 主要地图 / MainSite 生命周期

CQF 1.7 的主要地图由 `MainSite` 世界对象承载，长期状态应保存在 `MainSite` 或 `MainMapWorldComponent`，不要只依赖运行中的 `Map`。

核心约定：
- `MainSite.killed` 默认 `false`。如果设为 `true`，`MainSite.Notify_MyMapRemoved` 会在主要站点地图离开/移除后销毁对应世界站点。
- 主要站点销毁统一走 `MainMapWorldComponent.DestroyMainSite(MainSite site, bool destroyMap = true, bool notifyPlayer = true)`，这样会同步移除地图、销毁世界对象并清理索引。
- 需要通过脚本 Key 销毁主要站点时使用 `CQFAction_DestroyMainSite`。Key 可以指向数据库中记录的主要站点地图目标，也可以直接填写站点的 `MainMapKey`（格式如 `MainMap:ID`）或 ID。
- 需要读取主要站点访问次数时使用 `CQFAction_RecordMainSiteVisitCount`，它会把 `MainSite.visitCount` 写入指定数据库。

## 自定义地图生成时的临时数据库

`GameComponent_Editor.TemporaryDatabase` 是自定义地图生成、战利品箱、交互物等短生命周期脚本共享的临时 `QuestData`。

生成规则：
- 普通自定义地图生成开始时调用 `GameTools.ResetTemporaryTargets()`，赋予一个新的临时数据库。
- 普通自定义地图生成结束并清理生成状态时调用 `GameTools.ClearTemporaryTargets()`。
- 区域核心（`isGenerateByCore`）生成不 reset/clear 临时数据库，避免打断外层地图生成过程中的临时数据。
- 战利品箱打开、可交互物执行后，如果不处于地图生成中，清理临时数据库。

## 什么时候用哪种地图生成方式

### 用 QuestNode 生成地图

适合：
- 任务触发一张独立地图
- 世界地图地点生成
- 任务站点 / 副本 / 目标区域

优先入口：
- `QuestNode_Root_CustomMap`
- `QuestNode_RandomCustomMap`

### 用 CQFAction 生成子地图

适合：
- 玩家在已有地图中进入地下室、密室、设施内部
- 某个机关激活后生成新区域
- 通过入口对象打开新地图层

优先入口：
- `CQFAction_GenerateSubMap`
- `CustomMapEntrance`
- `CustomMapExit`

### 用 ZoneCore 做区域拼装

适合：
- 模块化房间
- 随机走廊
- 部件式设施
- 依赖连接规则的地图

优先入口：
- `ZoneCore`
- `ZoneCondition`
- `generationKey`
- `coreTags`

## 地图结构层

### CustomMapDataDef

本质：
- 一张 CQF 地图的定义对象

负责：
- 地图生成内容
- 地图尺寸或生成配置
- 区域与对象布置
- 与入口出口、地图部件的关系

适合：
- 整张独立地图
- 子地图模板
- 特殊剧情地图
- Boss 房模板
- 地下设施模板

AI 设计地图时，先明确：
- 这张图是固定模板还是候选模板之一
- 这张图是否要支持随机拼装
- 这张图是否有专属入口出口
- 这张图是否需要多阶段事件

### 生成前步骤与任务绑定

`CustomMapDataDef` 同时提供两个 `CustomMapStep` 列表：

- `preCustomSteps`：在结构内容生成前运行。
- `customSteps`：在结构内容生成后运行。

两者都直接使用 `CustomMapStep`，不要为生成前步骤建立独立基类。编辑器通过列表字段的泛型类型枚举所有 `CustomMapStep` 子类，因此现有步骤可以按需要配置在任一时机。

`GenStep_CustomMap.SpawnCustomMap` 的关键顺序：

1. 创建临时 `CustomMapGenerationContext`，将调用方的任务写入 `Quest`。地图定义直接来自 `CustomSite.mapDef`、`MapParent_Custom.mapDataDef` 或 `EditorMapObject.mapDef`，不再通过站点参数传递。
2. 依次执行 `preCustomSteps`。
3. 从共享上下文重新读取 `Quest`，再计算 `questId`。
4. 使用更新后的任务生成建筑、CustomThing、Pawn、Lord、区域、GenerationAction 和任务标签。
5. 生成主体结束后执行 `customSteps`。

需要让地图或结构在生成时创建新任务，并让本次生成内容绑定该任务时，使用：

```xml
<preCustomSteps>
  <li Class="QuestEditor_Library.CustomMapStep_StartQuest">
    <quest>MyMod_QuestScriptDef</quest>
    <sendAvailableLetter>true</sendAvailableLetter>
  </li>
</preCustomSteps>
```

`CustomMapStep_StartQuest` 使用当前地图的任务事件点数生成任务，并将结果写入共享的 `CustomMapGenerationContext.Quest`。后续内容由现有生成流程统一获得 `Quest{id}` 标签和任务引用，不要在步骤中逐个补标签。

注意：

- `CustomMapStep_StartQuest` 必须放在 `preCustomSteps` 中才能绑定随后生成的内容。
- 如果放在 `customSteps`，任务仍会创建，但已经生成的内容不会反向绑定。
- 这种“结构生成主动创建任务”的需求应配置在 `CustomMapDataDef`，不要把具体任务硬编码进开局剧本项。
- 新增生成步骤时优先继续继承 `CustomMapStep`，通过放入不同列表选择运行时机。

### CustomMapGenerationSet

本质：
- 地图选择器

负责：
- 选择具体要生成哪张 `CustomMapDataDef`

适合：
- 有多个候选地图时
- 同类地点存在多个变体时
- 同一个入口可能连向多个房间时

使用原则：
- 只有一张图时，也可以用它做统一入口
- 多变体地图优先用它管理，而不是把逻辑散落在对象上

### MainMap / MainSite

本质：
- 主要地图是可重复进入的长期世界站点系统。
- 它不再保存完整运行时 `Map`，也不再提供休眠地图或超时重生成机制。
- 地图本体遵循 RimWorld 原版生命周期：进入时生成，离开并满足原版移除条件后销毁。

核心职责：
- `MainMapDef`：只保存候选地图生成配置。
- `MainMapAndCondition`：保存候选项名称、`CustomMapGenerationSet set` 和选择条件。
- `MainSite`：长期世界对象，保存 `mainMapDef`、重要 Pawn 缓存、离开/生成 tick、进入次数等长期状态。
- `MainMapWorldComponent`：索引当前世界中的 `MainSite`，按 `MainMapDef` 查询主要地图站点。
- `MainPawnSpawnData`：生成或复用重要 Pawn，保证重要角色身份可跨地图重新生成。
- `GenStep_MainMap`：主要地图专用 GenStep，负责按 `MainMapDef.maps` 选择候选地图并调用 CQF 地图生成。
- `QuestNode_Root_MainMap`：任务侧创建 `MainSite`，主要地图必定可重复进入。

候选地图规则：
- `MainMapDef.maps` 从上到下依次检查。
- 第一个条件通过的候选项会被选中。
- 不使用 priority、weight、fallback 字段。
- 最后一项应当不设条件，作为兜底候选。
- `MainMapAndCondition` 不直接保存 `CustomMapDataDef map`，只通过 `CustomMapGenerationSet set` 选择地图。

持久化原则：
- 不要尝试保存完整 `Map` 到 `WorldComponent`。
- MainMap 的离开流程继续销毁地图，不自动启用独立地图休眠。
- 不要维护 dormant map、dormant pawn、`regenerateAfterTicks`、`keepMapDormant` 或 `maxDormantTicks`。
- 需要长期保留的内容应保存为 `MainSite` 状态、任务数据库状态、全局数据库状态或重要 Pawn 缓存。
- 重要 NPC 使用 `MainPawnSpawnData.dataName` 作为缓存 key，并优先从 `MainSite.mainPawns` 复用。
- 普通地图内容不保证运行时持久化；重新进入时按地图生成流程重新生成，再由长期状态决定哪些内容应出现或跳过。

编辑器与文本规则：
- Tip 应说明主要地图保存的是长期状态，不保存运行时地图对象。
- MainMap 候选项名字仅用于编辑器可读性，不应当作运行时状态。
- 文本必须走 Key + 双语翻译，不要硬编码中文显示文本。

使用建议：
- 适合长期剧情地点、可重复进入站点、重要 NPC 驻留点。
- 如果要保存“门已打开、奖励已领取、Boss 已死亡”等状态，应设计稳定 key 写入 `MainSite` 或数据库，而不是依赖旧地图仍存在。
- 如果需要短期完全保留玩家改造过的地图，不应使用当前 MainMap 机制；RimWorld 原版没有可靠的轻量 Map 休眠 API。

### ZoneCore

本质：
- 地图区域拼装节点

负责：
- 控制地图部件之间的拼装
- 控制连接方向
- 控制生成条件
- 控制生成 key 和限制
- 控制保留生成物

适合：
- 随机房间系统
- 走廊拼接
- 特定功能房间插入
- 区域限制生成
- 多模块地图

AI 使用时要重点考虑：
- 这个 `ZoneCore` 是入口核心、连接核心，还是终点核心
- 是否需要 `generationKey`
- 是否需要 `coreTags`
- 是否需要 `reserveThing`
- 是否要限制旋转、翻转或重复生成
- 是否存在 `disgenerate / disdestroy` 之类的生成控制位

## 出入口层

### CustomMapEntrance

本质：
- 地图进入点

负责：
- 把玩家从当前地图引向 CQF 地图或子地图
- 与出口建立关联
- 有时也承担激活地图的功能

适合：
- 入口门
- 地洞
- 电梯
- 传送门
- 设施入口

AI 使用时要明确：
- 入口是预先存在，还是交互后才激活
- 入口是否生成时就绑定子地图
- 是否需要 `CQFAction_LinkEntranceAndExit`
- 是否需要写入数据库以供后续使用

### CustomMapExit

本质：
- 地图离开点

负责：
- 把玩家送回父地图或离开当前区域
- 作为流程完成后的返回点

适合：
- 离开门
- 撤离点
- 电梯返回口
- 地图终点出口

设计原则：
- 入口出口成对设计更稳
- 若地图是多阶段结构，出口通常不一开始开放
- 出口激活往往由交互、清场、信号或任务阶段决定

## 源码第一跳索引

以后遇到地图问题，优先先查这些稳定入口：
- `QuestEditor_Library/Def/CustomMapDataDef.cs`
- `QuestEditor_Library/CustomMapGenerationSet.cs`
- `QuestEditor_Library/CustomThing/SpecialThing/ZoneCore.cs`
- `QuestEditor_Library/CustomThing/SpecialThing/InteractableThing.cs`
- `QuestEditor_Library/CustomThing/SpecialThing/LootBox.cs`
- `QuestEditor_Library/CustomThing/SpecialThing/CustomTrap.cs`
- `QuestEditor_Library/CustomThing/SpecialThing/CompActionWorker.cs`
- `QuestEditor_Library/QuestNode/QuestNode_Root_CustomMap.cs`
- `QuestEditor_Library/QuestNode/QuestNode_RandomCustomMap.cs`
- `QuestEditor_Library/QuestNode/QuestNode_DoCQFActions.cs`
- `QuestEditor_Library/CQFUtility.cs`
