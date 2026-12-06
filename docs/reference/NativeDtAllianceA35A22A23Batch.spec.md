# 黄金黎明 24 人本终战与桑多利亚巡行家族迁移规格（`ShinryuParadox` / `UltimaOmega` / `Kamlanaut`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` / `SanDoriaKnockbackGeometry` 基础设施上连续完成 3 个黄金黎明 24 人联盟副本 Boss（共 57 个 BMR 组件），经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证通过。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Alliance.A35ShinryuParadox.A35ShinryuParadox` | `Presets/Alliance/Entries/ShinryuParadox.cs` | `1368` | `1117` | `14729`（神龙） | `0x4D92` | 25 |
| `BossMod.Dawntrail.Alliance.A22UltimaOmega.A22UltimaOmega` | `Presets/Alliance/Entries/UltimaOmega.cs` | `1304` | `1058` | `14231`（以众畏我 阿尔蒂玛） | `0x4919` | 15 |
| `BossMod.Dawntrail.Alliance.A23Kamlanaut.A23Kamlanaut` | `Presets/Alliance/Entries/Kamlanaut.cs` | `1304` | `1058` | `14043`（卡姆拉纳特） | `0x48F8` | 17 |

## 2. 关键机制与源差异处理

1. **共用几何与基础设施**：
   - `Presets/Alliance/SanDoria/SanDoriaKnockbackGeometry.cs` 实现 `SanDoriaRectKnockbackTemplate/Geometry`（固定方向击退 AABB 检测）、`SanDoriaPolygonKnockbackTemplate/Geometry`（`Center` 相对坐标系离源击退多边形判定，不截断外围危险区域）及 `SanDoriaClipperPolygonTemplate`（`Polygon.ToArenaGeometry` 与 5 码 `SpatialIndex` 网格过滤 `Distance`，保留空网格 `MathF.Sqrt(float.MaxValue)`）；并接入 `BozjaZone.Distance`。
   - `Presets/Alliance/Trash/AllianceTrashCatalog.cs` 注册 `masterplayer.alliance.shinryu-paradox`、`masterplayer.alliance.ultima-omega`、`masterplayer.alliance.kamlanaut` 默认启用；`ClearUltimaOmega` / `ClearKamlanaut` 增加实例守卫，避免跨 Boss 误覆写 `Arena` / `Center`。
   - `BozjaScript` 接入 `ShinryuSpecialMode` 诊断与目标优先级、`UltimaMovements` 投影与 `HasUltimaOmegaDrawing`、`KamlanautProjectedMarker` / `KamlanautPrincelyRects` / `KamlanautMovements` 绘制。

2. **`A35ShinryuParadox` (`ShinryuParadox`, 25 组件)**：
   - 对齐客户端 10 个非零 `ExtraCastTime100ms=10` 动作及 float 延迟精确激活窗口（`6.3f`/`5.3f`/`6.1f`/`2.1f`）。
   - `AtomicTailArena` 对齐 26 顶点中心空洞（`CurveApprox.Circle(6f, 0.05f)`）；`FloorAOE` 对齐 `CastFinishAt` 与高度层判断；`AtomicRay` 在原实现漏清 `_aoes` 的背景下按源独立位置去重并于 `49165` 清空。
   - `VortexStayMove` / `VortexLook` / `VortexNoLook` / `DarkNova` / `Burst` / `CosmicFlame` / `SuperNova`（遵循源 `stackMask != mask` 无 `PredictedDamage` 语义）/ `CelestialTrail`（64 槽状态 `2852` 禁踩塔）与双 Boss 击杀（`Primary` + `0x4D96`）均通过源差分。

3. **`A22UltimaOmega` (`UltimaOmega`, 15 组件)**：
   - 对齐 `Antimatter`（`Tankbuster` 全局提示）、`OmegaBlaster` 双读条排序与 5 码位移、`EnergyRay` 镜面反射查表与 `ActionEffect` FIFO 退队。
   - `CitadelSiege` 切换主副双台（Arena 1 分段缩窄及跨台 Goal / `SafeFromAOE` 提示、Arena 2 切换与 `UpdateUltimaArenaForViewer` 视角随动）；`TractorBeam` 精确对齐 `Kind.DirBackward`（`Rotation + 180f * DegToRad`）与垂直距离 `minDistance: -5f` 截断。

4. **`A23Kamlanaut` (`Kamlanaut`, 17 组件)**：
   - 对齐 3 个客户端 `ExtraCastTime100ms`（`44219=8`, `44907=10`, `45066=10`）；`KamlanautCatalog.Definition.Arena` 直接复用 128 边形 `KamlanautP1Arena`。
   - `ArenaChanges` 对齐 P1/P1Donut/P2/P2Bridges/P2BridgesDonut 切换（`ScaleFactor: 1.15f` 半径缩放）及相对 `Clipper64` `BuildKamlanautTransitionPoly` 过渡多边形；`LightBladeIllumedEstoc` 保留 2 读条时跳过 `riskyWithSecondsLeft` 导致的既有 `Risky` 状态；`SublimeEstoc`（Timeline `0x2488`）、`TranscendentUnion`（`Raidwide x7`）、`ShieldBash` 与 `PrincelyBlow` / `PrincelyBlowKB`（`Raycast` 落点投影，绝不自动按防击退）通过源差分。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-alliance-a35-a22-a23-20261204/client-query/ClientQuery.csproj` → `.tmp/dt-alliance-a35-a22-a23-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.DtAllianceA35A22A23.cs`）：
  - `--filter="ShinryuParadox"` → `.tmp/dt-alliance-a35-a22-a23-20261204/model-shinryu.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `--filter="UltimaOmega"` → `.tmp/dt-alliance-a35-a22-a23-20261204/model-ultima.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `--filter="Kamlanaut"` → `.tmp/dt-alliance-a35-a22-a23-20261204/model-kamlanaut.log` 退出 `0`，`PASS: 3 regression scenarios`。
- 生产构建：`dotnet build C:\Users\xiaos\Documents\GitHub\MasterPlayer\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-alliance-a35-a22-a23-20261204/build02.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`CBDADB99A03F9A91DFFA2B0ACEAC81BF790EFABE0B4A37867B99A39437DD6BB0`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtAllianceA35A22A23.cs`）：
  - `--native-replay=ShinryuParadox,UltimaOmega,Kamlanaut,AlZahbi` → `.tmp/dt-alliance-a35-a22-a23-20261204/replay-a35-a22-a23.log` 退出 `0`，显式输出 `PASS production ShinryuParadox`、`PASS production UltimaOmega`、`PASS production Kamlanaut`、`PASS native AlZahbi actual DLL sixteen source components`。
  - 注：先行全选 `AllianceTrash` 时，`ShinryuParadox`/`UltimaOmega`/`Kamlanaut` 与 `Compound..Naldthal` 均通过，随后在既有无关 `NativeDungeonReplayMenphina.cs:329`（7 参数反射调用已含第 8 个可选 `targets` 参数的 `BozjaRegion.Effect`）抛出 `TargetParameterCountException`，按范围约定未修改无关历史测试。
  - `--scripts-only` → `.tmp/dt-alliance-a35-a22-a23-20261204/scripts-only.log` 全部 `479` 个内置入口输出 `PASS independent script compilation`（后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
