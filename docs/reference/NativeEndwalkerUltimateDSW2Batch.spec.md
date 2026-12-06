# Endwalker Ultimate DSW2（Batch 47）原生迁移规格

## 批次范围

本批次完成 `Endwalker/Ultimate` 绝境收尾源类型 **`BossMod.Endwalker.Ultimate.DSW2.DSW2`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，31 个上游文件 / 7 阶段，登记后正式进度由 `1094 verified / 119 pending / 1 review` 推进至 `1095 verified / 118 pending / 1 review`，另 `45 excluded`，`Endwalker/Ultimate` 完结，`Ultimate` 待迁由 `4` 降为 `3`）：

1. **`BossMod.Endwalker.Ultimate.DSW2.DSW2`**
   - 入口：`Presets/Raids/Entries/DragonsongsRepriseUltimate.cs`（`masterplayer.raid.dsw`，CFC `788`「幻想龙诗绝境战」，Territory `968` `'r1fz'`，`BNpcName 11319`「龙威骑神托尔丹」，Primary OID `0x313C` `BossP2`，已在 `src/Scripting/ScriptManager.cs:478` 默认启用）。
   - 同域协同：`DragonsongsRepriseUltimate`（`BozjaScript(968)`）现在同时通过 `BozjaCatalog.Owns` 接管门神 `DSW1`（`0x3139u`）与本体 `DSW2`（`0x313Cu`）。
   - 原生实现：`Presets/Raids/EndwalkerUltimate/EndwalkerUltimateCatalog.cs`、`Presets/Raids/EndwalkerUltimate/BozjaDelubrumTimeline.EndwalkerUltimate.cs`、`Presets/Raids/EndwalkerUltimate/BozjaEncounter.DSW2.cs`、`Presets/Raids/EndwalkerUltimate/BozjaEncounter.DSW1.cs`、`Presets/Raids/EndwalkerUltimate/BozjaEncounter.TOP.cs` 以及 `Presets/Foray/Bozja/` / `Presets/Raids/StormbloodUltimate/` 共享事件、时间轴与输出桥接。
   - 关键对齐：
     - CN sqpack 客户端核表确认 `CFC 788` ↔ Territory `968`「幻想龙诗绝境战」、`BNpcName 11319`「龙威骑神托尔丹」、220 项 `DSW2` `AID` 全量存在（`Missing = 0`）及 34 项非零 `ExtraCastTime100ms`（`EndwalkerUltimateCatalog.Dsw2ExtraCastTime`），并验证 P2/P4i/P5/P7 R21 48 边形圆形场地与 P3/P4/P6 `Square(22f)` 场地网格对齐。
     - 7 阶段全机制与时间轴对齐：移除 `Dsw2Visible` / `Dsw2Navigation` 对 `BozjaRuleKind.Aoe` 的重复发射（由 `BozjaEncounter.Output.cs` 统一处理）、为 `P3Geirskogul` / `P5WrathOfTheHeavensEmptyDimension` 等 `Artillery` 规则补充 `ShapeOverride` 与 `rule.Actions` 门控、对齐 `P2StrengthOfTheWard2Voidzones` 顺序（`SpreadStack` → `Voidzones` → `Charges`）、`P4Intermission` 倒带失败检测（`BossP2` 死亡并在进入 P4i 前销毁）、`P5WrathOfTheHeavens`（`SpiralPierce` `Now` 与 `"Tankbuster"`、`AscalonsMercyRevealed` `default` 与 `"Raidwide"`、`Twister` 保留数量清零与 `CauterizeBait` `exit:` 退出）、`P6`（`HallowedPlume1/2` Actions 与 `AkhAfah` `default` 激活）、`P7`（`MornAfahsEdge`/`AkhMornsEdge` `default` 塔激活）以及 P2→P7 状态复位与跨帧切换。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/endwalker-ultimate-dsw2-20261206/build01.log`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `2D4D94B5F48E0D7962A945F25E1BD2215473E2553C99ECE50306A197DCA48194`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=EndwalkerUltimateDSW2`（`.tmp/endwalker-ultimate-dsw2-20261206/reg19.log`）→ exit `0`，`PASS: 4 regression scenarios`。
  - 受影响共享消费者 `--no-build`：`--filter=EndwalkerUltimateDSW1`（`4/4`）、`--filter=EndwalkerUltimateTOP`（`4/4`）、`--filter=StormbloodUltimate`（`8/8`）→ 全部 exit `0`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=Dsw2,Dsw1,Top`（`.tmp/endwalker-ultimate-dsw2-20261206/smoke01.log`）→ exit `0`（`PASS production Top`、`PASS production Dsw1`、`PASS production Dsw2`）。
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" --no-build -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --scripts-only`（`.tmp/endwalker-ultimate-dsw2-20261206/scripts01.log`）→ 独立编译通过 `576` 个内置脚本（含 `Presets\Raids\Entries\DragonsongsRepriseUltimate.cs`）与目录/设置校验（共 `1034` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayFaded.cs:45` `RunFaded` `Sequence contains more than one element` 中止，exit `-532462766`）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
