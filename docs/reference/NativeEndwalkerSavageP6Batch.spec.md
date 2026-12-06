# 万魔殿·天狱之狱（零式）P12S1–P12S2（`20261205-EndwalkerSavageP6`）

原生入口：`Presets/Raids/Entries/AthenaSavage.cs`（`masterplayer.raid.p12s`，Territory `1154` / CFC `943`），使用 `BozjaScript(1154)` 同域加载两阶段模块 `P12S1Athena` 与 `P12S2PallasAthena`。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。至此万魔殿·天狱之狱（零式）4 层及全部 `Endwalker/Savage` 模块（P1S–P12S）全部完成原生迁移。

模型定向差分（`EndwalkerSavageP6` `3/3` `exit 0`）、受影响消费者复验（`EndwalkerSavageP5` `4/4` `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P12S1Athena`：`ContentFinderCondition 943` <-> `Territory 1154`，`Primary 0x3F2B` / `BNpcName 12377`（28 条规则，`Square(20)` 场地，退场为 `Primary.Actor.Hp <= 1 && !Primary.Actor.Targetable`）。
  - `P12S2PallasAthena`：`ContentFinderCondition 943` <-> `Territory 1154`，`Primary 0x3F35` / `BNpcName 12382`（27 条规则，`Default Rect(100,95,40,30)` <-> `Small Circle(100,90,7)` 动态切场）。`ExtraCastTime`：`33571u` 为 `2.6f`。
- **公共接入**：
  - 扩展 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs` 及新增 `BozjaEncounter.P12S1Athena.cs`、`BozjaEncounter.P12S2PallasAthena.cs`），在 `BozjaEncounter.EndwalkerSavage.cs` 新增按禁止槽位掩码过滤的 `EwSavTowerDamage` 重载，并在 `src/Scripting/ScriptManager.cs` 注册默认启用。
  - 新增 `Presets/Raids/Entries/AthenaSavage.cs`。
  - 扩展 `Presets/Foray/Bozja/BozjaDelubrumTimeline.cs`、`BozjaEncounter.Wind.cs`（转发 `P12S2Created`）及 `BozjaEncounter.Output.cs`（抑制 P12S1/P12S2 自定义提示默认回退并补齐 `PalladionDestroyPlatforms` / `EkpyrosisExaflare` / `PalladionVoidzone` 文本提示）。

## 模型合同与关键对齐

- **P12S1Athena**：对齐 `Glaukopis`（换仇、`RayRectangle` 引导与伤害）、`WhiteFlame`（`GenericBaitAway` 保留全存活引导并将 `ForbiddenPlayers` 仅用于提示）、`TrinityOfSouls`（首击 + 两次 `.AddSeconds(2.6f)` + `move` 全局提示）、`EngravementOfSouls1/2/3`（连线/光暗营地扇区、`UniformStackSpread` `EngrameventOfSouls2Spread` `raidwideOnResolve=true`、`UnnaturalEnchainment`、固定塔与 `Shock` 无 `actorID` 不随读条结束清空）、`Dialogos`（`+0.2d` / `+1d` 最近最远判定）、`TheosCrossSaltire`（直接统计 `Casts` 推进状态机，`StartEndwalkerSavage`/`FinishEndwalkerSavage` 保持 `BozjaRuleKind.Aoe` 短路契约）、`SuperchainTheory1/2A/2B`（距离分档时间、锥角循环索引与无条件分摊分散提示）、`Palladion`（336–440 分组、0x11D3/0x11D4/0x1E39 序列、`Activation(Primary, ...)` 时钟、`PalladionStack` 与 `PalladionWhiteFlame` `"Avoid baiting!"`、以 `MainTargetID` 实体位置预测 `PalladionVoidzone`、`PalladionDestroyPlatforms` 提示）及 `Parthenos`。
- **P12S2PallasAthena**：对齐 `PalladianGrasp`（半场顺劈）、`CrushHelm`、`Gaiaochos`（大/小场地切换与 `MapEffect 9` 复原）、`MissingLink`、`UltimaRay` / `DemiParhelion` / `Geocentrism`（`Activation(actor, 0.6f)` 与 `(float)Math.Asin`/`Atan2`）、`DivineExcoriation`、`UltimaBlow`、`ClassicalConcepts1/2`（行列与 α/β 站位线/图形连线）、`Implode`（统计 `Casts` 推进）、`PalladianRayBait`/`AOE`（2.6s 额外咏唱与 1 ULP 扇角匹配）、`CaloricTheory1`（Part1/2/3）与 `CaloricTheory2`（`CaloricTheory2Part1` `MinSize = MaxSize = 1` 假分摊、`Part2` 传递/扩散与 `EntropicExcess`）、`Ekpyrosis`（Exaflare 推进、距离衰减及分散）、`Pangenesis`（默认塔时钟、`UnstableCount`/色差判定与 `Activation(actor, 4d)`）及 `FactorIn`。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP6`（`task-28949`）退出 `0`，**3/3 PASS**（Lumina/Arena Bounds [1.7s]、P12S1Athena [1.4s]、P12S2PallasAthena [1.1s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP5` 退出 `0`，**4/4 PASS**（Lumina/Clipper [1.8s]、P9S [0.9s]、P10S [0.4s]、P11S [0.3s]）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-28986`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `E9FF1AB2FDE485087B6BDE155E3B85C6CB4BB39579C757CDFB6D2021CC2767AA`。
  - `ScriptSmoke` `--native-replay=P12S1Athena,P12S2PallasAthena,P11SThemis`（`task-29005`）退出 `0`（`EXIT=0`）：3 项实际 DLL 回放（默认启用、开怪前隔离、P12S1 `TrinityOfSouls` 激活与 `HP=1 !Targetable` 退场清场、P12S2 `Gaiaochos` 激活与死亡清场、P11S 对照）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-29018`）完成全部 `553` 个内置入口独立 Roslyn 编译（含 `AthenaSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1011` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突抛异常中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
