# RimWorld 1.7 高频补丁与组件回调

2026-12-12 在 1.7.4982 rev1280 上按 Harmony 实际登记结果核对。启用全部官方 DLC、CQF、CQF 编辑器和 Poolcore。范围为这些项目提供的补丁，排除测试程序集及其他 Mod。下列频率来自调用位置，不能据此判定耗时排序。GUI 入口在同一帧可能处理布局、重绘及输入等多个事件。

## 加载范围

| 程序集 | 补丁方法数 | 目标数 | 启用条件 |
|---|---:|---:|---|
| QuestEditor_Library | 20 / 21 | 20 / 21 | 启动时安装两个生态查询，Odyssey 再加一项格子查询。首次写入或读档恢复覆盖前跳过组件查找 |
| CQF.Editor | 2 | 2 | 编辑器设置开启 |
| CQF.MapProjections | 3 → 6 → 16 | 3 → 6 → 14 | 保存保护、地图和相机 getter → 首次渲染 → 首次交互。Camera+ 从渲染阶段起另加一个目标 |
| Poolcore.MapProjections | 3 | 3 | Poolcore 的无尽商城 |
| CQF.SeamlessMaps | 4 | 3 | 请求无缝模块并首次登记无缝连接 |

以上含低频事件。普通 CQF 加编辑器、没有投影和无缝需求时为 22 个补丁方法，开启 Odyssey 时为 23 个。启用 Odyssey、编辑器和 Poolcore，且已使用可控投影、无缝连接，未启用 Camera+ 时按清单合计 46 个补丁方法、42 个不同目标。两个程序集都挂接 Job.MakeDriver。投影的渲染和交互补丁在进程内按需安装，休眠或移除投影不卸载补丁。

生态覆盖必须验证已经查询过的格子。关闭 Odyssey 后，延迟安装 Map.Biome 的实机测试曾出现地图和列表均返回 BorealForest，而 GetBiomeAt 仍返回原值 TemperateForest 的情况。保留启动时安装，进程内首次使用覆盖后才按地图检查组件，清空覆盖后仍检查当前地图。

## Tick 与高频游戏逻辑

当前常驻清单中没有 TickManager.DoSingleTick、Pawn.Tick、Thing.Tick 或 Map.MapPostTick 的 Harmony 补丁。CQF.Editor 的 CQFCinematicTestSaveGuard 仅在演出测试会话内给 TickManager.DoSingleTick 和 GameDataSaveLoader.SaveGame 安装 Prefix，释放会话时移除。以下查询在游戏逻辑或绘制中可能反复调用。

| 目标 | 所属与类型 | 普通地图的执行条件 |
|---|---|---|
| Map.Biome | 主库 Postfix | 生态补丁共用上次命中的组件下标。先核对当前地图的下标范围和类型，未命中再扫描。只记下标，不持有地图或生物群系 |
| Map.Biomes | 主库 Prefix | 每次读取时检查是否有自定义列表 |
| MixedBiomeMapComponent.GetBiomeAt | 主库 Postfix | 仅 Odyssey，混合生物群系且格子有效才查生态组件 |
| WildAnimalSpawner.AnimalEcosystemFull | 主库 Prefix | 查询时先检查地图父对象，普通地图沿用原版 |
| IncidentWorker.CanFireNow | 主库 Prefix | 地图目标先检查休眠和排队休眠，仅自定义地图遍历事件标签，首个匹配即放行 |
| Job.MakeDriver | 主库 Postfix，Poolcore 投影 Prefix | 主库没有待绑定演出工作时跳过弱表查询。仅在 StartJob 调用期间保留待绑定登记，仍能接住同步完成的工作 |
| Building.PreApplyDamage、Pawn.PostApplyDamage、Building.Destroy | 主库，前两项 Postfix，最后一项 Prefix | 没有触发器或建筑生成配置时跳过对应分支。职责受伤通知独立判断。保留原伤害时机和施加者 |

动作和 PawnMod 通过 RegisterThingTrigger 登记目标。首次受伤按 Thing 建立索引，登记变化或读档后重建。处理当前命中时保留原顺序，回调新增的触发器留到下一次伤害。公开的 Triggers 返回可写列表，调用方可能持有并修改其内容，访问后该组件使用实时匹配，仅命中时才创建快照。使用只读检查也会触发此回退。

## 每帧绘制、GUI 与输入

| 目标 | 所属与类型 | 执行范围 |
|---|---|---|
| Game.UpdatePlay | 无缝 Prefix | 首次登记后每个游戏帧检查待处理引用，有队列才执行跨图 |
| DynamicDrawManager.ComputeCulledThings | 无缝 Prefix、Finalizer | 每次动态剔除批次检查临时列表，仅修正过边后位置尚在界外的人物，结束即恢复。不向原版逐人循环插入代码 |
| Selector.HandleMapClicks | 无缝 Prefix | 处理地图输入时先判断鼠标右键按下，再检查当前地图和选中人物 |
| ColonistBar.CheckRecacheEntries | 主库 Transpiler | 原版触发重建时过滤复合地图成员并计算布局 |
| Map.DrawMapClippers | 主库 Postfix | 原版准备画地图边界时检查地图背景 |
| DesignatorManager.ProcessInputEvents | 编辑器 Prefix | 检查鼠标右键和背景放置状态 |
| OptionListingUtility.DrawOptionListing | 编辑器 Prefix | 绘制相应选项列表时运行 |
| UIRoot_Play.UIRootOnGUI | 投影 Prefix、Finalizer | 未聚焦且未点击时立即返回。点选时从顶层向下查找首个命中的已启用投影，纯显示层仍可遮挡下层 |
| Window.InnerWindowOnGUI | 投影 Prefix、Finalizer | 每个窗口的 GUI 事件，可控投影聚焦时临时切换上下文 |
| MapInterface.MapInterfaceUpdate | 投影 Prefix | 逐帧检查聚焦状态，接管投影覆盖物绘制 |
| Game.CurrentMap、Find.Camera、CameraDriver.CurrentRealPosition | 投影 Postfix，均为 getter | 普通地图的属性读取也经过检查，仅有投影上下文时改写 |
| CameraDriver.CurrentViewRect | 投影 Prefix，getter | 有投影上下文时提供投影视区 |
| UI.MouseCell、UI.MouseMapPosition、DragBox.ScreenRect | 投影 Postfix | 投影上下文中换算指针或框选位置 |
| CQFMapProjection.Contains | Poolcore 投影 Postfix | 只处理命中无尽商城下层的投影，可能扫描人物及扶梯 |
| GameComponent_CQFProjectionUI.DrawViewportFrames | Poolcore 投影 Prefix | GUI 绘制投影框时判断商城状态 |
| CameraPlus.EdgeUIInsets.ObserveMarker | 投影 Prefix，条件项 | 只有检测到 Camera+ 对应类型才挂接，本次未加载 |

## 原生组件回调

这些回调由游戏组件系统调度，不计入上面的 Harmony 数量。

- 主库 GameComponentTick 包括 MapManager 的复合边缘检查、MetaLord 的组织更新、LevelSchedule 的冷却、Editor 的延时任务、QuestBook 的间隔检查和 Cinematics 的游戏时间步骤。MapManager 无活跃边缘时立即返回，有边缘时按距边界的距离设置 1 至 8 tick 检查间隔。
- 主库 GameComponentUpdate 包括 MapManager 的跨区队列、复合地图、休眠和可选模块，Editor 的对话及 Cinematics 的实时步骤。MapManager.GameComponentOnGUI 处理地图标题和可选模块。
- 主库地图组件包括 CustomMapData 与 CQFSceneLighting 的 Tick、CQFSceneLighting 的更新、CQFSymmetrySettings 的更新和 GUI 桥接。另有独立物件、状态、陷阱等原生 Tick。
- MapProjections 的 GameComponent_CQFProjectionUI 只在编辑会话中执行更新。持有来源时立即激活，之后通过休眠请求检查和批量收集保护来源，不再每帧重复唤醒。视口边框、状态文字和对应提示只在重绘时处理，编辑器和按钮保留输入事件。MapComponent_CQFMapProjections 仍逐图验证可变配置并激活已启用投影的来源。
- Domain 在请求后通过主地图管理器和 MapComponent_Domain 的 Tick、Update、Draw、OnGUI 以及 DomainTransitionLock 的 Tick 工作。本轮未启用。未发现该模块主动注册 Harmony 补丁。
- Poolcore 的 MapComponent_Poolcore 包含 Tick、Update 和 Draw，StarTrain 与 CoreAtmosphere 包含 Update。无缝绘制层只在指定迷雾场景绘制。无缝模块没有增加独立的常驻游戏或地图组件。

## 其他低频目标

主库还挂接 Game.CurrentMap 的 setter、Game.Dispose、GetOrGenerateMapUtility.GetOrGenerateMap、MapGenerator.GenerateMap、MapGenerator.GenerateContentsIntoMap、Settlement.MapGeneratorDef、GenStep_Outpost.Generate、CaravanEnterMapUtility.Enter、IncidentWorker_NeutralGroup.SpawnPawns 和 CompLaunchable.AnyInGroupIsUnderRoof。地图投影还挂接 CameraJumper.TryJumpInternal、CameraJumper.TrySelectInternal、GameDataSaveLoader.SaveGame。

## 哪些工作可以交给原版

| 需求 | 原版入口或 CQF 现有机制 | 适用范围 |
|---|---|---|
| 投影标签定位 | UI.MapToUIPosition 通过 Find.Camera 做坐标转换 | 原版路径可用，但配对测试未显示稳定的整帧收益。5.21 保留投影标签补丁，直接使用宿主相机换算，避免仅为标签创建输入相机 |
| 编辑器持有来源 | AcquireSource、ReleaseSource 和地图休眠请求检查 | 已撤掉界面每帧重复唤醒。启用投影的可变配置仍由地图组件核对 |
| 固定背景关闭地图边界 | MapGeneratorDef.disableMapClippers | 可供使用独立生成器且始终关闭边界的地图采用。编辑器预览和运行时切换按地图生效，不能改共享 Def |
| 只关心建筑耐久变化 | Map.events.BuildingHitPointsChanged | 只提供建筑，缺少 DamageInfo。ThingComp 可用于自有物件，原版 Pawn.PostApplyDamage 的后续处理仍晚于组件回调 |
| 指定工作完成通知 | 自有 JobDriver 可以自行 AddFinishAction | 任意原版工作由 StartJob 创建驱动并直接推进首个 toil，返回后再绑定可能漏掉同步完成，GetCachedDriver 也不保证是实际执行的驱动 |
| 地图生态与事件 | 口袋地图可使用独立的 pocketTileInfo，普通地图通过世界格读取生态。IncidentDef.TargetAllowed 只覆盖部分入口 | 同一世界格上的地图需独立覆盖，强制事件还能绕过 TargetAllowed。继续保留通用拦截 |
| 纯预览或固定画面 | 自有绘制层可直接展示已有纹理 | 若要实时渲染另一张地图，原版绘制仍读取全局地图、相机和视区。复用原版选择、拖拽和延后菜单还需要对应交互上下文 |

不要在 GUI 或每帧更新中反复安装和卸载 Harmony 补丁。新功能优先在状态变化时登记和释放，或使用已有组件回调。只有需要拦截任意原版对象、精确时机或跨地图全局读取时，再核对是否有等价回调。

## 性能排查顺序

运行 `Tests/MapProjectionsRuntime/RunChecks.ps1 -Modules Both -CameraPlus -Profile`，指定独立的 `-RunRoot`。在原版分析器采集之前，`Profiler/FrequentCalls.json` 记录 100 条冷却、普通地图事件前缀、地图生物群系、无触发器受伤、无演出绑定和持有一个来源时的更新。每组预热 30000 次、计量 120000 次。冷却每刻递减，只在有到期项时清理。随后每个投影场景预热 35 帧、采集 120 帧。分析器可能省略极短的无分配调用，不能用缺失的记录推算耗时为零。

普通地图优先分别计数地图和相机 getter、生态查询、GUI 窗口事件。投影场景单独统计活跃来源地图数量、来源捕获与提交、视口绘制。无缝过边单独统计跨图帧和修正人物数。使用 Frame profiler 时分别看总时间、自身时间、次数及分配，避免重复累计嵌套调用。

## 5.20 本地优化对照

1.7.4982 rev1280，中文、Camera+、Domain 和 MapProjections，基线为 f7f42be 源码。测试分别启动独立进程，使用相同的场景构造步骤，各自保存并重载，未固定同一份存档。三轮各通过 179 项实机检查，十组各 120 帧无丢失。另通过地图和生态 86 项、休眠调度 56 项离线检查。

| 固定调用 | 基线 ns/次 | 最终 ns/次 | 基线 B/次 | 最终 B/次 |
|---|---:|---:|---:|---:|
| 100 条未到期冷却 | 1526.33 | 1347.60 | 0 | 0 |
| 普通地图事件前缀 | 37.31 | 51.83 | 24 | 0 |
| Map.Biome | 27.45 | 29.51 | 0 | 0 |
| 持有一个来源的投影更新 | 224.93 | 101.37 | 32 | 0 |

开启操作面板的单个可控投影，每组 240 次 GameComponentOnGUI。来源有 5 人时分配从 84480 B 降至 68160 B，累计用时从 13.31 ms 升至 18.32 ms。53 人时分配从 84480 B 降至 45120 B，累计用时从 73.44 ms 降至 27.07 ms。BeginGUI 的上下文仍为每次 64 B。跨进程时间波动明显，事件和生态查询没有测得稳定提速。以上只反映指定入口，不能推算整局 FPS 或 TPS。

本机记录位于 `D:/RimWorld-Dev/TestWorkspaces/CQFHighFreq_f7f42be`。FrequentCalls.json 记录固定调用和程序集哈希，ProfilerComparison.csv 汇总原版采样。Before 为源码基线，After 为首次调整，Final 另将面板状态文字限制到重绘时处理。

## 5.20 按需安装与受伤分发复测

2026-12-12 在 1.7.4982 rev1280 离线副本比较上一轮本机 DLL 与本轮最终版，中文、Camera+、Domain 和 MapProjections。主库单独验证时启用 Odyssey，96 项检查通过，包含首次覆盖、重复赋值、混合地图、副本重载、伤害首次登记及回调修改。关闭 Odyssey 的地图布局与生态实机检查 52 项通过，覆盖格子查询和存读档。带投影的基线和最终版分别通过 180、187 项。最终版新增 7 项安装范围和命中复用检查。两轮投影各有 10 组 120 帧采样。固定调用均预热 30000 次，再测 120000 次。

| 入口 | 基线 ns/次 | 最终 ns/次 | 基线 B/次 | 最终 B/次 |
|---|---:|---:|---:|---:|
| 无触发器的人物受伤后缀 | 469.51 | 77.18 | 200 | 0 |
| 无待绑定演出工作的 AttachDriver | 24.83 | 5.22 | 0 | 0 |
| 尚未启用生态覆盖的 Map.Biome | 23.71 | 13.88 | 0 | 0 |
| 持有一个来源的投影更新 | 34.68 | 60.50 | 0 | 0 |

两组可控投影的 BeginGUI 原先各记录 240 次、15360 B，最终版只保留了 21 次和 16 次，记录到的分配为零。独立检查确认相邻事件复用对象，不能从极短样本缺失推断整帧零分配。GameComponentOnGUI 两组各 240 次，累计用时分别由 23.96 ms 和 23.89 ms 降至 10.06 ms 和 8.79 ms，分配仍分别为 68160 B 和 45120 B。持有一个来源的投影更新计时上升，不能由这些跨进程样本推论整体吞吐。实际伤害派发仍会为命中的动作创建目标字典。

对照数据与测试回执保留在 `D:/RimWorld-Dev/TestWorkspaces/CQFOnDemand_1797062743953` 的 FrequentCalls.json、ProfilerComparison.csv 和各轮 Evidence 目录。Baseline 为上一轮本机 DLL，Candidate 为已放弃延迟安装生态补丁的试验版，Final 为最终版，CoreFixed 和 EcologyFixed 使用相同的最终主库。使用上一轮 DLL 复测时需使用同一版基线测试程序集，旧 DLL 不支持分阶段安装断言。

## 5.20 投影标签与来源持有复测

2026-12-12 使用 1.7.4982 rev1280、简体中文及独立进程。含 Domain 和 Camera+ 的旧版通过 193 项，新版通过 196 项。只启用 MapProjections 的新版通过 188 项。两种新版配置的 DLL 哈希一致，均验证了投影输入时的标签、非等比缩放、裁切、平移、嵌套视角、选择、菜单、重复持有、释放、休眠和读档。每轮原版分析器记录 10 组各 120 帧，未丢事件。

界面组件持有一个来源、未进入编辑会话时，连续七组分别预热 30000 次、计量 120000 次。带 Camera+ 的旧版、带 Camera+ 的新版和仅投影的新版中位数依次为 114.68、2.83 和 17.76 ns/次，三轮调用均无分配。这里测的是界面组件的更新入口，未包含地图绘制。

带 Camera+ 时，5 人和 53 人单可控投影的帧耗时中位数分别从 7.80、8.09 ms 变为 7.39、7.44 ms。四个显示投影则从 10.25、14.41 ms 变为 13.33、14.56 ms。各进程重新生成场景，不能把整帧波动归因于某个补丁。各轮控制台均无 ERROR，仍有翻译、静态资源及退出时持久分配未释放等警告。

记录位于 `D:/RimWorld-Dev/TestWorkspaces/CQFNative_1797064154743`。Measured.json 保存调用样本、测试统计和程序集哈希，FrameComparison.csv 保存逐场景帧中位数和 GUI 统计。Before、Native、Plain 依次对应旧版、新版及仅投影的新版。

## 5.20 同帧重复投影复测

2026-12-12 在 1.7.4982 rev1280 保留现有地图、相机和视区补丁，仅合并相同纯显示视图的重复捕获。旧版基线 196 项通过，新版含 Camera+ 与 Domain 的 228 项、仅投影的 220 项通过。新版每轮 18 组各 120 帧，未丢事件。主库未更换。

下表比较同一进程同一暂停场景中的四个窗口。交替关闭、开启、开启、关闭 AllowFrameSharing，每组预热 35 帧、采集 120 帧。耗时和分配取原版分析器中投影地图组件最外层绘制记录，两轮各 120 帧的平均值。不同进程的负载和地图不同，不用跨进程的帧差估算收益。

| 配置 | 来源人数 | 独立绘制 ms/帧 | 共享绘制 ms/帧 | 独立分配 B/帧 | 共享分配 B/帧 |
|---|---:|---:|---:|---:|---:|
| Camera+ 与 Domain | 5 | 2.23 | 0.75 | 19903 | 4986 |
| Camera+ 与 Domain | 53 | 3.07 | 0.91 | 83277 | 20992 |
| 仅投影 | 5 | 2.32 | 0.92 | 10746 | 2724 |
| 仅投影 | 53 | 4.15 | 1.23 | 43696 | 10636 |

四个相同视图的捕获次数由每 120 帧 480 次降至 120 次，四个不同裁切视图仍为 480 次。逐字节比对同帧独立与共享图像，验证关闭首个投影、改变裁切、切换控制和恢复共享。结果只适用于匹配的重复视图。单窗口及普通地图没有这部分收益。控制台无 ERROR，仍有静态资源、翻译和退出时的持久分配警告。

本机证据位于 `D:/RimWorld-Dev/TestWorkspaces/CQFDisplay_1797064994617`。Before 是旧版，Native 和 Plain2 分别为带 Camera+ 和仅投影的新版。FrameComparison.csv 汇总每组外层绘制、整帧和 GUI 采样，Measured.json 记录测试回执及程序集哈希。
