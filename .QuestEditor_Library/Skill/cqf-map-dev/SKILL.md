---
name: cqf-map-dev
description: "制作和调试 CQF 的 CustomMapDataDef、子地图、入口出口、任务地图、交互物、区域布局和生态生成。覆盖复合地图、休眠、投影、背景与场景光源。"
---

# CQF 地图开发

先确定地图由什么触发、玩家从哪里进入、要完成哪些交互和如何离开。按任务打开对应的参考。需要查询实际加载的 Mod 素材或生成游戏预览时，用 [cqf-live-scene](../cqf-live-scene/SKILL.md)。

## 生成方式

| 需求 | 入口和约束 |
|---|---|
| 世界任务、MainSite、子地图、ZoneCore、传送 | [生成与站点](references/generation.md)。`CustomMapDataDef` 定义内容，`CustomMapGenerationSet` 选图，`QuestNode` 或 `CQFAction` 决定何时创建。 |
| 主城保护、按 tag 拼装、生态底图和兴趣点 | [布局用法](references/region-layout-usage.md) 与[验证方法](references/region-layout-verification.md)。追溯设计时查[区域方案](references/region-layout-design.md)或[生态方案](references/ecology-layout-design.md)。 |
| 多张相邻地图、边缘通行、小地图 | [复合地图](references/composite-maps.md)。无缝边需目标版本支持 `SeamlessMaps` 并声明模块。 |
| 在一张地图中显示或操控另一张地图 | [地图投影](references/map-projections.md)。1.7 子 Mod 声明 `RequiresCQFModule="MapProjections"`。 |
| 地图移出调度、重新激活、存读档 | [休眠与唤醒](references/hibernation.md)。用 `GameComponent_MapManager`，休眠 Thing 的 `Spawned=false`、`Map=null`。 |

## 交互和地图表现

- 固定地图、门禁、线索、破坏分支与回归验证看[任务地图](references/quest-maps.md)。`size` 表示格数，末端坐标取起点加格数减一。完全接管生成时铺满基础可通行地形，再覆盖道路、房间、入口和交互格。
- 自定义文本、交互点、箱子、陷阱、门、容器和入口字段查[物件与默认目标](references/objects.md)。正式图的隐藏触发器用 `QE_TriggerTrap`，实测接近方向、旋转和交互格。
- 先用[地图逻辑](references/map-logic.md)梳理每个触发点，再按需查[目标与数据库](../cqf-action-condition-dev/references/targets.md)、[信号参数](../cqf-action-condition-dev/references/signals.md)或[动作和条件 XML](../cqf-action-condition-dev/SKILL.md)。临时库只用于当前生成或交互过程。
- 地形材质、旋转、嵌套标签和字段错误查[XML 反例](references/xml-checks.md)。优先核对目标版本源码和实际导出。`defName` 加 Mod 前缀，文本用给定的双语内容或同名占位。
- 星空、动态特效查[背景](references/background.md)，全景外围接光查[背景补光](references/map-background-lighting.md)，点光、聚光、条形光、软阴影与散射查[场景光源](references/scene-lighting.md)。

交付前检查从入口到关键交互再到出口的完整路径。验证条件失败、破门绕行、重入、信号接收及任务结束。区分 XML 检查、游戏内寻路和实际操作结果。
