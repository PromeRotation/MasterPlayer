# C03AAI（异闻阿罗阿罗岛 / Another Aloalo Island）原生迁入规格

批次：`20261204-CriterionC03AAI`  
区域：Normal `CFC 979 / Territory 1179`、Savage `CFC 980 / Territory 1180`  
覆盖源类型（6 个 `BossModule`）：
- `BossMod.Endwalker.VariantCriterion.C03AAI.C031Ketuduke.C031NKetuduke` → [C031NKetuduke.cs](Presets/Criterion/Entries/C031NKetuduke.cs) (`masterplayer.criterion.c031nketuduke`, OID `0x409C`)
- `BossMod.Endwalker.VariantCriterion.C03AAI.C031Ketuduke.C031SKetuduke` → [C031SKetuduke.cs](Presets/Criterion/Entries/C031SKetuduke.cs) (`masterplayer.criterion.c031sketuduke`, OID `0x40A3`)
- `BossMod.Endwalker.VariantCriterion.C03AAI.C032Lala.C032NLala` → [C032NLala.cs](Presets/Criterion/Entries/C032NLala.cs) (`masterplayer.criterion.c032nlala`, OID `0x403E`)
- `BossMod.Endwalker.VariantCriterion.C03AAI.C032Lala.C032SLala` → [C032SLala.cs](Presets/Criterion/Entries/C032SLala.cs) (`masterplayer.criterion.c032slala`, OID `0x40DC`)
- `BossMod.Endwalker.VariantCriterion.C03AAI.C033Statice.C033NStatice` → [C033NStatice.cs](Presets/Criterion/Entries/C033NStatice.cs) (`masterplayer.criterion.c033nstatice`, OID `0x405D`)
- `BossMod.Endwalker.VariantCriterion.C03AAI.C033Statice.C033SStatice` → [C033SStatice.cs](Presets/Criterion/Entries/C033SStatice.cs) (`masterplayer.criterion.c033sstatice`, OID `0x4065`)

## 1. 客户端 Sqpack 核表

经本机 Lumina (`Language.ChineseSimplified`) 核对 `CFC 979/980`、`Territory 1179/1180`（`IntendedUse 57/58`）：
- **C031Ketuduke**（`BNpcName 12605` 凯图嘟凯）：71 个 AID 全部命中，非零 `ExtraCastTime100ms`：`35496=8`、`35501=9`、`35517=8`、`35536=8`、`35515=8`、`35525=9`、`35527=8`、`35530=11`、`35520=8`；核对 `SID 3743/3788/3748/3747/3745`。
- **C032Lala**（`BNpcName 12639` 拉拉鲁）：74 个 AID 全部命中，非零 `ExtraCastTime100ms`：`36062=5`、`36064=5`；核对 `SID 3938/3939/3721/3790/3726..3729/3723..3725/3715/3719`。
- **C033Statice**（`BNpcName 12506` 斯塔缇丝）：70 个 AID 全部命中，非零 `ExtraCastTime100ms`：`35147=7`、`35176=7`；核对 `SID 3742/3538..3541/1257/769`。

## 2. 原生实现结构

- **目录与定义**：[C03AaiCatalog.cs](Presets/Criterion/C03AAI/C03AaiCatalog.cs) 保留 6 组 N/S 独立定义、场地中心与边界（Ketuduke `(0,0,0)` 40x40 方场、Lala `(200,0,0)` 40x40 方场、Statice `(-200,0,0)` R20 圆场）及 `ExtraCastTime` 补偿。
- **时间轴**：[BozjaDelubrumTimeline.C03Aai.cs](Presets/Criterion/C03AAI/BozjaDelubrumTimeline.C03Aai.cs) 完整映射 Ketuduke、Lala、Statice N/S 状态机与狂暴时间轴（对齐 `BossCastEnd` 并发组件激活时机）。
- **机制宿主与分 Boss 实现**：
  - [BozjaEncounter.C03Aai.cs](Presets/Criterion/C03AAI/BozjaEncounter.C03Aai.cs)：规则激活状态重置与已有演员/状态/连线重放、规范名映射与计数递进。
  - [BozjaEncounter.C031Ketuduke.cs](Presets/Criterion/C03AAI/BozjaEncounter.C031Ketuduke.cs)：`SpringCrystalsRectMove`/`Stay`/`Sphere`、`FlukeGale`、`HydrofallHydrobullet`（按条记录 `Activation` 与 `UniformStackSpread` 预测伤）、`BlowingBubbles`、`StrewnBubbles`、`RecedingEncroachingTwintides`（`3.1f` 对齐 `CastFinishAt`）、`Roar`（`100f` 自诱导安全扇与两段非互斥提示）、`AngrySeasAOE`/`Knockback` 及 `FlukeTyphoonBurst`。
  - [BozjaEncounter.C032Lala.cs](Presets/Criterion/C03AAI/BozjaEncounter.C032Lala.cs)：`Analysis`/`AnalysisRadiance`/`TargetedLight` 视向、安全方向与连线、`ArcaneArray`/`ArcanePlot` 8x8 方阵递进、`PlanarTactics`/`PlanarTacticsForcedMarch` 4m/s 强行军、`SymmetricSurge`、`SpatialTactics`（`DungeonCrossTemplate`）、`ConstructiveFigure`/`ArcanePoint`/`ExplosiveTheorem`。
  - [BozjaEncounter.C033Statice.cs](Presets/Criterion/C03AAI/BozjaEncounter.C033Statice.cs)：`TrickReload` 装弹序列全局提示、`Trapshooting`（`4.1f` 延迟对齐与 N/S 分摊分散）、`TriggerHappy`、`RingARingOExplosions`、`Dartboard` 扇环染色与中心点判断、`SurpriseBalloon` 击退（`OnEventCast` 计数）、`BeguilingGlitter` 强行军、`BurningChains`、`Fireworks`/`Fireworks1Hints`/`Fireworks2Hints` 及 `FireSpread`。
- **共享层接入**：[BozjaCatalog.cs](Presets/Foray/Bozja/BozjaCatalog.cs)、[BozjaDelubrumTimeline.cs](Presets/Foray/Bozja/BozjaDelubrumTimeline.cs)、[BozjaEncounter.cs](Presets/Foray/Bozja/BozjaEncounter.cs)、[BozjaEncounter.Output.cs](Presets/Foray/Bozja/BozjaEncounter.Output.cs)、[BozjaScript.cs](Presets/Foray/Bozja/BozjaScript.cs) 与 [ScriptManager.cs](src/Scripting/ScriptManager.cs) 默认启用 6 项入口。

## 3. 离线验证记录

- **模型差分回归**：`--filter="C03AAI"`（[BozjaRegression.C03Aai.cs](tests/BozjaRegression.C03Aai.cs)）12 场景全通过（6 Boss 各含完整时间轴差分与冷启动/重置检查，退出码 0，`FFXIV_SQPACK` 开启）。
- **生产构建**：`dotnet build MasterPlayer.csproj -p:CI=true` 退出码 0（0 错误，11 个既有警告），`bin/Debug/MasterPlayer.dll` SHA256 `DA174AD8E1A1FF9988CA9ADDDBF3FB180457CB0CD7F94985F2A3AB99A6FC6BA0`。
- **实际 DLL 专项**：`MasterPlayer.ScriptSmoke.csproj --native-replay=C031NKetuduke,C031SKetuduke,C032NLala,C032SLala,C033NStatice,C033SStatice`（[NativeDungeonReplayC03Aai.cs](tests/ScriptCompilation/NativeDungeonReplayC03Aai.cs)）6/6 全过 + 4 项共用基础用例全过，退出码 0。
- **全脚本编译**：`--scripts-only` 508 个内置入口全部独立编过并完成 10 项 ScriptCatalog/Settings 检查（其后在既有无关 `RunFaded` Territory 932 中止）。
- **未验证范围**：本批未运行全目录回归（按 `AGENTS.md §4.3`）、未验证根 SDK 11 构建、未进行游戏实机测试。
