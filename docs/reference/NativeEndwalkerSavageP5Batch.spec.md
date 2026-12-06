# 万魔殿·天狱之狱（零式）P9S–P11S（`20261205-EndwalkerSavageP5`）

原生入口：`Presets/Raids/Entries/KokytosSavage.cs`（`masterplayer.raid.p9s`，Territory `1148` / CFC `937`）、`Presets/Raids/Entries/PandaemoniumSavage.cs`（`masterplayer.raid.p10s`，Territory `1150` / CFC `939`）、`Presets/Raids/Entries/ThemisSavage.cs`（`masterplayer.raid.p11s`，Territory `1152` / CFC `941`），各自使用 `BozjaScript` 加载 `P9SKokytos`、`P10SPandaemonium`、`P11SThemis`。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。至此万魔殿·天狱之狱（零式）1–3 层完成原生迁移，仅剩 `P12S1Athena` 与 `P12S2PallasAthena`。

模型定向差分（`EndwalkerSavageP5` `4/4` `exit 0`）、受影响消费者复验（`EndwalkerSavageP4` `3/3` `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P9SKokytos`：`ContentFinderCondition 937` <-> `Territory 1148`，`Primary 0x3ED7` / `BNpcName 12369`（28 条规则，`Clipper` 默认/Uplift 0°/45° 多边形场地与 0°/45° `SafeWall`）。`ExtraCastTime`：`33133u`/`33136u`/`33138u`/`33145u`/`33421u` 为 `1.0f`，`33141u` 为 `2.0f`。
  - `P10SPandaemonium`：`ContentFinderCondition 939` <-> `Territory 1150`，`Primary 0x3F1D` / `BNpcName 12354`（24 条规则，`Clipper` `Default/ArenaL/ArenaR/ArenaLR` 桥面拼接场地）。`ExtraCastTime`：`33400u`/`33437u`/`33439u` 为 `0.6f`，`33408u` 为 `1.2f`，`33417u`/`33419u`/`34768u`/`34769u`/`34771u`/`34772u` 为 `0.2f`，`33423u` 为 `0.8f`，`33433u` 为 `1.1f`。
  - `P11SThemis`：`ContentFinderCondition 941` <-> `Territory 1152`，`Primary 0x3EF2` / `BNpcName 12388`（21 条规则，Circle(20) 场地）。`ExtraCastTime`：`33254u`/`33255u` 为 `2.8f`，`33260u`/`33261u`/`34739u`/`34740u` 为 `1.9f`，`33306u`/`33307u`/`34692u`/`34693u` 为 `0.5f`。
- **公共接入**：
  - 扩展 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs` 及新增 `BozjaEncounter.P9SKokytos.cs`、`BozjaEncounter.P10SPandaemonium.cs`、`BozjaEncounter.P11SThemis.cs`），在 `BozjaEncounter.EndwalkerSavage.cs` 新增公共 `EwSavTowerDamage`，并在 `src/Scripting/ScriptManager.cs` 注册默认启用。
  - 新增 `Presets/Raids/Entries/KokytosSavage.cs`、`Presets/Raids/Entries/PandaemoniumSavage.cs`、`Presets/Raids/Entries/ThemisSavage.cs`。
  - 扩展 `BozjaDelubrumTimeline.cs`、`BozjaEncounter.Wind.cs`（转发 `targets` 参数）及 `BozjaEncounter.Output.cs`（处理 `Charibdys` 与 `PartedPlumesVoidzone`）。

## 模型合同与关键对齐

- **P9SKokytos**：对齐 `DualityOfDeath` 坦克换仇与点名圈、`Dualspell`（Fire 堆叠/Lightning 扇形引导/Ice 月环圆圈及 `Safe` 提示）、`Uplift` 0°/45° 多边形切场与 `WindurstKnockbackHelper.ResolveSafeWallMovement`（`Clipper.Raycast`）、`ArchaicRockbreakerPairs`（`MaxSize = int.MaxValue` 对齐 `UniformStackSpread`）、`ArchaicRockbreakerLine`（保留 `spell.Rotation` 与插入序）、`ArchaicRockbreakerCombination` 环形极角安全点、`LevinstrikeSummoning`（Icemeld/Firemeld/Shock 四塔与 `ImportantPlayers`）、`Charibdys`/`BeastlyBile`/`Thunderbolt` 多目标诱饵与 `EclipticMeteor` `BozjaMeteorTemplate` 视线遮挡（`excludeHitboxes: true, sourceIndexedDistance: true, SafeColor: true`）及 `ChimericSuccession`。
- **P10SPandaemonium**：对齐 `Border` L/R/LR 桥面 `Clipper` 多边形切换、`SoulGrasp` 共享死刑、`DividingWings`（记录连线源 `Source` 原点与首次连线激活钟 + `Tankbuster` 预伤）、`SteelWebStack`/`SteelWebTethers`、`EntanglingWeb` 蛛网提示与 AOE、`Silkspit`、`DaemoniacBonds`（`MinSize = MaxSize = 2/4` 队列展示）、`PandaemoniacPillars` 塔计数按 `ActionEffect`（`33410u`）推进并接 `EwSavTowerDamage`、`WickedStep`、`JadePassage`、`Turrets`（8 台顺/逆波次 + `ClipperPolygon.Raycast` 截断击退）、`PandaemoniacMeltdown`（`SafeColor: !isSpread`）、`HarrowingHell` 与 `PartedPlumes`（`MaxDangerColor = 2`）/ `PartedPlumesVoidzone`。
- **P11SThemis**：对齐 `Dike` 换仇、`Styx`（8/8 连续分摊）、`JuryOverrulingProtean`（匹配 `BaitAway.AddAIHints` 队伍遍历与 `SortActivations` 预排序顺序 + `Raidwide` 预伤）、`InevitableLawSentence`、`UpheldOverruling`（7/7 + Lightburst/DarkPerimeter）、`DivisiveOverruling` 1 秒首波窗口、`ArcaneRevelation` 镜面折返、`DismissalOverruling`、`Lightstream`、`DarkAndLight` 远近线状态、 `DarkCurrent`（前 3 `Danger`）、`BlindingLight` 与 `HeartOfJudgment`（2 人塔 + `EwSavTowerDamage`）。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP5`（`task-28189`）退出 `0`，**4/4 PASS**（Lumina/Clipper Bounds [1.9s]、P9SKokytos [0.9s]、P10SPandaemonium [0.4s]、P11SThemis [0.3s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP4` 退出 `0`，**3/3 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-28204`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `AB1987645D70A3B2E7517BA544A28857BB2725E1A9ACA42961F7F8EF9039FF04`。
  - `ScriptSmoke` `--native-replay=P9SKokytos,P10SPandaemonium,P11SThemis,P8S2Hephaistos` 退出 `0`（`task-28209` 与独立退出码核验均 `EXIT=0`）：4 项实际 DLL 回放（默认启用、开怪前隔离、P9S `DualspellIce`、P10S `PandaemonsHoly`、P11S `IllusoryGlare`、P8S2 对照与死亡清场）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-28234`）完成全部 `552` 个内置入口独立 Roslyn 编译（含 3 项新增入口）及 `458` 项 Catalog/Settings/行为断言（共 `1010` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突抛异常中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
