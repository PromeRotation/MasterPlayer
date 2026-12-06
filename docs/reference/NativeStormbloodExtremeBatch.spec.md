# 苍天/红莲 4.x 极神收尾批（白虎 / 朱雀 / 青龙）

原生入口：`Presets/Trials/Entries/ByakkoExtreme.cs`（`masterplayer.trial.ex6-byakko`，Territory `758` / CFC `291`）、`Presets/Trials/Entries/SuzakuExtreme.cs`（`masterplayer.trial.ex7-suzaku`，Territory `811` / CFC `597`）与 `Presets/Trials/Entries/SeiryuExtreme.cs`（`masterplayer.trial.ex8-seiryu`，Territory `825` / CFC `638`）。模型、目录、几何与时间轴位于 `Presets/Trials/StormbloodExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

三作模型定向差分（`7/7`）、共享消费者复验（`DrsPart2` `7/7`）与生产实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`，`Stormblood/Extreme` 待迁清零。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex6Byakko`：`ContentFinderCondition 291` <-> `Territory 758`，`Primary 0x20F3` / `BNpcName 7092`。
  - `Ex7Suzaku`：`ContentFinderCondition 597` <-> `Territory 811`，`Primary 0x2464` / `BNpcName 7702`。
  - `Ex8Seiryu`：`ContentFinderCondition 638` <-> `Territory 825`，`Primary 0x25EC` / `BNpcName 7922`。
- **动作时序**：三作全部规则 AID 经客户端 `sqpack` 核表确认 `ExtraCastTime100ms` 均为 `0`。
- **公共接入与修复**：
  - 接入 `BozjaCatalog`（`StormbloodExtremeCatalog.Definitions`）、`AllianceTrashCatalog.IsScript`（默认启用 `masterplayer.trial.ex6-byakko` / `ex7-suzaku` / `ex8-seiryu`）、`BozjaEncounter.AllianceTrash`（`IsStormbloodExtreme` + `UpdateStormbloodExtreme` 主目标死亡完成停机与清理）、`BozjaRegion`（`Director(command, param1)`）、`BozjaEncounter`（64 槽派对与全生命周期复位）、`BozjaEncounter.Output`（排除 `HeavenlyStrike`/`GaleForce`/`ScathingNet`/`ScarletPlumeTailFeather`/`Cursekeeper`/`ForbiddenArts`/`BlueBolt`/`RedRush` 通用 `GTFO from aoe!`，并映射 `HundredfoldHavoc` 至 `GTFO from exaflare!` 与 Ex6 虚空圈至 `GTFO from voidzone!`）、`BozjaEncounter.Hoof`（`GazeDirections`）及 `BozjaScript`（时间轴、多边形场地、前景轮廓/连线/击退、重要玩家与敌人清单）。
  - 对齐公共辅助：`SbExTowerDamage` 对齐 `Towers.cs:289-304`（非空塔集合固定以 `towers[0].Activation` 发射 `Raidwide` 预测伤害，零人踩塔仍输出 `mask = 0`）、`SbExSpreadHints`/`SbExSpreadNavigation` 对齐 `ExtraAISpreadThreshold` (`+1f`) 与 `QuantizedDungeonPosition`、`Ex8Tether` 支持 `lost == true` 断线清理（含持久 `ex8BlueBoltForbidden` 与不清除 `RedRushKnockback`）、`Ex8Damage`/`Ex8BaitStackHints` 对齐 `GenericBaitStack` 掩码与 `allForbidden` 提示。

## 模型合同与关键对齐

- **Ex6Byakko（CFC 291 / T758）**：
  - 23 项目录规则覆盖 P1 / 白帝阶段 / 空中连斩阶段状态机；对齐 `Ex6Visible` 显式 `Danger: false`、按 `Version` 去重的 `ex6ExaflareCache`、`DistanceSquared(line.Next, exaPos) <= 1f`、`OminousWind` `p.Slot` 提示、`UnrelentingAnguish` / `AratamaPuddleVoidzone` / `VacuumClaw` 虚空圈及 `HighestStakes` 塔与 `Intermission` 15f 缩圈。
- **Ex7Suzaku（CFC 597 / T811）**：
  - 18 项目录规则覆盖 P1 羽毛/复生与 P2 环形圆环场地转换；对齐 175° `Ex7Directions` 视线（`ForbiddenDirections`）、`PayThePiper` 仅取 `Arena.Contains(..., 0f)`、羽毛阶段 `CrescentProximityTemplate` 目标、塔 OID `0x1EA9FF`、`Hotspot` 击退模式 `ex7HotspotHasKb` 及保留击退强制移动状态直到解算；`ScarletPlumeTailFeather` `ForbiddenTargets` 保持仅诊断，`PhantomFlurryTB` 不自动插入 `ActionsToExecute` 挑衅。
- **Ex8Seiryu（CFC 638 / T825）**：
  - 25 项目录规则覆盖 P1 → 转场 → P3 陆/水多场地切换与完整时间轴；对齐 `OnmyoSerpentEyeSigil` 模型状态 5/6/32、`FortuneCalamityBladeSigil`、`Cursekeeper` 全局 `"Tankbuster cleave"`（不含自动挑衅）、`RedRush` + `RedRushKnockback` + `BlueBolt` + `BlueBoltStretch` + `Kanabo` 断线与未截断击退投影、`CoursingRiverForceOfNature` 双击退顺序链式 `from = to` 推进、`ArenaChanges` 陆地/水面半径切换、`ForbiddenArts` 双人分摊及 `SerpentAscending` 禁踩塔。

## 验证与限制

- 模型差分：`--filter="StormbloodExtreme"` 退出 0，7 场景全 PASS（`StormbloodExtremeClient`、`Ex6FullTest`、`Ex6ColdReset`、`Ex7FullTest`、`Ex7ColdReset`、`Ex8FullTest`、`Ex8ColdReset`）。
- 共享消费者复验：`--no-build --filter="DrsPart2"` 退出 0，7 场景全 PASS（在本次修复 `BozjaEncounter.StormbloodExtreme.cs` 前最后一次 `UpdateStormbloodExtreme` 之前完成，后续仅修改 StormbloodExtreme 局部文件）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true` 退出 0（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `D08C762271B8809D52F93393902FB7D8DB40AF2E5904FF05ECCE809BC572337B`。
  - `ScriptSmoke` `--native-replay=Ex6Byakko,Ex7Suzaku,Ex8Seiryu,Drs4` 退出 0，`PASS production Ex6Byakko / Ex7Suzaku / Ex8Seiryu / Drs4` 全部通过。
  - `ScriptSmoke` `--scripts-only` 验证全部 `519` 个内置入口独立 Roslyn 编译（含 `ByakkoExtreme.cs`、`SuzakuExtreme.cs`、`SeiryuExtreme.cs`）与 458 项检查共 977 PASS（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 0 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；`Ex7Suzaku` `ForbiddenTargets` 仅作诊断且省略自动挑衅；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
