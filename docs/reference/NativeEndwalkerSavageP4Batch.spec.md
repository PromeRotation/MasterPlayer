# 万魔殿·炼净之狱（零式）P8S1 & P8S2（`20261205-EndwalkerSavageP4`）

原生入口：`Presets/Raids/Entries/HephaistosSavage.cs`（`masterplayer.raid.p8s`，Territory `1088` / CFC `884`，使用 `BozjaScript(1088)` 同域双阶段加载 `P8S1Hephaistos` 与 `P8S2Hephaistos`）。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。至此万魔殿·边境之狱（P1S–P4S）与炼净之狱（P5S–P8S）零式模块已全部完成原生迁移。

模型定向差分（`EndwalkerSavageP4` `3/3`）、受影响消费者复验（`EndwalkerSavageP3` `3/3`、`EndwalkerExtreme` `16/16`）、生产 CI 构建与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P8S1Hephaistos`：`ContentFinderCondition 884` <-> `Territory 1088`，`Primary 0x3AC9` / `BNpcName 11399`（`Helper 0x233C`、蛇分身 `0x3ACE`、间奏分身 `0x3ACD`、蛇头 `0x3AD0`、蛇怪 `0x3ACC`、`CthonicVent 0x1EB703`；`Square(20)` 场地，共 28 条规则）。`ExtraCastTime`：`30992u`/`30993u`（`SunforgeCenter`/`SunforgeSides`）为 `1.0f`、`31032u`（`BlazingFootfalls`）为 `0.6f`、`31236u`/`31237u`（`QuadrupedalImpact`/`QuadrupedalCrush`）为 `0.8f`，其余规则 AID 为 `0`。
  - `P8S2Hephaistos`：`ContentFinderCondition 884` <-> `Territory 1088`，`Primary 0x3AE5` / `BNpcName 11399`（`Helper 0x233C`、线分身 `0x3AE7`、连线分身 `0x3AE6`；`Square(20)` 场地，共 12 条规则）。`ExtraCastTime`：`31148u`（`HighConcept`）为 `4.3f`，其余规则 AID 为 `0`。
- **公共接入**：
  - 扩展 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs` 及新增 `BozjaEncounter.P8S1Hephaistos.cs`、`BozjaEncounter.P8S2Hephaistos.cs`），新增 `Presets/Raids/Entries/HephaistosSavage.cs`（`masterplayer.raid.p8s`），并在 `src/Scripting/ScriptManager.cs` 默认启用。
  - 修复 `Presets/Trials/EndwalkerExtreme/BozjaEncounter.EndwalkerExtreme.cs` 的 `EwExUniformStackSpreadNavigation` `NumInside` 计数未排除 `s.ForbiddenMask` 槽位的问题（对齐 `BossMod` `GenericStackSpread.Stack.NumInside`）。
  - 扩展 `BozjaDelubrumTimeline.cs`、`BozjaEncounter.Burn.cs`（`EyesFor` 串接 `EndwalkerSavageEyes`）、`BozjaEncounter.Output.cs`（排除 P8S1/P8S2 非 `GenericAOEs` 背景预览组件）及 `BozjaScript.cs`（`Snake1`/`Snake2` 视线眼/弧绘制）。

## 模型合同与关键对齐

- **P8S1Hephaistos**：对齐 `SimplePhase` 以 `Primary.Destroyed` 退场（`!IsP8S1Hephaistos && Primary.Actor.Dead`）；对齐 `0x30000` `CastStartFork` 双分支（`31051u` 半人马先、`31052u` 蛇先）；对齐 `RayRectangleTemplate.Symmetric(fullWidth, length)` 与安全色背景区（`SunforgeCenterHint`/`SunforgeSidesHint` `CastHint` 使用全局提示且 `FinishP8S1` 按 `spell.ActionId` 过滤）；对齐 `TetraOctaFlareConceptual` `Show()` 时序、间奏 `ManifoldFlames` + `NestOfFlamevipersBaited`（4 近诱饵）/`NestOfFlamevipersEveryone`、`CthonicVent`（类名对齐 `CthonicVent`、30f/42.426407f 位移）、`Flameviper` 换仇提示、`Footprint` 20f 击退、`UpliftStompDead` 点名序与最远跳转 bait、`SnakingKick`、`Snake1`/`Snake2` `Petrifaction` `+1.1f` float 提升瞳孔视线（对齐 `ForbiddenDirections`）、`Gorgospit` `0x11D2` `+8s` 预测、`QuadrupedalImpact` 30f 无视免疫击退 / `QuadrupedalCrush` `+0.9f` 与 `BlazingFootfalls` 四步序列安全点/击退预测。
- **P8S2Hephaistos**：对齐 `AshingBlazeL`/`R`（`±10` 量化）、`TyrantsUnholyDarkness` 坦克圆圈防重合提示、`NaturalAlignment` 顺/逆 magick 状态参数与 `StackSpread`/`FireIce`（禁止名单传 `ForbiddenMask`，经修复后的 `EwExUniformStackSpreadNavigation` 对齐 `NumInside`）、`EndOfDays`（`0x3AE7` `0x11D3` 至多前 3 道）、`HighConcept1`/`2` 状态角色判断与 `MapEffect` 色塔映射及连线绘制、`EndOfDaysTethered`（`0x3AE6` 连线非禁区预览与提示）、`LimitlessDesolation`（`raidwideOnResolve=false` 零预测伤 + `0x4C..0x55`/`0x0A..0x0C` 塔位分配）、`EgoDeath` `SID 2999` 过场掩码与 `Dominion` `OrogenicDeformation`/`OrogenicShift` 分轮踩塔。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP4`（`task-27454`）退出 `0`，**3/3 PASS**（Lumina/SquareBounds [1.6s]、P8S1Hephaistos [0.8s]、P8S2Hephaistos [0.4s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP3`（`task-27459`）退出 `0`，**3/3 PASS**。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerExtreme`（`task-27459`）退出 `0`，**16/16 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-27466`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `2A2E2E6F9433962DF9A39D59ADDD1067E7D44EC30574931DB2B0F4476139A55C`。
  - `ScriptSmoke` `--native-replay=P8S1Hephaistos,P8S2Hephaistos,P7SAgdistis`（`task-27491`）退出 `0`：3 项实际 DLL 回放（默认启用、开怪前隔离、P8S1 `VolcanicTorches`/`SunforgeCenterHint`/`SunforgeCenter` + 销毁清场、P8S2 `AshingBlaze` + 死亡清场、P7S 回归对照）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-27491`）完成全部 `549` 个内置入口独立 Roslyn 编译（含 `HephaistosSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1007` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，dotnet 退出 `-532462766`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
