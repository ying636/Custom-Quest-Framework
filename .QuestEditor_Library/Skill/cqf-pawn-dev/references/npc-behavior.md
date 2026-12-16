# NPC 生活、敌对切换与实机验证

- `Defend` Duty 只会在职责 focus 的有限半径内运行基础需求逻辑。需要 NPC 正常回屋睡觉时，必须在其 focus 半径内放置可达、未占用且地形有效的原版床位；不能只检查地图上“某处有床”。
- 中立 NPC 通过 `CQFAction_Faction` + `CQFAction_SetDuty` 转为敌对时，先验证对话能取回正确 Quest、`PawnSpawnData.dataName` 已写入 QuestData group、目标 `FactionDef` 有运行时 faction 实例、阵营切换后的 pawn 不再受旧 Lord 阻拦，并确认新 Duty 实际产生战斗 Job。
- 关键对话目标优先直接使用 `Interviewee` 执行阵营和职责切换，其他成员再用 `CQFAction_DoActionForGroup` 批量处理，避免单体行为完全依赖分组记录。
- 敌对分支必须提供即时消息或回应节点，并在实机观察 faction、Lord、`mindState.duty` 和首个 Job；静态 XML 可解析不等于 NPC 已经进入战斗状态。
