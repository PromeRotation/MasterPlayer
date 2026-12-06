# Endwalker Ultimate DSW1（Batch 46）原生迁移规格

## 批次范围

本批次完成 `Endwalker/Ultimate` 绝境本源类型 **`BossMod.Endwalker.Ultimate.DSW1.DSW1`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，9 个上游文件 / 2 阶段 / 15 个组件，登记后正式进度由 `1093 verified / 120 pending / 1 review` 推进至 `1094 verified / 119 pending / 1 review`，另 `45 excluded`，`Ultimate` 待迁由 `5` 降为 `4`）：

1. **`BossMod.Endwalker.Ultimate.DSW1.DSW1`**
   - 入口：`Presets/Raids/Entries/DragonsongsRepriseUltimate.cs`（`masterplayer.raid.dsw`，CFC `788`「幻想龙诗绝境战」，Territory `968` `'r1fz'`，`BNpcName 11319`「龙威骑神托尔丹」，Primary OID `0x3139` `SerAdelphel`，已在 `src/Scripting/ScriptManager.cs:478` 默认启用）。
   - 同域隔离：`BozjaScript(968, "DSW1")` 仅通过 `BozjaCatalog.Owns(968u, 0x3139u)` 接管门神 `DSW1`，同域 `DSW2`（`0x313Cu`）保留在 `BMR` 桥接直至后续批次。
   - 原生实现：`Presets/Raids/EndwalkerUltimate/EndwalkerUltimateCatalog.cs`、`Presets/Raids/EndwalkerUltimate/BozjaDelubrumTimeline.EndwalkerUltimate.cs`、`Presets/Raids/EndwalkerUltimate/BozjaEncounter.DSW1.cs` 以及 `Presets/Foray/Bozja/` / `Presets/Raids/StormbloodUltimate/` 共享事件、时间轴与输出桥接。
   - 关键对齐：
     - CN sqpack 客户端核表确认 `CFC 788` ↔ Territory `968`「幻想龙诗绝境战」、`BNpcName 11319`「龙威骑神托尔丹」、35 项 `DSW1` `AID` 全量存在性及 `ExtraCastTime100ms`（`25302u=1.0f`、`25310u=0.5f`，其余为 `0f`），并验证 `44×44` 方形场地（`ArenaBoundsSquare(22f)` 中心 `(100,100)`）网格对齐。
     - 阶段 `0`（`Main`：`ActorKilled(Adelphel) && ActorKilled(Grinnaux)`）与阶段 `1`（`Pure Heart`：`ActorKilled(Charibert)`）状态机与时间轴全量对齐：修复 `HoliestOfHoly` / `Heavensblaze` `SbUltCast` 在 `CastEnd` 进入时激活以匹配 `ActorCast`；保留 `HoliestHallowing` 最少 `4.0s` 自定义状态等待与 `"Interrupt!"` 全局提示；对齐 `HolyShieldBash` 坦克过滤/`"Avoid baiting!"`/死刑预伤、`HolyBladedance` 扇形引导、`Heavensblaze` 禁用 `HolyShieldBash` 目标且匹配 `CastStackSpread` 零预测伤害、`HyperdimensionalSlash` 独立 X/Z 夹紧 `[-22, 22]` 撕裂投影/安全风险圈/激光直线及 `SbExConeCheck` 锥形判定、`ShiningBladeKnockback`（16 码击退/撕裂 AOE/撞墙撞裂纹远离 Boss 提示）、`ShiningBladeFlares`（`0x1E43`+`25294u` 11 球序列显示前 7 个与 `"GTFO from explosion!"`）、`ShiningBladeExecution`（半径 5 圈与分担互斥提示）、`HeavensflameKnockback`（图标 281–284/断线清除/防击退免疫提示与 `SimpleKnockbacks.CalculateMovements` 判定）及 `PureOfHeart`（`PureOfHeartBrightwing` 最近 2 人、死刑禁选累加、`PureOfHeartSkyblindBait` 与 `PureOfHeartSkyblind`）。
     - 在 `tests/BozjaRegression.Cll3.cs` 补充 `Native.IsStormbloodUltimate` 击退位移分发，以差分核验 `SimpleKnockbacks`（`ShiningBladeKnockback`、`HeavensflameKnockback`）。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/endwalker-ultimate-dsw1-20261206/build01.log`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `E655891704ACD105EC5DB422B8302EB2990730F9B627B16FDA84E99F318AFB44`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=EndwalkerUltimateDSW1`（`.tmp/endwalker-ultimate-dsw1-20261206/reg07.log`）→ exit `0`，`PASS: 4 regression scenarios`。
  - 受影响共享消费者 `--no-build`：`--filter=EndwalkerUltimateTOP`（`reg-top.log`）、`--filter=StormbloodUltimateUCOB`（`reg-ucob.log`）、`--filter=StormbloodUltimateUWU`（`reg-uwu.log`）→ 全部 exit `0`，各自 `PASS: 4 regression scenarios`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=Dsw1,Top`（`.tmp/endwalker-ultimate-dsw1-20261206/replay03.log`）→ exit `0`（`PASS production Top`、`PASS production Dsw1`）。
  - `dotnet run --no-build --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --scripts-only`（`.tmp/endwalker-ultimate-dsw1-20261206/scripts01.log`）→ 独立编译通过 `576` 个内置脚本（含 `Presets\Raids\Entries\DragonsongsRepriseUltimate.cs`）与目录/设置校验（共 `1034` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayRegression.cs:1067` `RunFaded` `Sequence contains more than one element` 中止，exit `-532462766`）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
