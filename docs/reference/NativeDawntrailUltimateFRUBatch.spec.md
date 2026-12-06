# Dawntrail Ultimate FRU（Batch 49）原生迁移规格

## 批次范围

本批次完成 `Dawntrail/Ultimate` 核心绝境源类型 **`BossMod.Dawntrail.Ultimate.FRU.FRU`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，30 个上游文件 / 4 阶段，登记后正式进度由 `1096 verified / 117 pending / 1 review` 推进至 `1097 verified / 116 pending / 1 review`，另 `45 excluded`，`Ultimate` 待迁由 `2` 降为 `1`）：

1. **`BossMod.Dawntrail.Ultimate.FRU.FRU`**
   - 入口：`Presets/Raids/Entries/FuturesRewrittenUltimate.cs`（`masterplayer.raid.fru`，CFC `1006`「光暗未来绝境战」，Territory `1238`，`BNpcName 9707`「绝命战士」，Primary OID `0x459B` `BossP1`，已在 `src/Scripting/ScriptManager.cs` 默认启用）。
   - 原生实现：`Presets/Raids/DawntrailUltimate/DawntrailUltimateCatalog.cs`、`Presets/Raids/DawntrailUltimate/BozjaDelubrumTimeline.DawntrailUltimate.cs`、`Presets/Raids/DawntrailUltimate/BozjaEncounter.FRU.cs`、`Presets/Raids/DawntrailUltimate/BozjaEncounter.FRUP12.cs`、`Presets/Raids/DawntrailUltimate/BozjaEncounter.FRUP345.cs`，以及 `Presets/Foray/Bozja/BozjaEncounter.Wind.cs` 和 `Presets/Raids/StormbloodUltimate/BozjaEncounter.UWU.cs` 中的 `rotationInt` 透传与规则过滤连线回放。
   - 关键对齐：
     - CN sqpack 客户端核表确认 `CFC 1006` ↔ Territory `1238`「光暗未来绝境战」、`BNpcName 9707`「绝命战士」、全量 `AID` `ExtraCastTime100ms` 对齐（`DawntrailUltimateCatalog.FruExtraCastTime`），以及 R20 64 边形圆形 / `FRUIntermissionArena` 圆孔环形场地网格对齐。
     - P1 & P2：`ObserveFruP12Effect` `rotationInt` 解码 `40145u`（`P1CyclonicBreakCone`）、`P1CyclonicBreakAIDodgeSpreadStack` Boss 中心扇形弧线与 `P1UtopianSkySpreadStack` 1.5s 伤害延时/`P1UtopianSkyAIInitial` 时钟/`BlastingZone` 激活清理、`P1FallOfFaith` 4 连线检查、`P2QuadrupleSlap` 无预伤/`OnCastStarted` 目标规则、`P2DiamondDustHouseOfLight` `40202u`/`40203u` 与 4 轮不稳定选择排序、`ObserveFruTether(onlyRule)` 规则限定初始化、`FruP12Damage` 对齐上游 `AddAIHints`（移除非 AIHints 分支）以及 `CachePhaseActors()` 阶段切换即时缓存。
     - P3–P5：`P3UltimateRelativity` `FruRelInitAssignments`/`AssignedDir`/`FruRelSafeSpot` 与 `FruPrecisePositionSdf`（对齐 `SDPrecisePosition`）、`ObserveFruP345Effect(40235u/40292u)` 修复 unreachable 分支并透传 `rotationInt`、`P3BlackHalo` 0s 附加延时的 `FruBlackHaloCone` 文本提示与 `40290u` `OnEventCast` 计数、`FruP345Damage` 严格对齐 `AddAIHints`、`P5FulgentBlade` `MaxShownExplosions=1` + `Colors.AOE` + `SbExQuantized(l.Next)` 与 `WDir.Cross` / `WDir.Normalized()`(`1f / len`) / `Intersect.RayLine` 浮点精度对齐，以及 `P2Intermission KeepOnPhaseChange` 跨 P2→P34 存活与 `0x40000005u` 复位。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/dawntrail-ultimate-fru-20261206/build55.log`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `34766DB852FFDB5CF923B44D507CA51293FE4BB37088DDA38C52796939FFF878`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=DawntrailUltimateFRU`（`.tmp/dawntrail-ultimate-fru-20261206/reg55.log`）→ exit `0`，`PASS: 4 regression scenarios`（Lumina 核表/网格、P1–P2、P3–P5、冷激活/KeepOnPhaseChange/复位）。
  - 受影响共享消费者 `--no-build`：`--filter=ShadowbringersUltimateTEA`（`4/4`，`reg55-tea.log`）、`--filter=EndwalkerUltimateDSW2`（`4/4`，`reg55-dsw2.log`）、`--filter=StormbloodUltimate`（`8/8`，`reg55-uwu.log`）→ 全部 exit `0`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=Fru,Tea`（`.tmp/dawntrail-ultimate-fru-20261206/smoke-fru7.log`）→ exit `0`（`PASS production Tea`、`PASS production Fru`）。
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" --no-build -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --scripts-only`（`.tmp/dawntrail-ultimate-fru-20261206/smoke-scripts.log`）→ 独立编译通过 `578` 个内置脚本（含 `Presets/Raids/Entries/FuturesRewrittenUltimate.cs`）与目录/设置校验（共 `1036` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayRegression.cs:1067` `RunFaded` 中止）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
