# Chaotic Cloud of Darkness（Batch 42）原生迁移规格

## 批次范围

本批次完成 `Dawntrail/Chaotic` 唯一 BossModule 源类型的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，登记后正式进度由 `1089 verified / 124 pending / 1 review` 推进至 `1090 verified / 123 pending / 1 review`，另 `45 excluded`，`Chaotic` 待迁清零）：

1. **`BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness.Ch01CloudOfDarkness`**
   - 入口：`Presets/Raids/Entries/CloudOfDarknessChaotic.cs`（`masterplayer.raid.ch01-cloud-of-darkness`，CFC `1010`，Territory `1241`，BNpcName `13624`「暗黑之云」，Primary OID `0x461E`，已在 `src/Scripting/ScriptManager.cs` 默认启用）
   - 原生实现：`Presets/Raids/DawntrailChaotic/DawntrailChaoticCatalog.cs`、`Presets/Raids/DawntrailChaotic/BozjaDelubrumTimeline.DawntrailChaotic.cs`、`Presets/Raids/DawntrailChaotic/BozjaEncounter.ChaoticCloudOfDarkness.cs` 及 `Presets/Foray/Bozja/` 共享门面（`UsesRawNpcClock`、`ActiveRules` 相位过滤 `dtChActiveRules`、24 槽团队视图与 `BozjaScript` 前景绘制接入）
   - 关键对齐：
     - Lumina 客户端核表确认 CFC `1010` / Territory `1241` / BNpcName `13624`、实际消费 AID `ExtraCastTime` 与双阶段场地边界逐点网格一致。
     - 36 个实际激活组件完整对齐：`BozjaDelubrumTimeline.DawntrailChaotic.cs` 为 `ComponentCondition`/`Condition` 补充 `overdue: true`、`DtChCastEnd` 使用 `overdue: false` + `BossCastEnd`、补齐 `FloodOfDarknessAdds` 超时与 `0x31001u`/`0x700000u` 尾哨兵防止 `while (index + 1 < steps.Count)` 跳过末步；`Load` 跳过旧循环、`Total(ReplayCast)` 叠加 `ExtraCastTime`、`DawntrailChaoticCatalog` 补齐 10 项读条起始 AID。
     - 对齐 `Flare`/`UnholyDarkness` `OnEventCast` 仅在激活集合非空时累计结束计数及死亡清理、`Ch01AllAllianceLiving`/`Ch01AllAlliancePlayers` 全 0..23 槽与 `List.Sort` 距离排序、`GhastlyCross`/`GhastlyDonut`/`Phaser`/`Excruciate` 效果事件计数、`ActivePivot` 无序列效果计数、`Phase2InnerCells` 抑制通用 GTFO、`EvilSeedVoidzone` `Obstacle: true`、`FloodOfDarknessAdd` 固定 `"Interrupt!"` 提示，并将前景/重点玩家桥接方法设为 `internal` 以匹配 `BozjaScript`。

## 验证摘要

- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=ChaoticCloudOfDarkness`（`task-37866`）→ exit `0`，`PASS: 4 regression scenarios`（Lumina/CFC/BNpcName/ExtraCastTime/场地网格、Fork1 Subphase2 36 组件与 ThirdArt/RazingVolley/Phaser/Excruciate/GhastlyGloom 全对齐、Fork2 RapidSequence 24 槽野蛮冲锋对齐、冷激活与团灭/死亡收尾）。
- **生产 CI 构建**：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-37866`）→ exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `90ef1f1e5df36c6ee5741bfaff92695502713f25c36e689767ce549d0c8d1b5d`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `--native-replay=Ch01CloudOfDarkness,EndwalkerQuest,M12SLindwurm`（`task-37866`）→ exit `0`（`PASS production Ch01CloudOfDarkness`、`PASS production EndwalkerQuest`、`PASS native M12SLindwurm ...` 等全部通过）。
  - `--scripts-only --no-build`（`task-37896`，日志 `.tmp/chaotic-cloud-of-darkness-20261206/scripts-only.log`）→ 独立编译通过 `572` 个内置脚本（含本批 `CloudOfDarknessChaotic.cs`）与目录/设置校验（共 `1030` 条 `^PASS ` 后在既有无关 Territory 932 `NativeDungeonReplayRegression.cs:1067` `RunFaded` `Sequence contains more than one element` 中止）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
