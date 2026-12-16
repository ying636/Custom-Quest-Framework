---
name: cqf-pawn-dev
description: "实现或调试 CQF 实体编辑器、实体本、ComplexPawnDef、PawnMod、PawnSpawnData、Lord、DutyMap 和 MetaLord 跨地图调动。"
---

# CQF 实体、NPC 与职责

先区分模板、生成方案和游戏内实际 Pawn。`defName` 指向模板，`entityBookId` 标识生成方案。按来源及任务查 `GameComponent_EntityBook`，多名成员按稳定编号选择。预览时避免向实际地图注册运行状态。

| 现象或工作 | 首先定位 |
|---|---|
| 模板、实体本、预览、PawnMod、生成数据和 Lord 绑定 | [实体定义与生成](references/entity-data.md) |
| 单项行为树、职责图节点切换、通知、数据库和 JobGiver | [DutyDef 与 DutyMap](references/duty-map.md) |
| 跨层调动、地图间传送、组织事件、移除和休眠 | [MetaLord](references/meta-lord.md) |
| 新增模块、序列化、翻译、源码位置及回归检查 | [实施与验证](references/implementation.md) |
| 不回床睡觉、对话转敌对后没有战斗 Job | [生活和敌对切换](references/npc-behavior.md) |

生成后职责不对时，沿 `PawnSpawnData → Lord → 默认 DutyMap → PawnModData_DutyMap` 检查覆盖顺序。查询已有状态用 `TryGetRuntime`，`GetRuntime` 会创建记录。`MetaLord` 负责跨层组织，地图的 `LordManager` 继续更新各层实际 Lord。

验证时从触发通知追到当前职责与首个 Job，再检查存读档后的监听注册。原版实现用 Rimsage，Mod 逻辑查目标版本的 `.QuestEditor_Library/`。
