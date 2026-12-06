# 万魔殿·炼净之狱（零式）P6S & P7S（`20261205-EndwalkerSavageP3`）

原生入口：`Presets/Raids/Entries/HegemoneSavage.cs`（`masterplayer.raid.p6s`，Territory `1084` / CFC `881`）与 `Presets/Raids/Entries/AgdistisSavage.cs`（`masterplayer.raid.p7s`，Territory `1086` / CFC `877`）。模型、目录与时间轴位于 `Presets/Raids/EndwalkerSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`EndwalkerSavageP3` `3/3`）、受影响消费者复验（`EndwalkerSavageP2` `4/4`）、生产 CI 构建与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `P6SHegemone`：`ContentFinderCondition 881` <-> `Territory 1084`，`Primary 0x3A37` / `BNpcName 11381`（辅助体 `0x233C`、方形交换格 `0x3AD9`、`Parasitos 0x3AEB`；`Square(20)` 场地，含 13 个状态组件与 `DarkDome` 共 14 条规则）。`ExtraCastTime`：`30855u`（`Synergy`）为 `0.7f`、`30851u`/`30849u`（`ChorosIxou*`）为 `0.5f`，其余规则 AID 为 `0`。
  - `P7SAgdistis`：`ContentFinderCondition 877` <-> `Territory 1086`，`Primary 0x3A2D` / `BNpcName 11374`（果实 `0x3A2E`/`0x3A2F`/`0x3A30`、牛/鸟/牛头人 `0x3A31`..`0x3A33`、牛连线源 `0x3AD9`、塔 `0x1EB793`、`Helper 0x233C`；128 边形 R20 默认场与三圆形+可变桥面 Clipper 场地，共 23 条规则）。`ExtraCastTime`：`30744u`（`BullishSwipe`）为 `0.5f`、`30753u`（`BoughOfAttisFront`）为 `1.2f`、`30758u`（`BoughOfAttisBack`）为 `0.8f`，其余规则 AID 为 `0`。
- **公共接入**：
  - 扩展 `Presets/Raids/EndwalkerSavage/`（`EndwalkerSavageCatalog.cs`、`BozjaDelubrumTimeline.EndwalkerSavage.cs`、`BozjaEncounter.EndwalkerSavage.cs` 及新增 `BozjaEncounter.P6SHegemone.cs`、`BozjaEncounter.P7SAgdistis.cs`），并新增 `Presets/Raids/Entries/HegemoneSavage.cs` 与 `Presets/Raids/Entries/AgdistisSavage.cs`；`src/Scripting/ScriptManager.cs` 默认启用 `masterplayer.raid.p6s` 与 `masterplayer.raid.p7s`。
  - 接入 `BozjaDelubrumTimeline`、`BozjaEncounter.HeavyFlight.cs`（调用 `ObserveEndwalkerSavageActionTimeline` 传递 `0x11D1` 时间线事件）及 `BozjaEncounter.Output.cs`（P6S/P7S 自定义提示排除及 `BladesOfAttis` `"GTFO from exaflare!"` 归类）。

## 模型合同与关键对齐

- **P6SHegemone**：对齐 `Synergy` 双死刑与扇形死刑提示、`Polyominoid` `MapEffect(1..16)` + 连线 `207` 格子交换与通用 AOE 禁区、`UnholyDarkness`/`DarkAshes`/`DarkSphere`/`PteraIxouSpreadStack` 对齐上游 `CastStackSpread` `raidwideOnResolve=false`（不发伤仅保留 `Agonies` 发伤）、`Exocleaver` 与 `ChorosIxou` 严格按 `actor.Actor.Rotation` 与两段旋转偏移、`PathogenicCells` 限切数字提示、`Transmission`（208/209 蛇/翼连线、2s 预警显示与眩晕时间轴退场）、`AetheronecrosisPredation`（1..4 序+左右侧提示）及 `PteraIxou` `Glossal`/`ChelicResistanceDown` 半场提示与绘制。
- **P7SAgdistis**：对齐 `Border` 于 `BuildP7SAgdistis` 阶段开始时激活、通过 `JeunoClipperHelper.BuildFromRelative` + `RelPolygonContour` 对齐 `MapEffect(0,1,2,6)` 多桥面切场中心迁移与逐比特 `ShapeDistance`、通过 `P7SDefaultArenaData` 内联字段初始化避免静态构造成员序警告（CS8604）；对齐 `DispersedCondensedAero` 分散/分摊与坦克描边、`BladesOfAttis` `spell.Rotation` 方向 8 连 Exaflare 及 `Exaflare.Update()` 一致的 `RebuildP7SBladesCache` 版本缓存、`WindsHoly` 四波滞后 Buff 切换与 `30748u` 推进、`HemitheosAeroKnockback1`/`2` 无导航仅位移/免疫检查及 `ForbiddenFruit1..10`（`0x11D1` 预测、连线剪影、`FF4` 中场引导圈、`FF5` 塔、`FF8` 鸟平台、保留 `FF10` 仅绘制连线 AOE 而不加禁区/提示）。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP3`（`task-27081`）退出 `0`，**3/3 PASS**（Lumina/Bounds+Clipper [1.9s]、P6SHegemone [0.5s]、P7SAgdistis [0.8s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=EndwalkerSavageP2`（`task-27093`）退出 `0`，**4/4 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-27093`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `050666647692F4AA9DD645608CBC04D900640AED6E248BCCD0261EC0726F3D2E`。
  - `ScriptSmoke` `--native-replay=P6SHegemone,P7SAgdistis,P5SProtoCarbuncle`（`task-27098`）退出 `0`：3 项实际 DLL 回放（默认启用、开怪前隔离、P6S `Polyominoid` `MapEffect` + 死亡清场、P7S `Border` + `BladesOfAttis` + `ForbiddenFruit1` `0x11D1` + 死亡清场、P5S 回归对照）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-27098`）完成全部 `548` 个内置入口独立 Roslyn 编译（含 `HegemoneSavage.cs`、`AgdistisSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1006` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，dotnet 退出 `-532462766`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
