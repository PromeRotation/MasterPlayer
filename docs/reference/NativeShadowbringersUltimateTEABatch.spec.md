# Shadowbringers Ultimate TEA（Batch 48）原生迁移规格

## 批次范围

本批次完成 `Shadowbringers/Ultimate` 唯一绝境源类型 **`BossMod.Shadowbringers.Ultimate.TEA.TEA`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，37 个上游文件 / 4 阶段，登记后正式进度由 `1095 verified / 118 pending / 1 review` 推进至 `1096 verified / 117 pending / 1 review`，另 `45 excluded`，`Shadowbringers/Ultimate` 完结，`Ultimate` 待迁由 `3` 降为 `2`）：

1. **`BossMod.Shadowbringers.Ultimate.TEA.TEA`**
   - 入口：`Presets/Raids/Entries/EpicOfAlexanderUltimate.cs`（`masterplayer.raid.tea`，CFC `694`「亚历山大绝境战」，Territory `887`，`BNpcName 9042`「完美亚历山大」，Primary OID `0x2C47` `BossP1`，已在 `src/Scripting/ScriptManager.cs:478` 默认启用）。
   - 原生实现：`Presets/Raids/ShadowbringersUltimate/ShadowbringersUltimateCatalog.cs`、`Presets/Raids/ShadowbringersUltimate/BozjaDelubrumTimeline.ShadowbringersUltimate.cs`、`Presets/Raids/ShadowbringersUltimate/BozjaEncounter.TEA.cs` 以及 `Presets/Foray/Bozja/` / `Presets/Raids/StormbloodUltimate/` / `Presets/Raids/EndwalkerUltimate/` 共享事件、时间轴、状态模式与输出桥接。
   - 可选 `LayoutId` 回放管线：`src/Replay/ReplayWorldState.cs`（`uint? LayoutId = null`）、`src/Replay/ReplayWorldCapture.cs`（采自 `native->LayoutId`）、`Presets/Foray/Bozja/BozjaActor.cs`（`CreationLayoutId`）与 `src/Mechanics/Host/ReplayFeedAdapter.cs`（传入 `actor.LayoutId ?? 0u`），用于 P4 `TemporalPrison` 对 `0x1EADD0`（`OID.ArenaFeatures`）布局识别（`0x7C86C6u`..`0x7C86CDu`）。
   - 关键对齐：
     - CN sqpack 客户端核表确认 `CFC 694` ↔ Territory `887`「亚历山大绝境战」、`BNpcName 9042`「完美亚历山大」、163 项 `TEA` `AID` 全量 `ExtraCastTime100ms == 0`（`ShadowbringersUltimateCatalog.TeaExtraCastTime`），以及 R20 48 边形圆形场地（`TEACenter = (100, 0, 100)`）网格对齐。
     - 4 阶段全机制与时间轴对齐：
       - P1：`P1FluidSwing`/`P1FluidStrike`、`P1Cascade`（`Obstacle: true`）、`P1Embolus`（`TeaEmbolusCapsule4/8/16/24` 时序与 `Circle(1f)` 障碍）、`P1ProteanWaveLiquid` / `P1ProteanWaveLiquidInvisFixed` / `P1ProteanWaveLiquidInvisBaited` / `P1ProteanWaveTornado*`、`P1JagdDolls`（`PartyRolesConfig` 默认未分配不设私自预设）、`P1Drainage`、`P1HandOfPain`/`P1HandOfPartingPrayer`、`P1Throttle`（仅提示不自动插净化）。
       - P2：`P2IntermissionLimitCut`（与 `P3WormholeLimitCut` 对齐不发射禁用区与自动防击退）、`P2IntermissionHawkBlaster`、`P2Nisi` 与 `P2CompressedWaterLightning`（独立条件块避免覆盖 2142u/2143u）、`P2Drainage`（`Obstacle: true`）、`P2EarthMissileBaited` 与 `P2EarthMissileIce`（`VoidzoneAtCastTarget` 三态：读条目标位置 + `ActionEffect` `18510u`/`18511u` 未量化预判 + 实体 `SbExQuantized` 圈，先 Small `0x1E958Du` 后 Large `0x1E958Eu`）、`P2Enumeration`、`P2HiddenMinefield`、`P2Flarethrower`、`P2PropellerWind`（`BozjaMeteorGeometry` `sourceIndexedDistance: true` 对齐 `AOEShapeCustom` 5 码网格距离）、`P2DoubleRocketPunch`、`P2SuperJump`（由 `TeaBruteJustice()` 实时更新诱饵，不等待 `18505u` 读条）。
       - P3 & P4：`P3TemporalStasis`（`TeaTemporalStasisBaits` BJ 2 近 + CC 3 近补齐导航与 `AggravatedAssault` 提示屏蔽）、`P3ChasteningHeat`（`"Tankbuster cleave"` 全局提示）、`P3Inception1/2/3/4`、`P3Wormhole`、`P4FinalWordStillnessMotion` & `P4FateCalibrationAlphaStillnessMotion`（`TeaSpecialMode` `"Freezing"`/`"Pyretic"` 接入 `StormbloodUltimateSpecialMode` 与 `1000d` 提示前瞻窗）、`P4OrdainedCapitalPunishment`（共享死刑对非坦散开禁区与坦克预期伤害）、`P4OrdainedPunishment`（诱饵与全局提示）、`P4AlmightyJudgment`（每条 AOE 持久化 `Danger` 标志对齐 `8/9/16/17` 规则）、`P4TemporalPrison`（`LayoutId` + `DtSavTower` 提示/导航/伤害）以及 `BozjaEncounter.Output.cs` 对应 `IsTEA` 通用 `"GTFO from aoe!"` 压制与 Phase 0→1→2→3 切换和重置。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/shadowbringers-ultimate-tea-20261206/build01.log`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `A359792682BC6C91E7FAA0B8C62172866B0196C8EB74908378AF6BA7413DEB50`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=ShadowbringersUltimateTEA`（`.tmp/shadowbringers-ultimate-tea-20261206/reg32.log`）→ exit `0`，`PASS: 4 regression scenarios`。
  - 受影响共享消费者 `--no-build`：`--filter=EndwalkerUltimateDSW2`（`4/4`）、`--filter=EndwalkerUltimateDSW1`（`4/4`）、`--filter=EndwalkerUltimateTOP`（`4/4`）、`--filter=StormbloodUltimate`（`8/8`）→ 全部 exit `0`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=Tea,Dsw2`（`.tmp/shadowbringers-ultimate-tea-20261206/smoke01.log`）→ exit `0`（`PASS production Tea`、`PASS production Dsw2`）。
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" --no-build -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --scripts-only`（`.tmp/shadowbringers-ultimate-tea-20261206/scripts01.log`）→ 独立编译通过 `577` 个内置脚本（含 `Presets\Raids\Entries\EpicOfAlexanderUltimate.cs`）与目录/设置校验（共 `1035` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayFaded.cs:45` `RunFaded` 中止）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
