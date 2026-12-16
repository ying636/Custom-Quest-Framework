---
name: cqf-overview
description: "用于 CQF / QuestEditor_Library 框架选型、子 Mod 接入、可选模块、领域、演出、对话表现、编辑器 UI、构建与性能排查。地图、实体、动作及任务书细节按子系统分流。"
---

# CQF 开发入口

从当前 Mod 根目录核对 `.QuestEditor_Library/`、`LoadFolders.xml` 和目标版本目录。已安装的 Skill 可能比当前检出版本新。以目标源码、实际加载的模块和 Def 为准。原版实现用 Rimsage，CQF 与其他 Mod 直接查各自源码。

## 按任务选入口

| 要解决的问题 | 首先看哪里 |
|---|---|
| 搭地图、配置入口、交互物、区域、休眠或跨图 | [cqf-map-dev](../cqf-map-dev/SKILL.md) |
| 用 MCP 查已加载素材、搭景、实机验图和导出 | [cqf-live-scene](../cqf-live-scene/SKILL.md) |
| 动作链、条件、目标丢失、信号与数据库 | [cqf-action-condition-dev](../cqf-action-condition-dev/SKILL.md) |
| 实体模板、PawnMod、生成、Lord、职责图或跨层调动 | [cqf-pawn-dev](../cqf-pawn-dev/SKILL.md) |
| 任务书章节、目标、奖励和运行进度 | [cqf-quest-book-dev](../cqf-quest-book-dev/SKILL.md) |
| Galgame 立绘、节点图片、渲染和预览 | [对话表现](references/dialog-presentation.md) |
| 录制、实体本选人、草稿与排演 | [地图演出工作台](references/cinematic-authoring.md) |
| 演出步骤、并行通道、目标绑定和结束信号 | [演出运行时](references/cinematic-runtime.md) |

交互对象负责触发，`DialogCondition` 判断是否允许，`CQFAction` 执行副作用。普通任务从 `QuestNode_Root_CustomMap`、`QuestNode_RandomCustomMap` 或 `QuestNode_DoCQFActions` 查进入点。跨阶段对象先记入匹配作用域的数据库，再用信号推进。对话未指定表现风格时沿用滚动窗口。

## 领域与按需模块

- `DomainDef`、`DomainWorker`、共享血量、外部载体与返回流程查[领域生命周期](references/domain-system.md)。由子 Mod 在 `LoadFolders.xml` 声明 `RequiresCQFModule="Domain"`。
- `surface` 管地表，`visuals` 管展开和转场，见[领域视觉](references/domain-visuals.md)。多方交叠、占领、反展开、崩塌后滞留查[领域对抗](references/domain-contest.md)。清理规则放在 `Dissolved`，实际返回才调用 `Returned`。
- 讨论架构演进时看[设计提案](references/domain-design.md)，实现状态另查源码。`GameComponent_MapManager` 统一管理普通地图及领域地图休眠。
- `MapProjections` 在地图内显示或控制另一张地图，`SeamlessMaps` 用于相邻地图的无缝通行。分别核对[投影接入](../cqf-map-dev/references/map-projections.md)和[复合地图](../cqf-map-dev/references/composite-maps.md)。

## 改动与验证

- 修改自有界面先看[统一 UI 风格](references/ui-style.md)，保留原版嵌入控件。优先用事件、组件回调和已有入口。新增补丁前核对时机、读档重建和重复注册。
- 排查 Tick、绘制、GUI 和输入时先查[高频入口](references/high-frequency-patches.md)，按[性能验证](references/runtime-performance.md)选择可复测的场景。区分离线检查、实机验证和历史结果。
- 版本、DLL 输出、模块加载和适配查[构建与验证](references/version-build.md)。默认不新增旧档兼容，既有 4.4 实体本处理见[演出工作台](references/cinematic-authoring.md)。
- `defName` 加 Mod 前缀。DLL/UI 使用 Key 与双语 Keyed。Def 用英文原文，简中放入对应 DefInjected，自定义类型使用完整命名空间。只用给定文案，缺失时同名占位。审核表 `.QuestEditor_Library/TextReview/` 只留本地。用 PowerShell 读取 XML 和翻译显式指定 UTF-8。
