# 阿卡狄亚零式登天斗技场 中量级4 & 重量级1 M08S & M09S（`20261206-DawntrailSavageP4`）

原生入口：
- `Presets/Raids/Entries/HowlingSavage.cs`（`masterplayer.raid.howlingsavage`，Territory `1263` / CFC `1026`），对应 `M08SHowlingBlade`
- `Presets/Raids/Entries/VampFataleSavage.cs`（`masterplayer.raid.vampfatalesavage`，Territory `1321` / CFC `1069`），对应 `M09SVampFatale`

模型、目录与时间轴位于 `Presets/Raids/DawntrailSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`DawntrailSavageP4` `3/3` `exit 0`）、受影响消费者复验（`DawntrailSavageP3` `3/3`、`DawntrailExtremeP3` `7/7`，均 `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `M08SHowlingBlade`：`ContentFinderCondition 1026` <-> `Territory 1263`，`Primary 0x4727`（P2 `0x472C`）/ `BNpcName 13837`（`56` 条规则，`M08SStartingArena` / `M08SP1OuterArena` / `M08SP2MainArena` / `M08SP2Ring` / `M08SP2EndArena` 与 10 条 `Teleporters`）。
  - `M09SVampFatale`：`ContentFinderCondition 1069` <-> `Territory 1321`，`Primary 0x4ADF` / `BNpcName 14300`（`35` 条规则，`M09SDefaultArena` / `M09SNarrowArena` / `M09SCircleArena` / `M09SShiftedArena1..3`）。
- **公共接入**：
  - 扩展 `Presets/Raids/DawntrailSavage/`（`DawntrailSavageCatalog.cs` 含 `DeadWake` 前向 `RayRectangleTemplate.Symmetric(20f, 10f)`；`BozjaEncounter.DawntrailSavage.cs` 含共享 `GenericBaitStack` 组 `DtSavBaitStack*`、`DtSavBaitNavigation(..., virtualSourceOffset)`、`DtSavTower.ActorId`、`UpdateM08S()` 帧尾 P2 查找与全局提示分发；`BozjaDelubrumTimeline.DawntrailSavage.cs` 新增 `DtSavCond` `checkDelay` 并修复 `M09S` `PulpingPulse`/`HalfMoon` `enter:` 激活时机；`BozjaEncounter.M08SHowlingBlade.cs`、`BozjaEncounter.M09SVampFatale.cs`）及 `Presets/Foray/Bozja/BozjaEncounter.Output.cs`（M08S/M09S 非 `GenericAOEs` 与 `BreakdownWing` 排除自动 `"GTFO from aoe!"`）。
  - 新增 `Presets/Raids/Entries/HowlingSavage.cs` 与 `Presets/Raids/Entries/VampFataleSavage.cs`。

## 模型合同与关键对齐

- **M08SHowlingBlade**：对齐 `GenericBaitAway` `centerAtTarget`（除 `GeotemporalBlast` 为 `true` 外均 `false`）与 `GenericBaitStack` 导航/预伤、P2 `m08sBossP2` 在 `Timeline.Update()` 后解析、`WindsOfDecayTether`（`StretchTetherDuo` `TetherId` 判定、`CircleTemplate(16f)` 描边/连线及双提示）、`CastCounter`/`SimpleAOEs`/`CastTowers`/`SimpleKnockbacks` 于 `M08SEffect` 推进计数、`Gust`/`HeavensearthSuspendedStone` 列表移除与计数、`SovereignScar`/`ReignsEnd` 带偏移朝向、`Twinbite` 虚拟源点导航、`UltraviolentRay` 仅描边无预伤、`WindsOfDecayBait` 非首轮 aero 才发预伤、稀疏空 `Statuses` 判空、`ArenaChanges` `"GTFO from aoe!"`、`Teleporters`（10 条双向传送边）、P2 显式字面量中心 `(100,0,100)` 与 `M08SGlobalHints`。
- **M09SVampFatale**：对齐 `KillerVoice`/`SadisticScreech` 按帧实时 `DtSavCastFinish`（匹配 `RaidwideCast`）、`Hardcore`/`Ultrasonic*`/`AetherlettingPuddle` `PredictedDamageType.None` 与 `CurseOfTheBombpyre` `Raidwide` 预伤、`BrutalRain` `checkDelay: 1f` 与状态 `_satisfied` 计数、`ArenaChanges` 两侧警告矩形 `RectangleTemplate(10f, 40f)`、`GravegrazerSmall`/`GravegrazerBig` 仅响应激活期间 `OnActorCreated`、`Plummet` 塔 `default` 激活时钟与 `DtSavTower.ActorId` 单塔精确移除、`AetherlettingCross` 不因 `AetherlettingPuddle` 退出而清零已完成数、`SanguineScratch` 扇形默认 `ScreenError (0.05f)` 逼近、`BreakdownWing` 连线描边/提示/目标区与无 `SanguineScratch` 时避让及 `M09SGlobalHints`。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP4`（`task-32228`）退出 `0`，**3/3 PASS**（`Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity [1.9s]`、`M08S HowlingBlade P1 Transition P2 Teleporters Priority and Mechanics parity [1.5s]`、`M09S VampFatale BlastBeat ArenaChanges Electrocution SanguineScratch Priority parity [1.5s]`）。
  - 受影响消费者（`task-32233`，`--no-build`）退出 `0`：`DawntrailSavageP3` **3/3 PASS**、`DawntrailExtremeP3` **7/7 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-32254`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `F045EA61CFC6DB121B53C9FAE795F105A896FC93D1CB3485B221F7EEB62CB78B`。
  - `ScriptSmoke` `--native-replay=M08SHowlingBlade,M09SVampFatale,M06SSugarRiot`（`task-32301`）退出 `0`：3 项实际 DLL 回放全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-32310`）完成全部 `559` 个内置入口独立 Roslyn 编译（含 `HowlingSavage.cs`、`VampFataleSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1017` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突抛异常中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
