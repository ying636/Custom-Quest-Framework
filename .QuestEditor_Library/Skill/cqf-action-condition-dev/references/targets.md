# 目标解析与数据库

## 目标系统

### CQFAction_Target

很多动作都继承自 `CQFAction_Target`。

它的核心不是具体效果，而是：
- 先根据 `targetsText` 解析出一组目标
- 再对这些目标执行 `RealWork`

这意味着：
- 大多数动作真正的第一步不是“爆炸 / 传送 / 生成”
- 而是“先找到目标”

### 常用 target key

- `Trigger`
- 当前触发者，常见于交互者、踩陷阱者、事件触发 Pawn

- `CustomThing`
- 当前交互对象、陷阱、门、地图对象本体

- `Position`
- 当前位置，常见于生成、地图处理、区域动作

- `Inner`
- 容器 / 箱子 / 内部生成对象

- `Target`
- 群组动作或通用循环中的当前目标

- `Interviewee`
- 正式对话中的被对话对象

- `Interviewer`
- 正式对话中的发起者

### 行为 / 条件动作链中的目标使用规则

CQF 的目标来源分三类：

1. 上下文目标
- 由当前触发场景自动传入
- 交互对象通常提供 `Trigger` 和 `CustomThing`
- 陷阱通常提供 `Trigger`、`CustomThing` 或触发位置相关上下文
- 群组循环通常提供当前成员 `Target`

2. 显式目标
- 由字段直接指定
- `targetText` 指向单个目标 key
- `targetsText` 指向目标 key 列表
- 适合明确要操作某个 Pawn、Thing、Cell 或群组成员时使用

3. 数据库目标
- 由之前的 `RecordToDatabase`、`GetThingToRecord`、`GetCellToRecord`、`RecordToGroup` 等动作写入
- 后续动作或条件再通过 key 读取
- 适合跨阶段、跨对象、延迟执行或信号联动

默认规则：
- 能直接使用当前上下文时，不要额外写 `targetsText`
- 需要指定“谁被检查 / 谁被操作”时，才写 `targetText` 或 `targetsText`
- 目标要跨阶段复用时，先记录数据库，再用数据库 key
- 不要把显示文本、翻译 key、消息 key 当成目标 key
- 不要假设某个 key 天然存在；使用前要确认它来自上下文或数据库

### targetText 与 targetsText

- `targetText`：单目标字段，常见于 `DialogCondition_Target` 类条件，例如技能、特性、站位、容器状态检查
- `targetsText`：多目标字段，常见于 `CQFAction_Target` 类动作，例如记录、生成、伤害、销毁、开箱

写法判断：
- 条件检查一个对象：通常用 `targetText`
- 动作处理一组对象或位置：通常用 `targetsText`
- 动作链只依赖当前触发上下文：通常不写目标字段

### CQFAction_Condition 中的目标

`CQFAction_Condition` 不会创建新目标。

它的 `conditions` 和 `actions` 使用同一份当前 `targets`：
- 条件里用 `Trigger`，动作里仍可用同一个 `Trigger`
- 条件里用 `CustomThing`，动作里仍可用同一个 `CustomThing`
- 如果条件或动作需要额外目标，必须提前记录数据库或由上游动作传入

注意：
- `CQFAction_Condition` 只有“满足时执行”
- 它没有 `else`
- 失败分支要用另一个互斥的 `CQFAction_Condition`，通常配合 `DialogCondition_Reversal`

### 自定义事物默认目标速查

常见 CQF 自定义事物会在触发条件或动作时自动传入目标 key。写动作链时先看默认目标，不要重复记录或引用不存在的 key。

| 来源 | 默认目标 | 说明 |
|------|----------|------|
| `InteractableThing` 条件与结果动作 | `Trigger`、`CustomThing` | `Trigger` 是交互 Pawn；`CustomThing` 是当前交互物 |
| `LootBox` 的 `Open` 组件动作 | `CustomThing` | 当前打开的战利品箱；开箱 loot 不会自动变成 `Inner` |
| `CustomTrap.StepOn` | `CustomThing`、`Trigger` | `CustomThing` 是陷阱；`Trigger` 是踩中的 Pawn |
| `CustomTrap.Signal/Tick/Damaged` | `CustomThing` | 没有 Pawn 触发者时不要引用 `Trigger` |
| `CustomDoor.openingConditions` | `Trigger`、`CustomThing` | `Trigger` 是尝试开门的 Pawn；`CustomThing` 是门 |
| `CustomDoor.openingActions` | `CustomThing` | 开门动作默认没有 `Trigger` |
| `CustomContainer.openingConditions/actions` | `CustomThing`、`Inner` | `Inner` 是容器打开前缓存的内部对象，可能为空 |
| `CompActionWorker.Spawn/Tick/Signal/Damaged/Open` | `CustomThing` | 组件所在的 parent Thing |
| `CompActionWorker.Destroy` | `CustomThing` | 被销毁对象原位置的 `TargetInfo`，不一定还能当实体操作 |
| `GenerationActionWorker` | `Position` | 地图生成时 worker 所在位置 |
| `FinishRect` 矩形内动作 | `Position` | 当前遍历到的格子 |
| `DoActionForGroup` 子动作 | `Target` | 当前群组成员 |

判断规则：
- 当前触发上下文已经提供的目标，不需要先记录数据库
- 延迟执行、信号联动、跨阶段复用时，才优先记录数据库
- `Trigger` 只在确实有 Pawn 触发者的场景可用
- `Inner` 只在容器类场景可靠，且要考虑为空
- 当前自定义事物自毁通常用 `CustomThing`

### 目标解析顺序

`GameTools.GetTarget` 的单目标路径如下。

1. 先按键取当前 `targets`。已有有效目标就不再查找。
2. 上下文未命中时，显式实体引用直接返回 `CQFEntityReference.ResolveSingle` 的结果。其他键交给 `MapComponent_CQFTargets.Resolve`，优先使用上下文中的地图，没有地图时查当前任务关联的活动地图。多图同名命中不同目标会记录歧义，避免复用同名键。
3. 没有取得地图目标时，依次检查任务数据库、临时数据库和全局数据库。跨阶段引用前先记录目标。

## 数据库系统

### quest database

适合：
- 当前任务流程内的对象、位置、布尔值、群组

常用场景：
- 记录入口
- 记录出口
- 记录 Boss
- 记录关键交互物
- 记录任务阶段标记

### temporary database

适合：
- 当前交互
- 当前开箱
- 当前生成流程

常用场景：
- 某次交互链里的临时目标
- 某次地图生成中的中间对象

### global database

适合：
- 跨任务长期状态
- 全局剧情开关
- 全局唯一对象引用

### 常见误用

- 长期状态写进 `temporary database`
- 交互临时目标写进 `global database`
- 记录对象后忘了统一 `recordKey`
- 后续动作引用了错误 key

### MainSite Key 动作

- `CQFAction_DestroyMainSite` 用于销毁给定 Key 对应的主要站点。
- Key 先按上文的单目标流程解析；如果目标属于某个 `MainSite` 地图，则销毁该 `MainSite`。
- 如果解析不到目标，会继续按 `MainSite.MainMapKey`（如 `MainMap:ID`）或站点 ID 在 `MainMapWorldComponent` 已登记站点里查找。
- 主要站点销毁逻辑不要在动作里手写，统一调用 `MainMapWorldComponent.DestroyMainSite` / `TryDestroyMainSiteByKey`。
- `CQFAction_RecordMainSiteVisitCount` 用于获取给定 Key 对应 `MainSite.visitCount`，并把整数写入任务/临时/全局数据库。默认写任务数据库。

### 临时数据库

- 临时数据库现在由 `GameComponent_Editor.TemporaryDatabase` 管理，类型为 `QuestData`，不要再直接维护静态 `Dictionary<string, TargetInfo>`。
- 旧接口 `GameTools.AddTemporaryTagret` 仍可用于记录临时目标，但它会转发到 `TemporaryDatabase.RecordTarget`。
- 读取目标时 `GameTools.GetTarget` 的顺序保持为：上下文 → 实体引用或地图目标 → 任务、临时、全局数据库。
- 清理临时数据库使用 `GameTools.ClearTemporaryTargets()`；为一轮新的自定义地图生成创建新库使用 `GameTools.ResetTemporaryTargets()`。
- `recordToTemporaryBase` XML 字段保持兼容，实际写入位置是 `GameComponent_Editor.TemporaryDatabase`。

## 目标 key 速查 (targetsText)

CQFAction_Target 的子类通过 `targetsText` 指定目标来源。常用 key：

| key | 来源 |
|-----|------|
| `Trigger` | 交互者 Pawn |
| `CustomThing` | 当前交互对象 |
| `Position` | 当前位置（GenerationActionWorker 等场景） |
| `Inner` | 容器内部 |
| `Target` | 群组动作的当前目标 |
| `null` | 空目标 |
