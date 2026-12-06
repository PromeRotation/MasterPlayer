# 万魔殿·边境之狱（零式）P1（P1S 艾里克特翁尼亚斯 / P2S 海马怪 / P3S 菲尼克斯）

原生入口：`Presets/Raids/Entries/ErichthoniosSavage.cs`（`masterplayer.raid.p1s`，Territory `1003` / CFC `809`）、`Presets/Raids/Entries/HippokamposSavage.cs`（`masterplayer.raid.p2s`，Territory `1005` / CFC `811`）与 `Presets/Raids/Entries/PhoinixSavage.cs`（`masterplayer.raid.p3s`，Territory `1007` / CFC `807`）。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`EndwalkerSavageP1` `4/4`）、受影响消费者复验（`DawntrailSavageP1` `4/4`）、生产 CI 构建与实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P1SErichthonios`：`ContentFinderCondition 809` <-> `Territory 1003`，`Primary 0x3522` / `BNpcName 10576`（动态 `Square(20)` 与 `ShiningCells` 切 `Circle(20)`、`SlamShut` 切回方场、8 块晶格线与 5 个机制组件）。`ExtraCastTime`：`26102..26107`（Gaoler's Flail）与 `26114..26119`（Aetherflail）为 `0.5f`。
  - `P2SHippokampos`：`ContentFinderCondition 811` <-> `Territory 1005`，`Primary 0x359B` / `BNpcName 10348`（分身头颅 `0x359C`、冲锋头颅 `0x386A`；`Circle(22.5)` 与 `SewageDeluge` Clipper 镂空水道多边形边界及 11 个机制组件）。
  - `P3SPhoinix`：`ContentFinderCondition 807` <-> `Territory 1007`，`Primary 0x353F` / `BNpcName 10720`（小鸟 `0x3541`、大鸟 `0x3543`、黑炎 add `0x3545`、白鸟 `0x3540`、阳炎鸟 `0x3544`、旋风 `0x3547`、虚空圈 `0x1EA1FA`；`Circle(20)` 场地及 24 个机制组件）。
- **公共接入**：
  - 新增 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs`、`BozjaEncounter.P1SErichthonios.cs`、`BozjaEncounter.P2SHippokampos.cs`、`BozjaEncounter.P3SPhoinix.cs`）与 3 个入口文件；`src/Scripting/ScriptManager.cs` 默认启用 `masterplayer.raid.p1s`、`masterplayer.raid.p2s` 与 `masterplayer.raid.p3s`。
  - 接入 `BozjaCatalog`、`BozjaDelubrumTimeline`、`BozjaEncounter`（64 槽、MapEffect、Status、Tether、Icon、Effect、Output）与 `BozjaScript`（`bozja/ewsav/` 预览键、`bozja/ewsav/p1s/inner|border/` 网格边线、前景描边/连线/击退/重要玩家与敌对绘制）。

## 模型合同与关键对齐

- **P1SErichthonios**：对齐 `0x310000` `CastStartFork` 双分支（`26149` `Shackles+Aetherchains` / `26140` `ShacklesOfTime+Knockback`）、`ShiningCells`/`SlamShut` 场地边界切换与 `P1SCellsBorderLines`、`AetherExplosion`、`Flails` 双段顺序、9 格 `Intemperance`、`Knockback`（红蓝方块安全格与击退方向）及 `Shackles` 状态衰减计数与连线排序。
- **P2SHippokampos**：对齐 `SewageDeluge` 双事件（index 0 + index 1..4）触发 Clipper `DtSavClipperSdfTemplate` 镂空多边形边界与 `ewSavSampleRadius` 仅在 `IsP2SHippokampos` 重置、`DoubledImpact` 共享死刑、`SewageEruption` `OnEventCast` 计数、`Cataract` `hitHead` 检查不叠加 `DirectionOffset`（而绘制叠加 `MathF.PI`，对齐上游 `AOEShapeRect.Check` vs `Draw`）、`P2SCoherence` `extraExit` 挂于 `EwSavCond(id + 2u)`、`ChannelingFlow`、`Dissociation`、`KampeosHarma`、OminousBubbling/PredatoryAvarice/TaintedFlood。
- **P3SPhoinix**：对齐 `SunBirdLarge.FinishedTethers` 相对 `BirdTether.Update` 的 1 帧锁存（`p3sSunBirdFinishedTethers`）、`P3STrailOfCondemnation` `extraExit` 挂于 `EwSavCond(id + 2u)` 退场 `Fireplume`、`P3SInCone` 对齐 `WPosDir.InCone` 在零距离返回 `false`、`DarkTwister` 对齐上游 `SimpleKnockbacks(..., ignoreImmunes: true)`（`stopAtWall = false`，不截断到场地边缘并忽略防击退）及 `BurningTwister`（`26362u`）`OnEventCast` 计数、`HeatOfCondemnation`/`DevouringBrand`/`DarkenedFire`/`BrightenedFire`/`FledglingFlight`/`StormsOfAsphodelos`/`SunshadowTether`。

## 验证与限制

- 模型差分与共享消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP1`（`task-26115`）退出 `0`，**4/4 PASS**（Lumina/Bounds [1.8s]、P1SErichthonios [0.2s]、P2SHippokampos [0.2s]、P3SPhoinix [0.3s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP1` 退出 `0`，**4/4 PASS**（验证共用 Bozja/时间轴/几何改动未回退 M01S–M03S）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-26121`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `5114BA087F20F6E19F2046EBD45ADAC963BF809201D5409E67101A833C090288`。
  - `ScriptSmoke` `--native-replay=P1SErichthonios,P2SHippokampos,P3SPhoinix,M01SBlackCat`（`task-26151`）退出 `0`：4 项实际 DLL 回放（默认启用、开怪前隔离、P1S 锁链衰减后 `Flails` + `Square(20)` 边界、P2S `DoubledImpact` 前景与 `SewageDeluge` 切换 Clipper 边界、P3S `Multi-Fireplume` 与死亡清理、M01S 既有回放）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-26156`）完成全部 `544` 个内置入口独立 Roslyn 编译（含 3 个新零式入口）及 `458` 项 Catalog/Settings/行为断言（共 `1002` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，dotnet 退出 `-532462766`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
