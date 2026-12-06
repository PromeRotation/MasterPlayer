# 阿卡狄亚零式重量级 M05S–M07S（`20261205-DawntrailSavageP2`）

原生入口：
- `Presets/Raids/Entries/DancingSavage.cs`（`masterplayer.raid.dancingsavage`，Territory `1257` / CFC `1020`），对应 `M05SDancingGreen`
- `Presets/Raids/Entries/BruteSavage.cs`（`masterplayer.raid.brutesavage`，Territory `1261` / CFC `1024`），对应 `M07SBruteAbombinator`

模型、目录与时间轴位于 `Presets/Raids/DawntrailSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`DawntrailSavageP2` `3/3` `exit 0`）、受影响消费者复验（`DawntrailSavageP1` `4/4` `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `M05SDancingGreen`：`ContentFinderCondition 1020` <-> `Territory 1257`，`Primary 0x47B9` / `BNpcName 13778`（`19` 条规则，`M05SArena` 场地，`ExtraCastTime` 计 `2` 个 AID）。
  - `M07SBruteAbombinator`：`ContentFinderCondition 1024` <-> `Territory 1261`，`Primary 0x4783` / `BNpcName 13756`（`32` 条规则，`ExtraCastTime` 计 `25` 个 AID）。
- **公共接入**：
  - 扩展 `Presets/Raids/DawntrailSavage/`（`DawntrailSavageCatalog.cs`、`BozjaDelubrumTimeline.DawntrailSavage.cs`、`BozjaEncounter.DawntrailSavage.cs`，新增 `BozjaEncounter.M05SDancingGreen.cs`、`BozjaEncounter.M07SBruteAbombinator.cs`），并在 `src/Scripting/ScriptManager.cs` 注册默认启用。
  - 新增 `Presets/Raids/Entries/DancingSavage.cs` 与 `Presets/Raids/Entries/BruteSavage.cs`。
  - 扩展 `Presets/Foray/Bozja/BozjaDelubrumTimeline.cs`、`BozjaEncounter.Aida.cs`、`BozjaEncounter.Wind.cs`、`BozjaEncounter.Hoof.cs`、`BozjaScript.cs` 及 `BozjaEncounter.Output.cs`（抑制 M05S/M07S 自定义 hint/stack/spread/bait/tower/LOS/tether 默认回退）。

## 模型合同与关键对齐

- **M05SDancingGreen**：对齐 `DeepCut`（`5.7f` 与 `"Tankbuster cleave"` 全局提示）、`GetDownCone` / `DoTheHustle`（`BozjaRuleKind.Artillery` 显式 `FanTemplate` 与 AOE 导航区域，`GetDownCone` `Danger: true`）、`Spotlights1/2` 导航与无伤害契约、`FlipAB`、`SnapTwist`、`Disco12`、`LetsDanceRemix`、`Waves`、`Beats`，并移除 `ReplayM05SRule` 中过时的 `ObservedModelState` 回放。
- **M07SBruteAbombinator**：对齐 `CastStackSpread` / `GenericStackSpread` `RaidwideOnResolve=false`、`NeoBombarianSpecialKB` `"About to be knocked into danger!"` 提示与 `FinishM07S` 读条完成清理、`AbominableBlink` `centerAtTarget: true`、连线快照持久化、视线及 SDF 模板（`DtSavInvertedConeSdfTemplate`、`DtSavKnockbackInPolygonSdfTemplate`），以及 `Swing` / `Smash` / `AddPhase` / `QuarrySwamp` / `Seeds` / `Tendrils` / `Impact` / `Glower` / `Lariat` / `Slaminator`。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP2`（`task-29760`）退出 `0`，**3/3 PASS**（`Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity [1.9s]`、`M05S DancingGreen full mechanics DeepCut FlipAB SnapTwist Disco12 GetDown LetsDanceRemix Waves Beats Hustle parity [3.0s]`、`M07S BruteAbombinator full mechanics Swing Smash AddPhase QuarrySwamp Seeds Tendrils Impact NeoKB Glower Lariat Slaminator parity [0.6s]`）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP1` 退出 `0`，**4/4 PASS**（Lumina/Bounds `[1.7s]`、M01S `[2.6s]`、M02S `[0.5s]`、M03S `[0.2s]`）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-29788`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `21C70B227C940F5FEE3C0E42C111645BFCE17C02A0306AAB0AF785328C7CF381`。
  - `ScriptSmoke` `--native-replay=M05SDancingGreen,M07SBruteAbombinator,M03SBruteBomber`（`task-29797`）退出 `0`：3 项实际 DLL 回放（`M03SBruteBomber` 对照、`M05SDancingGreen` `TwoThreeFourSnapTwist`、`M07SBruteAbombinator` `BrutalSwing` 躲避抑制/反向 Seek/死亡清场）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-29802`）完成全部 `555` 个内置入口独立 Roslyn 编译（含 `DancingSavage.cs`、`BruteSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1013` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突抛异常中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
