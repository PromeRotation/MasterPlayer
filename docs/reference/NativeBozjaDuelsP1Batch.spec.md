# 博兹雅与扎杜诺尔单挑 P1 家族迁移规格（`Duel2Lyon` / `Duel3Sartauvoir` / `Duel6Lyon`）

本批次复用并扩展 `Presets/Foray/Bozja/` 与 `Presets/Alliance/Windurst/WindurstSafeWallGeometry.cs`（仅引用 `WindurstInvertedConeTemplate`），完成博兹雅南部战线（`CFC 735` / `Territory 920`）与扎杜诺尔高原（`CFC 778` / `Territory 975`）三场 `TrivialPhase` 1v1 决斗（`Duel2Lyon`、`Duel3Sartauvoir`、`Duel6Lyon`）共 41 个常驻组件的原生迁移与离线差分/实际 DLL 专项验收。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `DynamicEvent` | `BNpcName` | `PrimaryOid` | 成熟度 | 常驻组件 |
|---|---|---|---|---|---|---|---|---|
| `BossMod.Shadowbringers.Foray.Duel.Duel2Lyon.Duel2Lyon` | `Presets/Foray/Entries/BozjaSouth.cs` | `920` | `735` | `8`（百兽之王——兽王莱昂） | `9409`（兽王 莱昂） | `0x2E8D` | `Verified` | `16` |
| `BossMod.Shadowbringers.Foray.Duel.Duel3Sartauvoir.Duel3Sartauvoir` | `Presets/Foray/Entries/BozjaSouth.cs` | `920` | `735` | `12`（老练魔法师——铁胆狱火萨托瓦尔） | `9384`（铁胆狱火 萨托瓦尔） | `0x2E6E` | `Verified` | `12` |
| `BossMod.Shadowbringers.Foray.Duel.Duel6Lyon.Duel6Lyon` | `Presets/Foray/Entries/Zadnor.cs` | `975` | `778` | `31`（战栗的百兽之王——兽王莱昂） | `9409`（兽王 莱昂） | `0x31C1` | `WIP` | `13` |

## 2. 关键机制与源差异处理

1. **共享接线与几何适配**：
   - 新增 [BozjaDuelGeometry.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaDuelGeometry.cs) 实现 `BozjaDuelInvertedConeIntersectionTemplate`（基于 4 个 `WindurstInvertedConeTemplate`，`MathF.SinCos` 与 `Angle` 弧度乘法精度对齐 `SDInvertedCone` 浮点距与 Clipper64 有限补集轮廓，接入 `BozjaZone.cs` `Distance`）。
   - 新增 [Duel2LyonCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel2LyonCatalog.cs)、[Duel3SartauvoirCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel3SartauvoirCatalog.cs)、[Duel6LyonCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/Duel6LyonCatalog.cs) 并在 [BozjaCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaCatalog.cs) 注册；入口继续复用已有 [BozjaSouth.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Entries/BozjaSouth.cs)（`920`）与 [Zadnor.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Entries/Zadnor.cs)（`975`），`BUILT_IN_COUNT` 保持 `488`。
   - [BozjaEncounter.Statuses.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaEncounter.Statuses.cs) 将 `!IsBozjaDuel` 加入 `ObserveStatuses` 与 `ImmuneStatus`；[BozjaEncounter.Output.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaEncounter.Output.cs) 将 `|| IsBozjaDuel` 加入 `NavigationForHost` 的 `SortActivations` 排序与 `Obstacle` 尾部隔离。
   - [BozjaScript.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaScript.cs) 接入 `DuelSpecialMode`（`Misdirection`）、`HasBozjaDuelDrawing`（`bozja/duel/enemy`）、击退线投影（`bozja/duel/movement/`）与 `DynasticFlame` 引导圈+连线预览（`bozja/duel/bait/`）。

2. **`Duel2Lyon`（16 组件，23 AID `ExtraCastTime100ms=0`）**：
   - `Duel2LyonStartingArena`（32 边形 `R24.5`）→ `0x1EB02F` 创建切至 `Circle 20f` 并更新 `duelSampleRadius=20f`，`20800` 结束发射 `Donut(20, 30)`（`+1.2s`）。
   - `Enaero`（`20800` + `SID 206` 提示 `"Prepare to dispel!"` / `"Dispel {Name}!"`，**仅提示，零自动驱散**）；`HeartOfNature` 三环同心（`20797/20798/20799`）；`TasteOfBlood` + 提示；`RavenousGale`（`20802` + `0x1E8910` 虚空圈）；`WindsPeakKB`（`20811` `4.4s` 击退 15 码 + `Surecast/Arm's Length` 免疫）；`SplittingRage`（`20814` + `SID 1422/2936/3694/3909` `Misdirection`）；`TheKingsNotice` 凝视、`TwinAgonies` 单体死刑全局提示、`NaturesBlood`（`20795/20796` `Circle 4f` 旋转 `0f` 步长 `6f` 共 7 跳）、`SpitefulFlameCircleVoidzone`（`0x2E8F` R10 虚空圈 + 12 次 `20808` 清除）、`SpitefulFlameRect`、`DynasticFlame`（`Tether 5` `CircleTemplate(18f)` 禁区与 4 球清除）与 `SkyrendingStrike`（`20804` `"Enrage!"`）。

3. **`Duel3Sartauvoir`（12 组件，30 AID `ExtraCastTime100ms=0`）**：
   - `RectangleGeometry((-15, 0, 145), 0, 36, 36)` 与 `SquarePull: true`。
   - `Flashover`、`FlamingRain`、`TimeEruption`（`GroupedFinish=true, MaxCasts=2, ExpectedNumCasters=4`）、`ThermalGust`、`Pyrolatry`、`PillarOfFlame`。
   - `Backdraft`（`20635` `16f` 无视防击退 `ignoreImmunes=true` + 4 个正交斜向 `45°+90°*i` 半角 `22.5°` 反向安全扇交集 `BozjaDuelInvertedConeIntersectionTemplate` 传 `SampleRadius`）、`Flamedive`（`0x2E70` 创建 `+9.9s` 至 `20638` 完成）、`Meltdown`（`20653` 生成 + 8 次 `20654` 清除）、`SearingWind`（`0x2E6F` 通过实时 `Actors.Values` 查询，仅发 `Obstacle: true` 与 `"GTFO from voidzone!"` 不发 `ForbiddenZones`，规避开战 `Load()` 清空预刷场地）、`ThermalWave`（`20652` 至 `20651` 清除）、`BioIV`（`SID 18` 仅提示 `"Cleanse yourself fast (poison)."`，**仅提示，零自动康复**）。

4. **`Duel6Lyon`（13 组件，27 AID `ExtraCastTime100ms=0`）**：
   - `OnFire`（`23864` + boss `SID 2547` 仅提示，**零自动驱散**）、`WildfiresFury`、`HeavenAndEarth`（`23855/24554` ±30° + `23857` 4 跳 + `23858` 推进，对齐 `1.2f` 累加精度）、`CagedHeartOfNature`（实源码 R6）、`HeartOfNatureConcentric`（`23845..23847`）、`TasteOfBloodAndDuelOrDie`（`23836` 与 `WildfireCrucible` 共用触发 ID，`TasteOfBlood` `23843` 完成才清除并反转 `+180°` 不环绕）、`FlamesMeet`（`DungeonCrossTemplate(40f, 7f)` `MaxDangerColor=1, MaxCasts=2`）、`WindsPeak` + `WindsPeakKB`（`23850` + 免疫）、`SplittingRage`（`23863` + `Misdirection`）、`NaturesBlood`（`23848/23849` `Circle 4f`）、`MoveMountains` 与 `WildfireCrucible`（`23836` `"Enrage!"`）。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json`（`.NET SDK 10.0.303`）；仓库根 `global.json` 为 `11.0.100`，未改动。
- Lumina 客户端查询：`.tmp/bozja-duels-p1-20261204/client-query/client-query.csproj` → `.tmp/bozja-duels-p1-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.BozjaDuelsP1.cs`）：
  - `--filter="Duel2Lyon"` → `.tmp/bozja-duels-p1-20261204/model-duel2.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="Duel3Sartauvoir"` → `.tmp/bozja-duels-p1-20261204/model-duel3.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="Duel6Lyon"` → `.tmp/bozja-duels-p1-20261204/model-duel6.log` 退出 `0`，`PASS: 2 regression scenarios`。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/bozja-duels-p1-20261204/build01.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`3A70733A26F3FC2DBA2D59BF4154B7BE965AFA88DD51D1F47BDA3122EEDC50D8`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayBozjaDuelsP1.cs`）：
  - `--native-replay=Duel2Lyon,Duel3Sartauvoir,Duel6Lyon,BozjaPyromancer,Zadnor` → `.tmp/bozja-duels-p1-20261204/replay-duels-p1.log` 退出 `0`，输出 `PASS production Duel2Lyon`、`PASS production Duel3Sartauvoir`、`PASS production Duel6Lyon` 及全量 Pyromancer/Zadnor 项。
  - `--scripts-only` → `.tmp/bozja-duels-p1-20261204/scripts-only.log` 全部 `488` 个内置入口输出 `PASS independent script compilation`（含 `Presets\Foray\Entries\BozjaSouth.cs` 与 `Presets\Foray\Entries\Zadnor.cs`；随后在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行家族增量与定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
