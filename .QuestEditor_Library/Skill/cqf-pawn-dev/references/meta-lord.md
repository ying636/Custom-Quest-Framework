# MetaLord 跨地图组织

## 所有权与更新

- `GameComponent_MetaLord.Manager` 是当前游戏的唯一管理器。`MapComponent_CQFLord.Manager` 返回同一对象，不在地图组件中保存或 Tick 总控。
- `MetaLord` 按 `rootMap + name` 唯一定位；根地图通过 pocket map 的 `sourceMap` 父链取得。一个组织的所有小组与成员必须在该根地图的范围内，并使用同一 faction。
- `LevelLord` 记录一张地图上的实际 Lord；一层可以有多个具名小组。成员同时持有组织身份与一个本地图原版 Lord 归属。
- 实际 Lord 仍由地图 `lordManager` 管理、保存和 Tick。不要在 MetaLord 中再次调用 `LordTick`。
- 总控每 60 tick 更新移动请求与有效性；定时事件按 `MetaLordEventDef.tickInterval` 调度，最小为 60。

核心源码位于 `Lord/MetaLord`、`Lord/LevelAI/LevelPather.cs`、`Component/GameComponent_MetaLord.cs`、`Job/JobDriver/JobDriver_MetaLordMove.cs`。

## 创建与配置

运行时：

```csharp
MetaLordManager manager = map.GetComponent<MapComponent_CQFLord>().Manager;
MetaLord owner = manager.GetOrCreate("CQF_Station", map, faction, eventDef, quest);
Lord group = owner.CreateGroup(map, "CQF_Guards", dutyMap, capacity: 8,
    tags: new List<string> { "CQF_Defense" });
owner.AddMember(pawn, "CQF_Guards");
```

`GetOrCreate` 对已存在组织校验 faction，以及显式传入的事件 Def 和 Quest。重复小组名、跨组织成员和无效归属会抛出含上下文的异常，不覆盖已有组织。

地图或 GroupData 使用 `LordData`：

```xml
<li>
  <name>CQF_Guards</name>
  <faction>MapFaction</faction>
  <metaLordName>CQF_Station</metaLordName>
  <capacity>8</capacity>
  <groupTags><li>CQF_Defense</li></groupTags>
  <lordJobData>
    <lordJob>QuestEditor_Library.LordJob_MetaLord</lordJob>
  </lordJobData>
</li>
```

可选 `metaLordEvents` 引用真实 `MetaLordEventDef`；`lordJobData.dutyMap` 和 `dutyMapStartNodeId` 引用现有职责图与节点。不要编造 Def 引用。`LordData.Data` 会恢复数据对象的 `lordData` 反向引用；地图生成和 GroupData 工厂沿用此入口创建实际 Lord。

Lord 编辑器选择 `LordJob_MetaLord` 后提供组织名称、容量、标签、事件 Def 和默认职责图。容量 0 表示不限；负数无效。内部组织、小组、标签和目标 Key 不翻译。

## 接收与 DutyMap

`MultLevelLordJobBase` 继承 `LordJob_ComplexCustom`。`EnsureForPawn` 识别并复用它，不能通过替换整个 Job 来绑定个人职责图。

- 小组接收首先检查地图、faction、组织归属、指定名称或标签和 `CanAddPawn`，再比较 `GetPawnAcceptScore`。
- 负分、NaN 和无穷值表示不接收；默认评分按当前人数分散新成员，已属于该组的成员优先保留。
- `Notify_PawnAdded` 只在没有有效个人 DutyMap 时应用默认图，跨层交接保留已有图和节点状态。
- `ApplyDuty` 为虚方法。有效移动请求始终覆盖个人 PawnDuty；节点更新不能覆盖移动职责。请求结束后重新应用当前个人图，无图则使用小组 fallbackDuty 或 Defend。
- 普通和 ComplexPawn 生成都会应用 Lord 默认图；放置后的 PawnMod 职责图仍可能覆盖默认值。

## 移动生命周期与传送时序

```csharp
MoveRequirment request = owner.RequestMove(pawn, targetMap, "CQF_Defense", timeoutTicks: 60000);
owner.CancelMove(pawn);
```

- 每 Pawn 一个有效请求；新请求取消旧请求。状态包括 Pending、Waiting、Moving、Completed、Cancelled、Failed。替换时先安装新请求再通知旧请求取消，事件动作可以再次替换；调用者应检查返回请求的状态，不能假定它仍然有效。
- `Moves` 只包含有效请求；`RecentMoves` 保存最近 32 条结果及原因。不要直接改内部索引或列表。
- `LevelPather.GetPathPortal` 返回按执行顺序排列的入口/出口路线，通过共同祖先支持上下行、同级和任意深度嵌套。同地图返回空列表；无共同祖先、循环父链和缺失入口/出口会显式失败。
- JobGiver 只取下一跳，检查权限、冷却、门状态和本地图可达性。暂时阻塞以原因码进入 Waiting，每 120 tick 可重试。整个请求有超时；源地图休眠时暂停该超时。
- `CQF_MetaLordMove` 使用 CQF 传送流程；`CQFMapPortal.OnEntered` 通过组织成员索引查找归属，再按 Pawn 实际地图接收。
- 原版 `EnterPortal` 在 `OnEntered` 之后向 Pawn 当前 Lord 发 `ExitedMap`。多层 Job 的 `ShouldRemovePawn` 仅当 Pawn 已生成在该 Lord 自己的地图时保留它；不能无条件忽略 ExitedMap，否则真正离开组织范围的 Pawn 会残留。
- 中间层没有小组时建立 `CQF_Default`。最终指定小组无法接收时保留请求，并用 `CQF_Transit` 保持本地 Lord 归属；只有成功加入最终接收组才完成请求。
- 到达范围外的地图会解除组织身份。死亡、被俘、换 faction、加入其他 Lord、目标地图删除会清理对应归属或请求。

## 总控事件

`MetaLordEventDef.events` 的每项是 `MetaLordEvent`：稳定 `key`、`once`、`cooldownTicks`、`trigger` 和 `actions`。Def 只存配置；组织独立保存执行状态。

`MetaLordEventTrigger` 支持 `type`、可选 `signalTag`、`groupTag`、`minimumMembers`、`maximumMembers`。信号类型包含 Tick、PawnJoined、PawnLeft、PawnKilled、PawnArrived、PawnAssigned、MoveCompleted、MoveCancelled、MoveFailed、GroupAdded、GroupRemoved、MapRemoved、External。

```xml
<QuestEditor_Library.MetaLordEventDef>
  <defName>CQF_StationEvents</defName>
  <tickInterval>2500</tickInterval>
  <events>
    <li>
      <key>CQF_Reinforce</key>
      <once>true</once>
      <trigger><type>External</type><signalTag>CQF_Reinforce</signalTag></trigger>
      <actions>
        <li Class="QuestEditor_Library.CQFAction_MetaLord">
          <operation>Move</operation>
          <organizationName>CQF_Station</organizationName>
          <mapKey>TargetMap</mapKey>
          <groupName>CQF_Defense</groupName>
          <targetsText><li>Pawn</li></targetsText>
        </li>
      </actions>
    </li>
  </events>
</QuestEditor_Library.MetaLordEventDef>
```

事件目标上下文按信号提供 `Pawn`、`Target`、`Trigger`、`RootMap`、`SourceMap`、`TargetMap` 和 `Map`。外部原版 Signal 默认仅携带可解析的 SUBJECT Pawn；调动所需目标地图必须来自任务/全局数据库的 mapKey，或显式通过 `owner.Trigger` 提供 targetMap，不能假设每种信号都有全部目标。

游戏组件在新游戏和加载后注册原版 Signal receiver。组织用有界队列处理嵌套事件，避免集合被事件动作修改时迭代失效；单次与冷却状态在动作之前更新。动作异常会记录组织、事件与异常，并禁用该事件的运行时状态，防止重复执行部分成功的动作。

成员离开先解除成员索引与实际 Lord，再通知移动取消与离开事件。事件动作可能解散组织、转移成员或替换请求；回调返回后必须重新检查归属和请求身份，不能继续覆盖已经取消的状态或应用旧小组职责。

GroupAdded 在实际子 Lord 首次 Tick 时发出，此时 Graph 和 LordToil 已初始化；不能在 `Notify_AddedToLord` 创建 Graph 之前执行需要接收成员的事件动作。

## CQF Action

`CQFAction_MetaLord` 的 `operation` 包含 CreateGroup、Join、Leave、Move、CancelMove、RemoveGroup、Signal、Disband。公共配置为 `organizationName`、`mapKey`、`groupName` 和 `targetsText`；创建还支持 faction、eventDef、dutyMap、capacity、groupTags；移动支持 timeoutTicks；Signal 使用 signalTag。

Action 先从原始上下文或数据库解析 mapKey，再筛选 Pawn targets。Move 的 mapKey 指向目标地图；不能把 Pawn 当前地图当成目标层。组织按目标地图的根范围查找；不存在组织或缺少必需目标时显式失败。

新增显示字段的 Key 位于 `Languages/*/Keyed/CQF_MetaLord.xml`，界面名称、字段标签和操作名称提供明确的中英文文本。用户已允许自主拟定显示文本，不保留同名 Key 占位符。`CQF_MetaLordMove.reportString` 英文直接写在 JobDef，中文位于 `Languages/ChineseSimplified (简体中文)/DefInjected/JobDef/CQF_MetaLord.xml`；内部组织名、小组名、标签和目标 Key 不翻译。

## 存档、休眠与清理

- 游戏组件 Deep 保存管理器和组织；组织 Deep 保存层记录、请求、事件状态，并 Reference 保存地图、faction、Quest 和 Pawn。实际 Lord 由地图保存，层记录只保存其 Reference。
- `LoadedGame` 重建成员和请求索引，恢复子 Lord 反向引用，检查失效地图和请求；不能依赖旧静态对象或旧格式迁移。
- 根地图休眠不停止组织总控；当地实际 Lord 随地图暂停。进入目标层时走已有地图激活机制。
- MapRemoved 清理层与请求；根地图移除解散组织。最近结果对已移除目标地图清空引用，避免存档残留地图引用。
- 解散使用原版 `LordManager.RemoveLord` 清理真实 Lord 和 Pawn duty/归属。`Lord.Dispose` 只释放资源，不能代替解散。

## 验证

构建 `.QuestEditor_Library/QuestEditor_Library.sln`。实机检查位于 `.QuestEditor_Library/Tests/MetaLord`，运行 `pwsh -NoProfile -File .QuestEditor_Library/Tests/MetaLord/RunChecks.ps1`；它使用独立配置/存档和隐藏游戏进程，不结束用户现有游戏。

检查真实自定义与原版传送 Job、上下行与同级/嵌套路径、成员与容量、DutyMap 共存、拒绝接收、超时/取消、事件单次/冷却/嵌套通知、取消与分组回调替换请求、离开回调成员索引、加入回调立即解散、移动中存读档、根地图休眠、目标移除和解散。测试结束只清理已验证路径的临时测试 Mod，日志保留在返回的临时目录。
