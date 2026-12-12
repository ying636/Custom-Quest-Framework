# RimWorld 1.7 高频补丁与组件回调

2026-12-12 在 1.7.4982 rev1280 上按 Harmony 实际登记结果核对。启用全部官方 DLC、CQF、CQF 编辑器和 Poolcore。范围为这些项目提供的补丁，排除测试程序集及其他 Mod。下列频率来自调用位置，不能据此判定耗时排序。GUI 入口在同一帧可能处理布局、重绘及输入等多个事件。

## 加载范围

| 程序集 | 补丁方法数 | 目标数 | 启用条件 |
|---|---:|---:|---|
| QuestEditor_Library | 21 | 21 | CQF 主库，含 Odyssey 条件补丁 |
| CQF.Editor | 2 | 2 | 编辑器设置开启 |
| CQF.MapProjections | 16 | 14 | 请求或设置加载地图投影 |
| Poolcore.MapProjections | 3 | 3 | Poolcore 的无尽商城 |
| CQF.SeamlessMaps | 4 | 3 | 请求无缝模块并首次登记无缝连接 |

以上含低频事件。首次登记无缝连接后共 46 个补丁方法、42 个不同目标。两个程序集都挂接 Job.MakeDriver。普通 CQF 加编辑器、没有投影和无缝需求时共 23 个补丁方法。Poolcore 同时请求两个模块。只使用无缝地图的子 Mod 无需投影模块。模块声明和强制加载设置在启动时读取。

## Tick 与高频游戏逻辑

当前常驻清单中没有 TickManager.DoSingleTick、Pawn.Tick、Thing.Tick 或 Map.MapPostTick 的 Harmony 补丁。CQF.Editor 的 CQFCinematicTestSaveGuard 仅在演出测试会话内给 TickManager.DoSingleTick 和 GameDataSaveLoader.SaveGame 安装 Prefix，释放会话时移除。以下查询在游戏逻辑或绘制中可能反复调用。

| 目标 | 所属与类型 | 普通地图的执行条件 |
|---|---|---|
| Map.Biome | 主库 Postfix | 每次读取时检查地图生态组件是否覆盖生物群系 |
| Map.Biomes | 主库 Prefix | 每次读取时检查是否有自定义列表 |
| MixedBiomeMapComponent.GetBiomeAt | 主库 Postfix | 仅 Odyssey，混合生物群系且格子有效才查生态组件 |
| WildAnimalSpawner.AnimalEcosystemFull | 主库 Prefix | 查询时先检查地图父对象，普通地图沿用原版 |
| IncidentWorker.CanFireNow | 主库 Prefix | 事件候选判定时调用，可能成批执行 |
| Job.MakeDriver | 主库 Postfix，Poolcore 投影 Prefix | 创建工作驱动时检查演出绑定或无尽商城扶梯，普通工作也经过判断 |
| Building.PreApplyDamage、Pawn.PostApplyDamage、Building.Destroy | 主库，前两项 Postfix，最后一项 Prefix | 伤害或摧毁事件触发，战斗时可能密集调用 |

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
| UIRoot_Play.UIRootOnGUI | 投影 Prefix、Finalizer | GUI 事件进入及退出投影输入上下文，未聚焦且未点击时快速返回 |
| Window.InnerWindowOnGUI | 投影 Prefix、Finalizer | 每个窗口的 GUI 事件，可控投影聚焦时临时切换上下文 |
| MapInterface.MapInterfaceUpdate | 投影 Prefix | 逐帧检查聚焦状态，接管投影覆盖物绘制 |
| Game.CurrentMap、Find.Camera、CameraDriver.CurrentRealPosition | 投影 Postfix，均为 getter | 普通地图的属性读取也经过检查，仅有投影上下文时改写 |
| CameraDriver.CurrentViewRect | 投影 Prefix，getter | 有投影上下文时提供投影视区 |
| UI.MouseCell、UI.MouseMapPosition、DragBox.ScreenRect | 投影 Postfix | 投影上下文中换算指针或框选位置 |
| UI.MapToUIPosition | 投影 Prefix | 标签等世界坐标转换，单帧可多次调用 |
| CQFMapProjection.Contains | Poolcore 投影 Postfix | 只处理命中无尽商城下层的投影，可能扫描人物及扶梯 |
| GameComponent_CQFProjectionUI.DrawViewportFrames | Poolcore 投影 Prefix | GUI 绘制投影框时判断商城状态 |
| CameraPlus.EdgeUIInsets.ObserveMarker | 投影 Prefix，条件项 | 只有检测到 Camera+ 对应类型才挂接，本次未加载 |

## 原生组件回调

这些回调由游戏组件系统调度，不计入上面的 Harmony 数量。

- 主库 GameComponentTick 包括 MapManager 的复合边缘检查、MetaLord 的组织更新、LevelSchedule 的冷却、Editor 的延时任务、QuestBook 的间隔检查和 Cinematics 的游戏时间步骤。MapManager 无活跃边缘时立即返回，有边缘时按距边界的距离设置 1 至 8 tick 检查间隔。
- 主库 GameComponentUpdate 包括 MapManager 的跨区队列、复合地图、休眠和可选模块，Editor 的对话及 Cinematics 的实时步骤。MapManager.GameComponentOnGUI 处理地图标题和可选模块。
- 主库地图组件包括 CustomMapData 与 CQFSceneLighting 的 Tick、CQFSceneLighting 的更新、CQFSymmetrySettings 的更新和 GUI 桥接。另有独立物件、状态、陷阱等原生 Tick。
- MapProjections 的 GameComponent_CQFProjectionUI 每帧处理会话和来源地图，GUI 处理投影窗口和控制。MapComponent_CQFMapProjections 逐图更新并绘制。重点排查有活跃来源时的 sourceUsers.Keys.ToArray()、来源激活和投影捕获。
- Domain 在请求后通过主地图管理器和 MapComponent_Domain 的 Tick、Update、Draw、OnGUI 以及 DomainTransitionLock 的 Tick 工作。本轮未启用。未发现该模块主动注册 Harmony 补丁。
- Poolcore 的 MapComponent_Poolcore 包含 Tick、Update 和 Draw，StarTrain 与 CoreAtmosphere 包含 Update。无缝绘制层只在指定迷雾场景绘制。无缝模块没有增加独立的常驻游戏或地图组件。

## 其他低频目标

主库还挂接 Game.CurrentMap 的 setter、Game.Dispose、GetOrGenerateMapUtility.GetOrGenerateMap、MapGenerator.GenerateMap、MapGenerator.GenerateContentsIntoMap、Settlement.MapGeneratorDef、GenStep_Outpost.Generate、CaravanEnterMapUtility.Enter、IncidentWorker_NeutralGroup.SpawnPawns 和 CompLaunchable.AnyInGroupIsUnderRoof。地图投影还挂接 CameraJumper.TryJumpInternal、CameraJumper.TrySelectInternal、GameDataSaveLoader.SaveGame。

## 性能排查顺序

普通地图优先分别计数地图和相机 getter、生态查询、GUI 窗口事件。投影场景单独统计活跃来源地图数量、来源捕获与提交、视口绘制。无缝过边单独统计跨图帧和修正人物数。使用 Frame profiler 时分别看总时间、自身时间、次数及分配，避免重复累计嵌套调用。
