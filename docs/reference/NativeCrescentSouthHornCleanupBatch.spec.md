# 新月岛南征收尾三模块迁移规格（`CE115CursedConcern` / `FTB0SanguineRecluse` / `FatalAllure`）

本批次完成黄金黎明新月岛南征（`Territory 1252` / `CFC 1018` `o6b1`）剩余 3 个 `TrivialPhase` + `AISupport` 源类型（`CE115CursedConcern` 7 组件、`FTB0SanguineRecluse` 4 组件、`FatalAllure` 4 组件）共 15 个常驻组件的原生迁移与离线差分/实际 DLL 专项验收。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | 业务 ID | `PrimaryOid` | 成熟度 | 常驻组件 |
|---|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Foray.CriticalEngagement.CE115CursedConcern.CE115CursedConcern` | `Presets/Foray/Entries/CE115CursedConcern.cs`（`masterplayer.ce.ce115cursedconcern`） | `1252` | `1018` | `DynamicEvent 45`（贩卖诅咒的商贩——金钱龟） | `0x46E7` | `AISupport` | `7` |
| `BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB0SanguineRecluse.FTB0SanguineRecluse` | `Presets/Foray/Crescent/Entries/ForkedBloodSanguineRecluse.cs`（`masterplayer.foray.forked.blood.sanguinerecluse`） | `1252` | `1018` | `BNpcName 13868`（力之隐者） | `0x482E` | `AISupport` | `4` |
| `BossMod.Dawntrail.Foray.FATE.FatalAllure.FatalAllure` | `Presets/Fates/Crescent/Entries/FatalAllure.cs`（`masterplayer.fate.fatalallure`） | `1252` | `1018` | `FATE 1971`（美丽的咒杀者——执行者） | `0x47DF` | `AISupport` | `4` |

注：三作共 32 个消耗 AID 经 Lumina 核表，`ExtraCastTime100ms` 均为 `0`；核对 `SID`：`991`（魅惑）、`3364`（死亡宣告）、`4342`/`4343`/`4344`（虚假的财宝）、`4376`（搬运）。

## 2. 关键机制与安全/执行边界

1. **`CE115CursedConcern`（`Presets/Foray/Crescent/CE115CursedConcernCatalog.cs` + `BozjaEncounter.CrescentSouthHornCleanup.cs`）**：
   - `Arena` 使用 `DungeonEncounter.QuantizedDungeonPosition(new(72f, 0, -545f))` 对齐 `WPos.Quantized()` 中心、`CircleGeometry(..., 25)` 及 `PullRadius = 30`。
   - `Earthquake`（`41528` Start → `+0.9s` 全局提示 `"Raidwide"` 与 `Damage` 预测，`41529` Effect 清除）。
   - `Waterspout`（`41527` `Circle(12)` 保留原始 `cast.Location`/`cast.Rotation`，`MaxCasts=8`，对齐 `SimpleAOEs` 的 `count > 1` 时首项 `Danger`）；`HoardWealth`（`43372` `Fan(40, 60°)` `MaxCasts=3`）。
   - `CostOfLiving`（`41522` `SimpleKnockbacks` 30 码，`maxCasts=1`，检查防击退免疫 `WindImmune`，通过 `CrescentKnockbackTemplate(Center, Origin, 30f, 23f, [])` 发布导航并预测落点/提示）。
   - `BuyersRemorseECFreeze`（`SID 4342 -> Pyretic / "Stop everything!"`、`SID 4343 -> Freezing / "Move!"`，接入 `cll3PreviousPositions` 高度变化检测与死亡清槽，仅作 `SpecialMode` 诊断与文本提示）。
   - `BuyersRemorseForcedMarch`（`SID 4344` 35 码前向强行军，无视防击退；发布中心 `Circle(15)` 禁区与 `ForbiddenDirections` 扇区并经 `GazeDirections` 输出）。
   - `WhatreYouBuying`（`41515`/`43452` 采集 `GemBlue`/`GemRed`/`Shell` R7 圈，8 槽 `Tether 328..333` 记价，`SID 4376` `0x29..0x31` 达标翻绿并切 `SanDoriaInvertedCircleTemplate(7)`，`Icon 503/504` 清槽，`41516` Effect 全清；**`AddHints` 不发 `"GTFO from aoe!"`**；前缀绘制按位匹配橙色金币，导航 `GoalZones` 按最高置位金币发 `Circle(2f + HitboxRadius)` `GoalPriority=5` 并置入 `NavigationForHost` 非 `ForbiddenZones` 分支，**`CE115InteractTarget` 仅作文本诊断，零自动交互执行**）。

2. **`FTB0SanguineRecluse`（`Presets/Foray/Crescent/ForkedBloodSanguineRecluseCatalog.cs` + `BozjaEncounter.CrescentSouthHornCleanup.cs`）**：
   - 对齐 `SimpleBossModule`：R30 圆场实时跟随当前视角玩家中心，并在 `!primary.Actor.InCombat` 时立即重置。
   - `TartareanFlame`（`43263` `Donut(8, 40)`）；`TartareanThunder`（`43264` `Circle(20)`）与 `Cryptcall`（`43264` Start 触发 `+3s` `Fan(35, 120°)`、`43265` Finish 清除，互不吞没事件）。
   - `Doom`（`SID 3364` 按 `ClassJob` 是否为治疗/诗人输出 `"Cleanse yourself! (Doom)."` / `"You were doomed! Get cleansed fast."` / `$"Cleanse {Name}! (Doom)"`；**严格仅提示，零自动康复/光阴神执行**）。

3. **`FatalAllure`（`Presets/Fates/Crescent/CrescentFateEncounter.FatalAllure.cs` + `CrescentFateCatalog.cs` + `CrescentFateScript.cs`）**：
   - `Mini`（`43046` `Fan(30, 120°)`）、`ArmOfPurgatory`（`43269` `Circle(20)`）、`VoidFireIII`（`43049` `Circle(10)`）。
   - `DarkMistVoidFireIII`（`43048` Start 发 R25 圆，读条结束保留，`43049` Effect 置 `darkMistDone`，复用 `HuntAglaopePendingStatuses` 跟踪待生效 `SID 991` 魅惑状态直至实装或确认后清除）。
   - 目标优先级与小怪绘制：`0x47E0 VodorigaServant = 2`（含红点绘制）、`0x47DF Boss = 1`、战斗中其余 = `0`、脱战 = `-3`。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json`（`.NET SDK 10.0.303`）；仓库根 `global.json` 为 `11.0.100`，未改动。
- Lumina 客户端查询：`.tmp/crescent-south-horn-cleanup-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.CrescentSouthHornCleanup.cs` & `tests/CrescentFateFatalAllureRegression.cs`）：
  - `--filter="CE115CursedConcern"` → `.tmp/crescent-south-horn-cleanup-20261204/model-ce115.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `--filter="SanguineRecluse"` → `.tmp/crescent-south-horn-cleanup-20261204/model-ftb0.log` 退出 `0`，`PASS: 1 regression scenarios`。
  - `--filter="FatalAllure"` → `.tmp/crescent-south-horn-cleanup-20261204/model-fatalallure.log` 退出 `0`，`PASS: 1 regression scenarios`。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/crescent-south-horn-cleanup-20261204/build01.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`20299C3E10A9ED728ECA7DE38FB4DD2C2D0F85ABA65E22BD0220E06907595B34`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayCrescentSouthHornCleanup.cs` 与 `ScriptCatalogRegression.cs`）：
  - `--native-replay=CE115CursedConcern,FTB0SanguineRecluse,FatalAllure,WavedAway` → `.tmp/crescent-south-horn-cleanup-20261204/replay.log` 退出 `0`。
  - `--scripts-only` → `.tmp/crescent-south-horn-cleanup-20261204/scripts-only.log` 全部 `491` 个内置入口输出 `PASS independent script compilation`（含三项新入口）及 `ScriptCatalogRegression` 全项 PASS（随后在既有无关 Territory `932` `RunFaded` 处中止）。
- 全目录回归 `0` 次；未部署至游戏目录、未提交或推送；真机环境及 `.NET 11` SDK 构建未在本批次验证。
