# 万魔殿·边境之狱（零式）P4S & 炼净之狱 P5S（`20261205-EndwalkerSavageP2`）

原生入口：`Presets/Raids/Entries/HesperosSavage.cs`（`masterplayer.raid.p4s`，Territory `1009` / CFC `801`，同域托管 `P4S1Hesperos` 与 `P4S2Hesperos`）与 `Presets/Raids/Entries/ProtoCarbuncleSavage.cs`（`masterplayer.raid.p5s`，Territory `1082` / CFC `873`）。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`EndwalkerSavageP2` `4/4`）、受影响消费者复验（`EndwalkerSavageP1` `4/4`）、生产 CI 构建与实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P4S1Hesperos`：`ContentFinderCondition 801` <-> `Territory 1009`，`Primary 0x35FD` / `BNpcName 10744`（四元素石柱 `Pinax 0x35FE`、球体 `0x35FF`、辅助体 `0x233C`；`Square(20)` 场地边界、`SimplePhase` 在主目标销毁或 `!Targetable` 时退出，及 10 个机制组件 `SettingTheScene` / `PinaxUptime` / `Pinax` / `Shift` / `ElementalBelone` / `VengefulBelone` / `InversiveChlamys` / `DirectorsBelone` / `BeloneCoils` / `ElegantEvisceration`）。
  - `P4S2Hesperos`：`ContentFinderCondition 801` <-> `Territory 1009`，`Primary 0x3600` / `BNpcName 10744`（荆棘 `0x3601`、辅助体 `0x233C`；`Circle(20)` 场地及 10 个机制组件 `DemigodDouble` / `HeartStake` / `NearFarSight` / `HellsSting` / `WreathOfThorns1`..`5` / `CurtainCall`）。
  - `P5SProtoCarbuncle`：`ContentFinderCondition 873` <-> `Territory 1082`，`Primary 0x39EA` / `BNpcName 11440`（`Jaws 0x39EB`、`TopazStoneAny 0x1EB78C`、`TopazStonePoison 0x1EB78D`、`Helper 0x233C`；`Square(15)` 场地及 16 个组件与 `VenomDrops` 共 17 条规则）。`ExtraCastTime`：`30482u`（`TailToClaw`）为 `0.5f`，其余规则 AID 为 `0`。
- **公共接入**：
  - 扩展 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs` 及新增 `BozjaEncounter.P4S1Hesperos.cs`、`BozjaEncounter.P4S2Hesperos.cs`、`BozjaEncounter.P5SProtoCarbuncle.cs`），并新增 `Presets/Raids/Entries/HesperosSavage.cs` 与 `Presets/Raids/Entries/ProtoCarbuncleSavage.cs`；`src/Scripting/ScriptManager.cs` 默认启用 `masterplayer.raid.p4s` 与 `masterplayer.raid.p5s`。
  - 接入 `BozjaDelubrumTimeline`、`BozjaEncounter.Wind.cs`（透传 `target` 与 `position` 至 `ObserveEndwalkerSavageEffect`）、`BozjaEncounter.Time.cs`（调用 `ObserveEndwalkerSavageEAnim`）及 `BozjaEncounter.Output.cs`（P4S1/P4S2 自定义提示排除与 P5S `RubyGlow4`/`RubyGlow6` 先基类 `"GTFO from aoe!"` 后 `"Stack with healer!"` 的顺序对齐）。

## 模型合同与关键对齐

- **P4S1Hesperos**：对齐 `SimplePhase` 不可选中退出（`IsP4S1Hesperos && !Primary.Actor.Targetable`）、`SettingTheScene` 四角元素地图事件（`5..20`）与读条回退、`PinaxUptime` 坦克安全圈、`Pinax` 四元素方格与中央 `32x32` 雷落区及水方格 13 码击退出界检查、`Shift` 剑扇形严格读取 `actor.Actor.Rotation`（对齐 `AOEShape.Check/Draw(WPos, Actor)`）与披风 30 码击退、`ElementalBelone` 连线反推安全角与先旧后新 `SettingTheScene` 生命周期、`VengefulBelone` 角色球体/Ruin 层数与 Acting 替换规则、`BeloneCoils` 与 `InversiveChlamys`/`DirectorsBelone` 的目标组继承。
- **P4S2Hesperos**：对齐 `DemigodDouble`（复用 `DtSavSharedTb*` 6 码共享死刑）、`NearFarSight` 在 `CastEnd` 进入时读取 `Primary.Cast` 区分近/远、`HellsSting` 读取 `actor.Actor.Rotation` 与第二轮 `+22.5°`、`WreathOfThorns1..5`（连线收集、Act2 按坐标分塔/AOE 与暗火风顺序、Act3 跳/扇形切换与 4/5 号塔、Act4 默认顺时针水/暗破线顺序与首破失误重排、Act5 `FleetingImpulseAOE`/`AkanthaiExplodeTower` 事件顺序）及 `CurtainCall` 默认 T/H 先破（奇数序）与 `UltimateImpulse` 重置后二轮再激活。
- **P5SProtoCarbuncle**：对齐 `RubyGlow1..6` 的地图网格线（`MapEffect 0..2`）及 `0x1EB78C` EAnim 状态机、所有 `GenericAOEs` 组件 `Danger: false`（`Color = 0`）与 `P5SNavigation` 禁区同步、`DoubleRush` 与 `RubyGlow4` 半场/Reflect 使用 `SbExQuantized` 原点（且保持 `AOEQuadrant == -1` 时 `QuadrantDir` 对齐）、`RubyGlow4`/`RubyGlow6` 先基类 AOE 后治疗分摊提示序、`VenomSquall`/`VenomSurge` 正反序、`VenomTowers` 3..10 塔位、`ClawTail` 正反 8 击及 `StarvingStampede` `JawsTeleport` 前 3 圆动态队列。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP2`（`task-26671` / `task-26690`）退出 `0`，**4/4 PASS**（Lumina/Bounds [1.6s]、P4S1Hesperos [0.4s]、P4S2Hesperos [0.4s]、P5SProtoCarbuncle [0.4s]）。
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP1`（`task-26690`，已将 `EndwalkerSavageP1Client` 作用范围限定至 `P1SErichthonios` / `P2SHippokampos` / `P3SPhoinix`）退出 `0`，**4/4 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-26702`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `592A6367282536303547659FC26E03553B74C8365ACC2312AA0E1E647E8F4D93`。
  - `ScriptSmoke` `--native-replay=P4S1Hesperos,P4S2Hesperos,P5SProtoCarbuncle,P1SErichthonios`（`task-26744`）退出 `0`：4 项实际 DLL 回放（默认启用、开怪前隔离、P4S1 `Pinax` + `!Targetable` 清场、P4S2 `WreathOfThorns1` 2 AOE + 死亡清场、P5S `RubyGlow1` + `MapEffect` + `EAnim` 危险区与死亡清场、P1S 回归对照）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-26714`）完成全部 `546` 个内置入口独立 Roslyn 编译（含 `HesperosSavage.cs`、`ProtoCarbuncleSavage.cs`）及 `462` 项 Catalog/Settings/行为断言（共 `1008` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，dotnet 退出 `-532462766`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
