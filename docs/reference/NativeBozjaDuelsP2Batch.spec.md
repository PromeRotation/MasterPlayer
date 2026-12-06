# 博兹雅与扎杜诺尔单挑 P2 家族迁移规格（`Duel1Gabriel` / `Duel4Dabog` / `Duel5Menenius`）

本批次复用并扩展 `Presets/Foray/Bozja/` 与 `Presets/Alliance/Jeuno/JeunoGeometry.cs`（`JeunoInvertedRectTemplate`），完成博兹雅南部战线（`CFC 735` / `Territory 920`）与扎杜诺尔高原（`CFC 778` / `Territory 975`）其余三场 1v1 决斗（`Gabriel`、`Duel4Dabog`、`Duel5Menenius`）共 34 个实际激活组件的原生状态机与机制迁移（全 6 场苍穹/红莲之博兹雅单挑 100% 完成）。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `DynamicEvent` | `BNpcName` | `PrimaryOid` | 成熟度 | 实际激活组件 |
|---|---|---|---|---|---|---|---|---|
| `BossMod.Shadowbringers.Foray.Duel.Duel1Gabriel.Gabriel` | `Presets/Foray/Entries/BozjaSouth.cs` | `920` | `735` | `4`（新型飞行型魔导装甲——加百列） | — | `0x2DB7` | `Verified` | `11` |
| `BossMod.Shadowbringers.Foray.Duel.Duel4Dabog.Duel4Dabog` | `Presets/Foray/Entries/Zadnor.cs` | `975` | `778` | `19`（惨无人道的强化兵——超级调整兵达波格） | `9958`（超级调整兵 达波格） | `0x3261` | `Verified` | `10` |
| `BossMod.Shadowbringers.Foray.Duel.Duel5Menenius.Duel5Menenius` | `Presets/Foray/Entries/Zadnor.cs` | `975` | `778` | `23`（第四军团军政官——梅内纽斯） | `9695`（梅内纽斯·萨斯·拉那图斯） | `0x31C4` | `Contributed` | `13` |

- 全 78 项关联动作（Gabriel 19、Dabog 29、Menenius 30）在客户端 `Action` 表核实 `ExtraCastTime100ms == 0`；全部 14 项状态 ID（`1269/1253/2357/1707..1709/2549/1293..1296/1257/1072/3629`）经 `Status` 表核实。

## 2. 关键机制、状态机与源对齐说明

1. **共享时间轴与公共层扩展**：
   - 新增 [Duel1GabrielCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel1GabrielCatalog.cs)、[Duel4DabogCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel4DabogCatalog.cs)、[Duel5MeneniusCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel5MeneniusCatalog.cs) 并注册至 [BozjaCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaCatalog.cs)；入口继续复用 [BozjaSouth.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Entries/BozjaSouth.cs) 与 [Zadnor.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Entries/Zadnor.cs)（内置入口数保持 `491`）。
   - 新增 [BozjaDelubrumTimeline.BozjaDuelsP2.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaDelubrumTimeline.BozjaDuelsP2.cs) 与 [BozjaEncounter.BozjaDuelsP2.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaEncounter.BozjaDuelsP2.cs)，精确复制 `GabrielStates`、`Duel4DabogStates`、`Duel5MeneniusStates` 的全状态节点 ID、延迟、激活/退场规则、`Cast`/`Start` 回放与 `"Boss death"` `GetTimeline()` 捕获。
   - [BozjaAoe.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaAoe.cs)、[BozjaScript.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaScript.cs) 新增可选 `bool TrapColor = false`（渲染 `Colors.Trap = 0x80000080`）、`DuelP2Movements`/`DuelP2BaitOutlines`/`DuelP2ChaserLines`/`DuelP2TowerViews`/`DuelDabogRaySafeCircles` 与 `EnhancedMobilityWeakpoint` 眼球弧绘制。
   - `DuelP2Visible` 对 `duelVoidzonePredCast` 与 `DuelVoidzoneActors` 使用负数代际键（`-400000 - caster.BirthOrder` / `-450000 - z.BirthOrder`），避免与正自增 `++serial`（如 `MagitekCannonChase` `bozja/aoe/1`）在 `AoeVisibility` 预览字典产生键覆盖冲突。

2. **`Duel1Gabriel`（11 组件，圆场 `QuantizedDungeonPosition(631, 0, 687)` R15）**：
   - `MagitekCannonVoidzone`（对齐源 `VoidzoneAtCastTarget` 浮点字面量 `0.9f` 精确 ticks + `0x1EB054`）、`MagitekMissile`（`0x2DB8` `Pheromones` 胶囊禁区 + 硬障碍）、`MagitekCannonChase`（`Icon 197` + `20109/20110` 首跳 `MoveDistance = 30f` + `CircleTemplate(13.5f)` 中心禁区）。
   - `DynamicSensoryJammer`（`SID 1269` >3s `Pyretic` 仅 SpecialMode / ≤3s 输出 `"Stop everything!"` 诊断）、`MissileLauncher`、`EnhancedMobility`（`20111` 12 码击退 + 免疫 + 围绕 `Burst` `21480` 落点的 `JeunoInvertedRectTemplate`）、`Burst`（R4 塔 Join）、`EnhancedMobilityWeakpoint`（`SID 1707/1708/1709` 反向弱点眼球与面向弧提示）、`EnhancedMobilityFullyAnalyzedHint`、`InfraredHomingMissileBait`（`SID 1253` + R15 Bait + R13.5 中心避让）与 `InfraredHomingMissile`。

3. **`Duel4Dabog`（10 组件，圆场 `(250, 0, 710)` R20）**：
   - 完整实现并验证全阶段状态机与各阶段切换规则：`LeftArmSlash`、`RightArmCometShort`/`Long`（12/25 码击退 + R5 塔 + `"Soak the tower!"`）、`LeftArmMetalCutterKnockbackShort`/`Long`（5/15 码击退 + 免疫）、`LeftArmMetalCutterAOE`（24253 → 旋转 `MathF.PI` `+5.1s` → 24254 清除）、`RightArmRayNormal`、`RightArmBlasterFragment`/`Boss`、`LeftArmWave`、`RightArmRayVoidzone`（`0.9f` 预测 + `0x1EB1A4`）。
   - **`RightArmRayBuffed` 源对齐细节**：对齐上游 `RightArmRay.cs`（`OnEventCast` 仅递减 `_spheres` 剩余跳数、不主动推进序列，依靠 `Update` 在 `NumCasts` 变更时重算并用 `id + 0x40` `overdue` 退场；同步计算双反旋交点安全圈 `DuelDabogRaySafeCircles`）。

4. **`Duel5Menenius`（13 组件，方场 `(-810, 0, 520)` `40×40` `SquarePull=true`）**：
   - `SpiralScourge`、`CallousCrossfire`、`RuinationCross`、`ReactiveMunition`（`SID 1072` `Pyretic` 独立 `duelStayExpire[64]`）、`SenseWeakness`（严格对齐源 `SenseWeakness.cs:35,44`，读取 `caster.Actor.TargetId` 写入/清除独立 `duelMoveExpire[64]` `Freezing`）、`MagitekImpetus`（`SID 1293..1296/1257/3629` 强行军，`activationLimit = 1f`、`6.6f/s`）、`ProactiveMunition`（`Icon 197` + `rule.Chase.MoveDistance = 6f` 自身导航扩展半径，严格对齐 `GenericChasingAOEs.AddForbiddenZones`）、`GunberdShot`（23884/23883/23886/23885 全局提示 + 10 码 Windslicer 击退）。
   - `BlueHiddenMines`（R3.6 Join 塔 + 原始 SDF / 伤害预测 / `"Soak the mine!"`）、`RedHiddenMines`（`23889` R3.6 `TrapColor` → `23892` 扩为 R8 → `23873` 清除）、`RuinationExaflare`（4 码 × 6 跳）与 `SmallGigaTempest`/`LargeGigaTempest`（`13×10`/`13×35` × 5 跳 × 0.9s）。
   - **独立 Exaflare 发布缓存（`DuelExaChannel`）**：对齐上游三独立 `Exaflare` 组件，隔离 `SmallGigaTempest`、`LargeGigaTempest`、`RuinationExaflare` 的版本与已发布列表，避免他线推进时用新时间戳重刷未变化线。
   - **已知上游源缺陷（严格源码对照并已实测回归）**：上游 [GigaTempest.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/MechanicRuntime/Upstream/Modules/Shadowbringers/Foray/Duel/Duel5Menenius/GigaTempest.cs#L43-L55) 中，`pos.Z == 504f` 分支对可空 `Angle?` 赋值 `default`（等价 `null`，发射 0 个 AOE），`pos.X == -82f` 分支为 `-826f` 的上游笔误。原生 `MeneniusTempestAdvance` 严格保留二者以维持 `Source == Native` 差分等价，并在 `BozjaRegression.BozjaDuelsP2.cs` 中补充正常边（`X == -794f`、`Z == 536f`）及 `Z == 504f` / `X == -82f` 两条上游分支的回归断言。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json`（`.NET SDK 10.0.303`）；根 `global.json` 为 `11.0.100`，未改动。
- Lumina 客户端查询：`.tmp/bozja-duels-p2-20261204/client-query/client-query.csproj` → `.tmp/bozja-duels-p2-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.BozjaDuelsP2.cs`）：
  - `--filter="Duel1Gabriel"` → `.tmp/bozja-duels-p2-20261204/model-duel1.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="Duel4Dabog"` → `.tmp/bozja-duels-p2-20261204/model-duel4.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="Duel5Menenius"` → `.tmp/bozja-duels-p2-20261204/model-duel5.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - 最终源码修正（`DuelExaChannel`、`SenseWeakness`、`ProactiveMunition`、`DuelP2Visible` 负数键）后重跑全 6 场单挑合集 `--filter="Duel"` → `.tmp/bozja-duels-p2-20261204/model-duels-all.log` 退出 `0`，`PASS: 12 regression scenarios`（P1 与 P2 零回归）。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/bozja-duels-p2-20261204/build01.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`74E68C36D416D16174F036803A6EAFD9DF5B9DD4DDE90E3502D8ED14113A053A`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，新增 `NativeDungeonReplayBozjaDuelsP2.cs`）：
  - `--native-replay=Duel1Gabriel,Duel4Dabog,Duel5Menenius,Duel2Lyon,Duel6Lyon` → `.tmp/bozja-duels-p2-20261204/replay.log` 退出 `0`，输出 `PASS production Duel2Lyon`、`PASS production Duel6Lyon`、`PASS production Duel1Gabriel`、`PASS production Duel4Dabog`、`PASS production Duel5Menenius`。
  - `--scripts-only` → `.tmp/bozja-duels-p2-20261204/scripts-only.log` 全部 `491` 个内置入口（含 `BozjaSouth.cs` 与 `Zadnor.cs`）通过 `PASS independent script compilation` 且 9 项 Catalog 检查全部 `PASS`（随后在既有无关 Territory `932` `RunFaded` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与定向验证）；未做实机进本、像素渲染、根 SDK11 构建、提交或部署。
