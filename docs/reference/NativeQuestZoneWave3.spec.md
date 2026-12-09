# Quest Zone Wave 3 原生迁移规格（Batch 20261207-QuestZoneWave3）

## 批次范围

本批次完成剩余全部 3 项不含自动寻路/自动交互/纯自动循环的战斗型 Quest `ZoneModule` 原生迁移、默认启用（`DefaultEnabled = true`）与定向离线验收，正式进度由 `1136 verified / 77 pending / 1 review` 推进至 **`1139 verified / 74 pending / 1 review`**（另 `45 excluded`，`1214` 目标不变）：

| 源类型 | 入口 | CN 核表 | 迁移语义与省略边界 |
|---|---|---|---|
| `BossMod.QuestBattle.Heavensward.MSQ.ASpectacleForTheAges` | `Presets/Quests/Entries/ASpectacleForTheAges.cs` | `CFC 167` ↔ `T533`（四国联合军演） | 在 `DungeonHeavenswardIntro.HeavenswardIntroPriority` 补充 status `350 => 1 / _ => 0` 与 `PendingDead (-1)`，保留 `Active != null` 时 `Tizona (0x1552) => 5` 优先。 |
| `BossMod.QuestBattle.Heavensward.ClassJobQuests.MCH.RiseOfTheMachinists` | `Presets/Quests/Entries/RiseOfTheMachinists.cs` | `CFC 426` ↔ `T489` | `RiseOfTheMachinistsScript` / `RiseOfTheMachinistsPriorityState` 首见锁存泰达尔（`0x1158`），对 `TargetId == tedalId` 赋予优先级 `5`（`PartialOverride = true`），保留逆 `Seek` 与切换/停止复位。 |
| `BossMod.QuestBattle.Endwalker.MSQ.AnUnforeseenBargain` | `Presets/Quests/Entries/AnUnforeseenBargainZone.cs` | `CFC 910` ↔ `T1120`（一块面包的交易），`AID 33042`（心魔，`Cast100ms=60`，`ExtraCastTime100ms=0`） | `AnUnforeseenBargainZoneScript` / `AnUnforeseenBargainGazeRules` 输出 `33042` 45° 背对凝视朝向（`0.75s` 提前窗）、眼睛图标预览与 `"Turn away from gaze!"` 提示；依 PromeRadar 边界省略 `ZeroAI` 自动循环与脱战 `ForcedMovement`，并与 `T1120` 既有 `Furcas` / `Andromalius` 共存。 |

## 验证摘要

- **生产 CI 构建**（`.tmp/quest-zone-wave3/`，SDK `10.0.303`，`$env:FFXIV_SQPACK='C:\Games\最终幻想XIV\game\sqpack'`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，0 新增警告（仅 4 个既有 `Presets/Crucible/` 警告）；`bin/Debug/MasterPlayer.dll` SHA256 `D3E0A8F7EC3A9E51291A534496A8E50477604F89F8F091F6F279A92AB5D04740`。
- **模型差分回归**（`MasterPlayer.RegressionTests.exe`）：
  - `Quest zone Wave 3` (`4/4`)、`Quest zone target Wave 2` (`4/4`)、`HW intro` (`15/15`)、`QuestBossWave2A` (`7/7`) → 全部 PASS，exit `0`。
- **实际 DLL 专项**（`MasterPlayer.ScriptSmoke.exe`）：
  - `--native-replay=QuestZoneWave3,QuestZoneTargetWave2,QuestBossWave2A` → 全部 PASS（含 `ASpectacleForTheAges`、`RiseOfTheMachinists`、`AnUnforeseenBargainZone` 及 Wave 2/2A 联合校验），exit `0`。
  - `--scripts-only` → exit `0`，`618` 个内置独立脚本编译通过、`9` 项 `PASS script catalog:`，共 `3358` 条 `PASS`。
- **审计脚本**：`python tools/bmr_migration_audit.py --generate` 与 `--check` → exit `0`。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **未验证部分**：根 `global.json` 要求的 `.NET SDK 11.0.100` 及游戏实机运行/渲染/执行均**未在游戏实机中验证**。
