# Stormblood Ultimate UWU（Batch 43）原生迁移规格

## 批次范围

本批次完成 `Stormblood/Ultimate` 首个绝境本源类型 **`BossMod.Stormblood.Ultimate.UWU.UWU`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，26 个上游文件 / 5 阶段，登记后正式进度由 `1090 verified / 123 pending / 1 review` 推进至 `1091 verified / 122 pending / 1 review`，另 `45 excluded`，`Ultimate` 待迁由 `8` 降为 `7`）：

1. **`BossMod.Stormblood.Ultimate.UWU.UWU`**
   - 入口：`Presets/Raids/Entries/UltimaWeaponUltimate.cs`（`masterplayer.raid.uwu`，CFC `539`，Territory `777`「究极神兵绝境战」，Primary OID `0x2212`「迦楼罗」，已在 `src/Scripting/ScriptManager.cs` 默认启用）。
   - 原生实现：`Presets/Raids/StormbloodUltimate/StormbloodUltimateCatalog.cs`、`Presets/Raids/StormbloodUltimate/BozjaDelubrumTimeline.StormbloodUltimate.cs`、`Presets/Raids/StormbloodUltimate/BozjaEncounter.UWU.cs` 及 `Presets/Foray/Bozja/` 共享门面（`UsesRawNpcClock`、`ObservePatriotTether`、`ActiveRules` 相位过滤 `sbUltActiveRules`、`BozjaScript` 前景绘制与演员表接入）。
   - 关键对齐：
     - Lumina 客户端核表确认 CFC `539` / Territory `777`、`BNpcName`（`1644` 迦楼罗 / `1185` 伊弗利特 / `1801` 泰坦 / `2143` 拉哈布雷亚 / `2137` 究极神兵）、全量 `UWU.AID` 与目录消费 AID `ExtraCastTime100ms == 0` 以及 64 边形 `R20` / `R16` / `R12` 场地逐点网格一致。
     - 5 阶段时间轴（迦楼罗 → 伊弗利特 → 泰坦 → 拉哈布雷亚 + 究极神兵 → 究极幻想与三蛮神轮盘 `ActorCastStartFork` + 尾哨兵）及 `while` 相位推进循环、`P2` targetable 主体伊弗利特缓存对齐。
     - 修复 `BozjaEncounter.Output.cs` `BozjaRuleKind.Aoe` 自动发射与 `StormbloodUltimateVisible` 重复输出冲突（保留 `P2Eruption` `Artillery` + `EruptionCircle`）；`BackRayRect` 采用 `ThaleiaBackRectTemplate` 对齐 `P2CrimsonCyclone`（`49/5`、`44.5/0.5`）与 `P3Landslide`（`44.55/4.55`、`40.5/0.5`、`40+HitboxRadius`）生形与 SDF；对齐 `P1WickedWheel`/`P1Mesohigh`/`P2SearingWind`（`includeDeadTargets: true`）/`P3Geocrush2`（`OnEventCast(11110)` 计数）/`P3Landslide` `OnCastFinished` 早返回/`P4UltimatePredation` `UwUArcList` 两步解算/`P4HomingLasers` 零预伤/`GenericKnockback`（`P2VulcanBurst`、`P3Upheaval` `ignoreImmunes: true`、`P4VulcanBurst`、`P5AethericBoom`）零禁区与 `"About to be knocked into danger!"` 提示。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-38545`）→ exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `6171a4de38995c39bc82dc1c2b92c57a07cb9912ff243dbbd84e905154359083`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=StormbloodUltimateUWU`（`task-38584`）→ exit `0`，`PASS: 4 regression scenarios`（Lumina/CFC/BNpcName/ExtraCastTime/三场地网格、P1 迦楼罗→P2 伊弗利特→P3 泰坦全量差分、P4 拉哈布雷亚+究极神兵+三神技+三蛮神轮盘分支、冷激活+`Director 0x40000005u/0x40000011u` 重开与 P5 击杀收尾）。
  - 受影响共享消费者 `--no-build --filter=ChaoticCloudOfDarkness`（`task-38584`）→ exit `0`，`PASS: 4 regression scenarios`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project ../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=UwU,Ch01CloudOfDarkness`（`task-38606`）→ exit `0`（`PASS production UwU`、`PASS production Ch01CloudOfDarkness` 等全部通过）。
  - `--scripts-only --no-build`（`task-38606`，日志 `.tmp/stormblood-ultimate-uwu-20261206/scripts-only.log`）→ 独立编译通过 `573` 个内置脚本（含 `Presets\Raids\Entries\UltimaWeaponUltimate.cs`）与目录/设置校验（共 `1031` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayRegression.cs:1067` `RunFaded` `Sequence contains more than one element` 中止，exit `-532462766`）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
