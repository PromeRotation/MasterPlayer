# 黄金黎明普通 Raid 收尾家族迁移规格（`BlackCatNormal` / `TyrantNormal` / `LindwurmNormal`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` / `UniformStackSpread` 基础设施上连续完成剩余全部 3 个 Dawntrail 普通难度 8 人 Raid（共 69 个 BMR 组件），并经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证；至此 `Raid` 类别 `bmr_pending` 归零。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | 副本名 / 主目标 (`BNpcName`) | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Raid.M01NBlackCat.M01NBlackCat` | `Presets/Raids/Entries/BlackCatNormal.cs` | `1225` | `985` | 阿卡狄亚登天斗技场 轻量级1 / 黑猫 (`12686`) | `0x429C` | 14 |
| `BossMod.Modules.Dawntrail.Raid.M11NTheTyrant.M11NTheTyrant` | `Presets/Raids/Entries/TyrantNormal.cs` | `1324` | `1072` | 阿卡狄亚登天斗技场 重量级3 / 霸王 (`14305`) | `0x4AE8` | 37 |
| `BossMod.Dawntrail.Raid.M12NLindwurm.M12NLindwurm` | `Presets/Raids/Entries/LindwurmNormal.cs` | `1326` | `1074` | 阿卡狄亚登天斗技场 重量级4 / 林德布鲁姆 (`14378`) | `0x4AF7` | 18 |

## 2. 关键机制与源差异处理

1. **`M01NBlackCat` (`BlackCatNormal`, 14 组件)**：
   - 客户端 `Action.ExtraCastTime100ms` 非零项（64 个动作核表）：`37661`（冲击波）=`10`（`1.0s`）、`37692`（重爪爆发）=`10`（`1.0s`），其余均为 `0`。
   - `BlackCatNormalArena` 基于 `ClipperPolygon` 精确建模 16 块地板砖的损坏/碎裂/修复状态；`ClipperPolygon.Contains` 增加外环/孔洞边 `1e-5f` 边缘容差，与 `PolygonBoundaryIndex2D.Contains` 对齐。
   - `Mouser` 与 `PredaceousPounce` 对齐源 `ActiveAOEs` 原地写回 `Colors.Danger` 的粘性语义（由 `List<(BozjaCast Cast, bool Danger)>` 保留历史着色）。
   - `ElevateAndEviscerate` 对齐 `Module.CastFinishAt(spell, 3.6d)` 含 `0.3s` 缓冲窗口及 `Tether(267/268)` 击退投影；`Shockwave` 仅在首个 `MapEffect` 构建自定义场地后参与（规避源 `Shockwave.polygon` 为空时合成回放抛 `NullReferenceException`）。
   - 完整实现 `OneTwoPaw`、`BlackCatCrossing`（含状态 `2056` / `2193` + `0x429E` 跳跃辅助体）、`BiscuitMaker`、`Clawful`、`GrimalkinGale` 与 `Overshadow`。

2. **`M11NTheTyrant` (`TyrantNormal`, 37 组件)**：
   - 客户端 `Action.ExtraCastTime100ms` 非零项（46 个动作核表）：`46016`=`10`、`46033`=`7`、`46043`=`20`、`46053`=`10`、`46056`=`20`、`46065`=`95`、`46069`=`95`、`46079`=`10`。
   - 共用 `UniformStackSpread`（`BozjaEncounter.Stacks.cs`）：对齐源 `ExtraAISpreadThreshold = 1`（禁区半径 `+1` 码）、量化圆心、非点名队友避让圆、`"GTFO from spreads!"`、`MinStackSize = 2`、分摊 `JoinRadius = radius * 0.5f`，以及源 `StackSpread.cs:459` `if (stackMask != mask)` quirk（无禁分摊角色时不发射 `PredictedDamage` 且分摊/分散不发 `GlobalHints`）。
   - `RawSteelTankBuster` / `GreatWallOfFire` 显式守卫 `TyrantTankMask() != 0` 再输出 `PredictedDamage`（匹配 `SharedTankbuster.cs:92`）；`ForegoneFatality`（`356` 连线）匹配 `Tethers.cs:79`，仅在还存在其他玩家连线时为持线坦克输出 `"GTFO from raid!"`。
   - `VoidStardust` 计数 `tyrantVoidNumCasts >= 16` 在 `ActionEffect` `switch` 外清除匹配目标（对齐 `M11NTheTyrant.cs:70`）。
   - `FlatlinerKnockUp`（`47759`）对齐源 `SimpleKnockbacks(..., 15, ignoreImmunes: true)`：`ignoreImmunes = true`、`stopAtWall = false`（固定 15 码不沿墙截断）；`ExplosionTower`（`46061`）塔激活时间为 `default` 且 `ExplosionKnockUp` 受 `WindImmune(viewer, tower.Activation)`（`3054`/`160`/`1209`）门控，**不新增**任何 `Arm's Length` / `Surecast` 自动执行。
   - 完整实现 `DoubleTyrannhilation` / `HiddenTyrannhilation` 彗星（`0x4AE9`）视线遮蔽、64 槽位群体与 `CrownOfArcadia` / `Flatliner`（52×40）/ `ArcadionAvalanche` 场地切换及 `HeartbreakKick` 塔组。

3. **`M12NLindwurm` (`LindwurmNormal`, 18 组件)**：
   - 客户端 `Action.ExtraCastTime100ms` 非零项（43 个动作核表）：`46181`=`60`、`46182`=`60`、`46183`=`10`、`46184`=`10`、`46185`=`107`、`46204`=`10`、`46226`=`10`、`47549`=`21`、`47552`=`21`。
   - `ArenaChanges` 使用 `LindwurmNormalArena` 建模 `0x00020001` / `0x02000100` 棋盘残片、`0x00200010` / `0x08000400` 桥接矩形、`46202` `GrandEntrance` 六边形孔洞与 `CruelCoil`（`0x02..0x09` `DonutSegmentContour`）。
   - `GrandEntrance` 与 `MindlessFlesh`（`GroupedFinish: true, MaxCasts: 2, ExpectedNumCasters: 2`，不设置 `MaxDangerColor`）对齐源 `SimpleAOEGroups` 构造参数与默认颜色 `0`；`MindlessFleshBig` 使用 `RiskyWithSecondsLeft: 9`。
   - `FleshTele`（状态 `4747` / `4748`）通过 `LindwurmNormalArena.ForbiddenDirections` 与 `Burst`（`0x1EBF29` `EAnim 0x00100020` 量化圆心）输出精确禁止方向（对齐 `PolygonBoundaryIndex2D.Eps = 1e-7f`；无头测试中因源 `Arena.Bounds.ShapeSimplified` 依赖 `MiniArena.Begin` 写入 `ScreenHalfSize = 150f`，`LindwurmFleshAndGrotesquerie` 为源 Oracle 显式设置 `ScreenHalfSize = 150f` 以还原实机渲染多边形）；同时新增 `LindwurmProjectedMarker` 修复实际 DLL 专项中发现的 `40×30` 南北墙/碎砖边缘击退落点三角投影丢失问题。
   - 完整实现 `DirectedGrotesquerie`（状态 `2056` `0x408..0x40B` + 图标 `354`）、`BurstingGrotesquerie`（`139` + 状态 `4749` 清除）、`SharedGrotesquerie`（`93`）、`VisceralBurst`（`344`）与 `VenomousScourge`（`376`）。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-normal-raids-final-20261204/client-query/ClientQuery.csproj` → `.tmp/dt-normal-raids-final-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`）：
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="BlackCatNormal"` → `.tmp/dt-normal-raids-final-20261204/model-blackcat.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="TyrantNormal"` → `.tmp/dt-normal-raids-final-20261204/model-tyrant.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="LindwurmNormal"` → `.tmp/dt-normal-raids-final-20261204/model-lindwurm.log` 退出 `0`，`PASS: 3 regression scenarios`。
- 生产构建：`dotnet build C:\Users\xiaos\Documents\GitHub\MasterPlayer\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-normal-raids-final-20261204/build02.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`3D99C2A7F7991CB8823029770097AE0FC7D39E2B198E3BB90D28118D4AADF135`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtNormalRaidsFinal.cs`）：
  - `--native-replay=BlackCatNormal,TyrantNormal,LindwurmNormal` → `.tmp/dt-normal-raids-final-20261204/replay-dt-normal-raids-final.log` 退出 `0`，显式输出 `PASS production BlackCatNormal`、`PASS production TyrantNormal`、`PASS production LindwurmNormal`。
  - `--scripts-only` → `.tmp/dt-normal-raids-final-20261204/scripts-only.log` 全部 `473` 个内置入口输出 `PASS independent script compilation`（后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
