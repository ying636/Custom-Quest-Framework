# 行为分类、派系与选择窗口

## CQFAction 分类

CQF 行为分类用于编辑器选择窗口的类型过滤。
- `CQFAction.ActionCategory` 基类默认返回 `CQFActionCategory.Misc`。
- 具体行为按自身语义在行为类中 `override ActionCategory`。
- CQF 行为选择窗口可使用 `Dialog_Select<CQFAction>` 或等价的行为实例数据源，让类型过滤器直接读取候选行为的 `ActionCategory`。
- 分类显示文本和 Tip 走 Keyed 翻译，例如 `CQFActionCategory_FlowControl`、`CQFActionCategory_FlowControl_Tip`。

当前分类：

1. 流程控制 `FlowControl`
- 流程顺序、分支、概率、循环、延迟、生成后执行。
- 例：`CQFAction_Sequence`、`CQFAction_Random`、`CQFAction_Condition`、`CQFAction_Chance`、`CQFAction_Loop`、`CQFAction_DelayExecute`、`CQFAction_PostGenerationExecute`。

2. 信号状态 `SignalState`
- 信号、布尔值、任务标签、游戏条件。
- 例：`CQFAction_SentSignal`、`CQFAction_SetBool`、`CQFAction_SetGlobalBool`、`CQFAction_AddQuestTag`、`CQFAction_SetGameCondition`、`CQFAction_SetGameConditionWithActions`。

3. 数据写用 `DataWrite`
- 将目标、格子、群组、区域等写入 CQF 数据。
- 例：`CQFAction_RecordToDatabase`、`CQFAction_GetThingToRecord`、`CQFAction_GetCellToRecord`、`CQFAction_RecordToGroup`、`CQFAction_RecordStartCell`、`CQFAction_FinishRect`、`CQFAction_DoActionForGroup`。

4. 生成事物 `SpawnThing`
- 只包含直接生成事物 / 自定义事物的行为。
- 容器相关不列入其中。
- 例：`CQFAction_Spawn`、`CQFAction_SpawnCustomThing`。

5. 地图行为 `MapAction`
- 子地图、入口出口、雾、污染、地图传送等地图层行为。
- 例：`CQFAction_GenerateSubMap`、`CQFAction_SwtichEntranceStatus`、`CQFAction_ActivateCustomMap`、`CQFAction_Fog`、`CQFAction_FloodUnfog`、`CQFAction_Pollute`、`CQFAction_LinkEntranceAndExit`、`CQFAction_Skip`、`CQFAction_SkipToPlayerMap`。

6. 事物变动 `ThingChange`
- 替换、摧毁、伤害、爆炸、雷击、给事物加触发器。
- 造成伤害列入此类。
- 例：`CQFAction_Replace`、`CQFAction_ReplaceUsingCustomThing`、`CQFAction_Destory`、`CQFAction_TakeDamage`、`CQFAction_Explosion`、`CQFAction_Lightning`、`CQFAction_AddThingActionTrigger`。

7. 实体相关 `Pawn`
- Pawn 状态、Hediff、Trait、Ability、Xenotype、心情、经验、职责、精神状态、关系。
- 例：`CQFAction_Hediff`、`CQFAction_SetCustomHediff`、`CQFAction_Trait`、`CQFAction_RemoveTrait`、`CQFAction_UpgradeTrait`、`CQFAction_Ability`、`CQFAction_SetDuty`、`CQFAction_SetXenotype`、`CQFAction_GainMood`、`CQFAction_GainExperience`、`CQFAction_StartMentalState`、`CQFAction_SetRelation`。

8. 派系相关 `Faction`
- 派系归属、好感度、派系驱动群体 AI。
- 例：`CQFAction_Faction`、`CQFAction_ChangeGoodwillOfFaction`、`CQFAction_Lord_Visit`。

9. 特效视觉 `VisualEffect`
- 纯视觉特效、Mote。
- 造成伤害不列入其中。
- 例：`CQFAction_DoEffect`、`CQFAction_MakeMoteStatic`、`CQFAction_ThrowMote`。

10. 对话事件 `DialogEvent`
- 消息、对话、对话管理器、任务、事件、结束游戏。
- 例：`CQFAction_Message`、`CQFAction_Quest`、`CQFAction_AddQuestDescription`、`CQFAction_Incident`、`CQFAction_StartDialog`、`CQFAction_RemoveDialogManager`、`CQFAction_AddDialogManager`、`CQFAction_AddRandomDialogManager`、`CQFAction_EndGame`。

11. 主要地图 `MainMap`
- MainMap / 主站点状态。
- 例：`CQFAction_DestroyMainSite`、`CQFAction_RecordMainSiteVisitCount`、`CQFAction_ClearMainPawnCache`。

12. 事件区域 `EventArea`
- 创建、修改、删除事件区域。
- 例：`CQFAction_CreateEventArea`、`CQFAction_AddCellToEventArea`、`CQFAction_DeleteEventArea`。

13. 杂项 `Misc`
- 不适合其他分类的行为，基类默认分类。
- 容器和库存工具类通常保持此类。
- 例：`CQFAction_OpenLootBox`、`CQFAction_ConsumeInInventory`、`CQFAction_SpawnAndAddToInventory`、`CQFAction_SpawnAndAddToContainer`、`CQFAction_ReleaseFromContainer`。

## 字符串派系字段

当 CQF 编辑器字段用 `string faction` 保存派系选择时，优先使用 `CQFEditorTools.DrawFactionSelectableText(...)` 绘制。

该工具复用现有 `PawnDataFaction` 风格：
- 使用 `CQFEditorTools.DrawSelectableText`
- 默认列出非玩家 `FactionDef`
- 额外提供 `RandomHostile`、`RandomAlly`、`RandomNeutral`、`MapFaction`

适合：
- Pawn 生成派系
- 地图、区域、事件等需要保存 `FactionDef.defName` 或特殊派系关键字的字段

注意：
- 字段标签和 Tip 仍然按具体语义单独写翻译 key，例如事件区域的“需求派系”不要直接复用生成 Pawn 的说明。
- `RandomHostile` 等在不同上下文中可能表示“随机选择派系”或“匹配对应关系派系”，实现时要按当前系统语义处理。

## 编辑器选择窗口

`Dialog_Select<T>` 是 CQF 编辑器里通用的候选项选择窗口。维护或扩展时按以下结构理解：

- 构造函数只收集数据源和回调，不在构造函数里做绘制或重筛选。
- `UpdateTs()` 是候选列表刷新入口，负责按“类型过滤 -> 搜索匹配 -> 优先级排序”得到 `items`。
- `DoWindowContents()` 只负责布局调度：标题、类型框、搜索框、滚动区、候选项、额外选项。
- 私有绘制方法分工保持清晰：`DrawTypeFilter`、`DrawSearchField`、`DrawItems`、`DrawTextureItem`、`DrawTextItem`、`DrawExtraOptions`。
- 判断方法保持无副作用：`CanShowItem`、`PassesTypeFilter`、`MatchesSearch`。
- 点击候选项统一走 `AcceptAndClose(T t)`，避免各分支重复调用 `acceptAction` 和 `Close()`。
- Tooltip 统一走 `GetTip(T t)` / `GetTip(ExtraOption option)`。

构造参数约定：
- `ts` 是原始候选列表；不要在窗口内部改写它。
- `getTexture != null` 时按图标网格绘制；否则按文本按钮列表绘制。
- `drawAction` 只用于自定义图标格内容；点击区域仍由窗口统一处理。
- `getText` 是显示文本，也参与搜索和基础 tooltip。
- `getRawText` 是额外搜索文本，不用于显示。
- `getTip` 只补充 tooltip，不参与搜索。
- `getPriority` 存在时用于 `SortBy` 排序。
- `extraOptions` 是列表末尾的特殊操作，不应混入 `ts`。
- `typeFilters` 是可选类型过滤器，签名为 `Dictionary<string, Func<T, bool>> typeFilters = null`。

类型过滤约定：
- `typeFilters == null` 时不显示类型框，并保持旧选择窗口行为。
- 字典 key 是类型框中显示的类型名。
- 字典 value 接收候选项 `T`，返回 `true` 表示该候选项属于当前类型。
- 类型框显示在搜索框上方；选择某个类型后，只绘制对应委托返回 `true` 的 `T`。
- 相关文本走 Keyed 翻译：`CQF_DialogSelectType`、`CQF_DialogSelectAllTypes`。
- 不要写成 `Dictionary<string, Func<bool, T>>`；过滤场景需要的是 `Func<T, bool>`。

维护注意：
- 新增过滤、排序、搜索规则时优先接入 `UpdateTs()` / `CanShowItem()`，不要散落在绘制分支里。
- 新增显示文本必须做双语，不要在 DLL 中硬编码中文。
- 搜索和类型筛选变化后必须调用 `UpdateTs()`。
- 图标模式和文本模式的布局常量集中在类底部，避免魔法数字散落。
- `Dialog_Select<T>` 是通用窗口；不要在窗口类里写某个 Def 或某个编辑器的专属逻辑。
