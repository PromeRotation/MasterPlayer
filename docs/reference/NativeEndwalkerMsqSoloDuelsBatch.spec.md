# Endwalker MSQ Solo Duels（Batch 41）原生迁移规格

## 批次范围

本批次完成 Endwalker 主线高机制复杂度单人剧情战两项源类型的原生迁移与定向离线验收（共 2 个源类型，登记后正式进度 advancing from `1087 verified / 126 pending / 1 review` to `1089 verified / 124 pending / 1 review`，另 `45 excluded`）：

1. **`BossMod.Endwalker.Quest.MSQ.Endwalker.Endwalker`**
   - 入口：`Presets/Quests/Entries/EndwalkerQuest.cs`（`masterplayer.quest.endwalker`，Quest `70000`《晓月之终途》，CFC `798`，Territory `1013` `ec031`，BNpcName `10393`「芝诺斯·维托尔·加尔乌斯」，Primary OID `0x3364`，P2 Boss OID `0x3365`）
   - 原生实现：`Presets/Quests/EndwalkerMsq/EndwalkerMsqSoloCatalog.cs`、`Presets/Quests/EndwalkerMsq/BozjaEncounter.EndwalkerMsqSolo.cs` 及 `BozjaEncounter` 共享门面（`UsesRawNpcClock`、`ActiveRules` 相位规则过滤 `EndwalkerMsqSoloRules`、`ImmuneStatus`、实时伤害钟与 `NavigationForHost` 激活排序）
   - 关键对齐：
     - Lumina 客户端核表确认 Quest/CFC/Territory/BNpcName 及全部 45 项源 AID，实际消费 AID `ExtraCastTime100ms == 0`；`Square(19.5f)` 场地边界逐点网格与上游 `ArenaBounds` 一致。
     - 2 阶段 23 组件完整迁移：`Puddles` 常规与 `Hellfire` 反转 SDF（`SbExIntersectionSdfTemplate` / `SbExUnionSdfTemplate`）、`TidalWave` / `TidalWave2` P1 `StopAtWall` 射线交点/`Megaflare` 危险落点预警及 `Surecast` 免疫（`ImmuneStatus` 接入 `IsEndwalkerMsqSolo`）、`AkhMorn` 6/8 次（Finish + Effect）及 P1 仅前景色圈、`Exaflare`（`Rotation = 0f` 传给 `AOEInstance` 匹配圆形旋转）、`DiamondDust` 实时 `Activation(ewDiamondDustCaster)` 伤害钟、`DeadGaze`（`Precise = true` 与 `26968u` Finish 清理）、`SilveredEdge` 追踪/锁角/`1.4d` 双精度偏移与 3 次 Effect 退场、`SwiftAsShadow` `DungeonEncounter.QuantizedDungeonPosition` 冲锋原点、以及 `P2` `!Targetable && Hp <= 1` 收尾。

2. **`BossMod.Endwalker.Quest.MSQ.WorthyOfHisBack.WorthyOfHisBack`**
   - 入口：`Presets/Quests/Entries/WorthyOfHisBack.cs`（`masterplayer.quest.worthyofhisback`，Quest `69968`《上一任阿谢姆的教导》，CFC `795`，Territory `1014` `ec032`，BNpcName `10586`「维涅斯」，Primary OID `0x342C`）
   - 原生实现：同上共用 `EndwalkerMsqSoloCatalog.cs` 与 `BozjaEncounter.EndwalkerMsqSolo.cs`
   - 关键对齐：
     - Lumina 客户端核表确认 Quest/CFC/Territory/BNpcName 及全部 33 项源 AID，实际消费 AID `ExtraCastTime100ms == 0`；20 边形场地（初场 `24.5f`、`0x1EB27A` 死亡墙收缩至 `20f`）逐点网格与上游一致。
     - 1 阶段 18 组件完整迁移：`ArenaChange`（`1.3d`）与 `Kleos` 双规则分流、`CrepuscularRay` 存在时抑制 `CircumzenithalArc` AI 禁区、`EpeaPteroenta` 最多 2 枚风险/危险色切换、`ParhelionCone`（`167`/`168` 旋转角 + `NavigationForHost` 激活排序）与 `ParhelionDonut` 同心环、`Enomotos` `"GTFO from exaflare!"` 提示、`AfflatusAzem`（`2.1f` 间隔对齐与追击引导）、`TrueHoly`（20y 击退预警与 `"Raidwide"`，依 MP 政策省略自动插 `Surecast`/`Armslength` 动作执行）、`TrueStoneIV`、`EnomotosSmall` 及 `Adds` 目标优先级 1。

## 验证摘要

- **模型差分回归**：
  - `.tmp/halatali-verify`: `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=EndwalkerMsqSoloDuels` → exit `0`，`PASS: 5 regression scenarios`（Lumina 与多边形网格、`Endwalker` 23 组件 P1→P2、`Endwalker` 冷激活/Director 团灭重置/P2 收尾、`WorthyOfHisBack` 18 组件、`WorthyOfHisBack` 冷激活/团灭重置）。
- **受影响共享消费者回归（`--no-build` 复用已验证消费面）**：
  - `--filter=DawntrailExtremeForayFinish` → exit `0`（`PASS: 6 regression scenarios`）
  - `--filter="Quest control batch"` → exit `0`（`PASS: 15 regression scenarios`）
  - `--filter="Quest Zenos P2"` → exit `0`（`PASS: 4 regression scenarios`）
- **生产 CI 构建**：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `AF98220F01AD63FDCFBEB9874A24D08E707C6FFCE9484086B74241247F03F1BE`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `--native-replay=EndwalkerQuest,WorthyOfHisBack,QuestZenos,EndwalkerQuests` → exit `0`（`PASS production EndwalkerQuest`、`PASS production WorthyOfHisBack`、Zenos P2 与 EndwalkerQuests 全 PASS）。
  - `--scripts-only` → 编译通过 `571` 个独立内置脚本（含本批两项新入口）并完成目录与默认启用校验（共 `1029` 条 `^PASS ` 后在既有无关 Territory 932 `RunFaded` 中止）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量与受影响消费者验证）。
- **实机验证**：未执行（`not verified in-game`）。
