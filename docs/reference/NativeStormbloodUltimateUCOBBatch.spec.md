# Stormblood Ultimate UCOB（Batch 44）原生迁移规格

## 批次范围

本批次完成 `Stormblood/Ultimate` 第二个及全部收尾绝境本源类型 **`BossMod.Stormblood.Ultimate.UCOB.UCOB`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，24 个上游文件 / 6 阶段，登记后正式进度由 `1091 verified / 122 pending / 1 review` 推进至 `1092 verified / 121 pending / 1 review`，另 `45 excluded`，`Ultimate` 待迁由 `7` 降为 `6`）：

1. **`BossMod.Stormblood.Ultimate.UCOB.UCOB`**
   - 入口：`Presets/Raids/Entries/BahamutUltimate.cs`（`masterplayer.raid.ucob`，CFC `280`，Territory `733`「双塔尼亚」，Primary OID `0x1FDF`「双塔尼亚」，已在 `src/Scripting/ScriptManager.cs` 默认启用）。
   - 原生实现：`Presets/Raids/StormbloodUltimate/StormbloodUltimateCatalog.cs`、`Presets/Raids/StormbloodUltimate/BozjaDelubrumTimeline.StormbloodUltimate.cs`、`Presets/Raids/StormbloodUltimate/BozjaEncounter.UWU.cs`、`Presets/Raids/StormbloodUltimate/BozjaEncounter.UCOB.cs` 及 `Presets/Foray/Bozja/` 共享事件与提示输出桥接。
   - 关键对齐：
     - Lumina 客户端核表确认 CFC `280` / Territory `733`、`BNpcName`、`AID` `ExtraCastTime100ms` 以及 64 边形 `R21` 圆形场地与网格一致。
     - 6 阶段（`0..5`：P1 双塔尼亚三段、P2 奈尔、P3/P4 巴哈姆特三重奏与双塔+奈尔、P5 黄金巴哈姆特）状态机与时间轴对齐，修正 `P1FireballResolve` `checkDelay` / `maxOverdue` 与 `P3FellruinTrio` `0x50` 进入激活 `P3AethericProfusion`；对齐 `StackWithIcon`/`CastTwister`/`ImmediateTwister`/`VoidzoneAtCastTarget` `float` 转 `double` 单刻度时机。
     - 完整迁移 `Hatch`（`0x94` 拘束具生成与 `IconID.Generate` 重置）、`P1LiquidHell`/`LiquidHell`、`P1Twister`/`P3Twister`/`Twister`、`P2Heavensfall`（含 `P2HeavensfallDalamudDive` 与 `P2HeavensfallPillar`）、`Quote`（5 项台词连招子组件）、`P2BahamutsFavor*`（火球/雷链/死宣净除/救赎之翼）、`P2Cauterize`/`P2Hypernova`、`P3QuickmarchTrio`、`P3BlackfireTrio`、`P3FellruinTrio`、`P3HeavensfallTrio`、`P3EarthShaker`、`P3GrandOctet`（`Move CW/CCW` 全局提示与 1..8 引导站位/线）、`P5Teraflare`/`P5FlamesOfRebirth`/`P5MornAfah`/`P5AhkMorn`/`P5Exaflare`/`P5Enrage` 及通用 GTFO 提示抑制与 `"Move CCW"` / `"Go to neurolink!"` / `"GTFO from neurolink!"` 等输出。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/stormblood-ultimate-ucob-20261206/build07.log`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `DA122207F65EBB7F501B3A25C2F8F5CD5F657ADD7E3CD2FF605392AA2B38ECA0`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=StormbloodUltimateUCOB`（`task-39217`）→ exit `0`，`PASS: 4 regression scenarios`（Lumina CFC/BNpcName/Action/ExtraCastTime/R21 网格差分、P1 双塔尼亚→P2 奈尔全量差分、P3 巴哈五重奏→P4 双龙→P5 黄金巴哈全量差分、冷激活 Twister/`Director 0x40000005u/0x40000011u` 重开与 P5 击杀收尾）。
  - 受影响共享消费者 `--no-build --filter=StormbloodUltimateUWU` → exit `0`，`PASS: 4 regression scenarios`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project ../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=UcOb,UwU`（`task-39314`）→ exit `0`（`PASS production UwU`、`PASS production UcOb` 等全部通过）。
  - `--scripts-only --no-build`（`task-39318`，日志 `.tmp/stormblood-ultimate-ucob-20261206/scripts-only.log`）→ 独立编译通过 `574` 个内置脚本（含 `Presets\Raids\Entries\BahamutUltimate.cs`）与目录/设置校验（共 `1032` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayRegression.cs:1067` `RunFaded` `Sequence contains more than one element` 中止，exit `-532462766`）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
