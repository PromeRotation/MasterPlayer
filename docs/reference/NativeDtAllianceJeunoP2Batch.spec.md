# 黄金黎明 24 人本《朱诺：第一巡行》P2 家族迁移规格（`A13ArkAngels` / `A14ShadowLord`）

本批次沿用并扩展 `Presets/Alliance/Jeuno/JeunoGeometry.cs`、`BozjaEncounter` / `BozjaScript` / `BozjaZone` 与 `AllianceTrashCatalog`，完成《朱诺：第一巡行（Jeuno: The First Walk）》（`CFC 1015` / `Territory 1248`）后两战（`A13ArkAngels`、`A14ShadowLord`）的原生迁移与离线差分/实际 DLL 专项验收，至此《朱诺：第一巡行》全部四战闭环。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 组件规模 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Alliance.A13ArkAngels.A13ArkAngels` | `Presets/Alliance/Entries/ArkAngels.cs` | `1248` | `1015` | `13640`（方舟天使HM） | `0x4685` | 19 常驻（另状态期 `CriticalReaverRaidwide` / `CriticalReaverEnrage`） |
| `BossMod.Dawntrail.Alliance.A14ShadowLord.A14ShadowLord` | `Presets/Alliance/Entries/ShadowLord.cs` | `1248` | `1015` | `13653`（暗之王） | `0x4657` | 12 常驻 + `Teleport` 分支（另状态期 `TeraSlash`） |

## 2. 关键机制与源差异处理

1. **共享几何与入口注册**：
   - `JeunoGeometry.cs` 在 `JeunoClipperHelper` 新增 `RelRotatedRectContour` / `RelRotatedSquareContour` / `RelRectSEContour` / `RelPolygonContour` / `BuildFromRelative` 及 `JeunoClipperPolygonTemplate`（5 码 `SpatialIndex` 网格，对齐 `AOEShapeCustom` / `SDPolygonWithHolesBase` 浮点距离），并为 `JeunoInvertedRectTemplate` 增加可选 `ExactDir` 以消除 `Atan2`/`SinCos` 往返误差并支持多矩形交集 `JeunoInvertedRectIntersectionTemplate`。
   - `AllianceTrashCatalog.IsScript` 注册 `masterplayer.alliance.ark-angels` 与 `masterplayer.alliance.shadow-lord` 默认启用；入口脚本继承 `BozjaScript(1248, "A13ArkAngels")` 与 `BozjaScript(1248, "A14ShadowLord")`。
   - `BozjaEncounter.Virtue.cs`（`ConvertNavigation`）与 `tests/BozjaRegression.DtAllianceA35A22A23.cs`（`AssertZonesParity`）接入 `IsShadowLord && zone.Join != null && !zone.Goal` 的 `BozjaVirtueTowerGeometry` 转换（`MathF.Sqrt(2) * radius` 覆盖 `125..175` 方形采样子空间），与 `BozjaScript.cs:397` 生产导航路径一致。
   - `BozjaRegression.Cll3.cs:138` 启用 `Native.IsArkAngels || Native.IsShadowLord` 的 `8..63` 联盟队伍槽位恢复，并为 `IsShadowLord` 使用 `.ResetComp<C>()` 导致的组件顺序重排按名称排序比对组件集合。

2. **`A13ArkAngels`（19 常驻 + 2 状态期）**：
   - 客户端校验 59 个 AID（对齐 `41067`/`41068` 的 `ExtraCastTime100ms=5`）及状态 `4192..4194`、`4196`。
   - 对齐 `DecisiveBattle`（`4192..4196` 分配目标、非分配降为 `-2`）、`ArkShield` 存活时 `BossHM` 降为 `-2` 与 `BozjaScript.cs:2365` `ArkAngelsTargetPriority` 适配、`ArenaChange`（`41078` + `ENVC 0x00/0x00020001u` 缩至 `25f`）、`Cloudsplitter`、`TachiYukikaze/Gekko/Kasha`、`ConcertedDissolution` / `LightsChain` / `CrossReaver` 三连锁序列、`Meteor`（`"Interrupt!"` 提示不自动打断）、`Utsusemi`（293 连线 10 码风筝圈与 `"Kite the add!"`）、`HavokSpiral`（`Icon 167/168` ±30° 旋转、8 跳与三段 `BozjaExaflarePublication`）、`SpiralFinish`（多边形击退投影 + 免疫）、`Dragonfall`（249 连线、`LindwurmQuantized`、8 码 `Join` 与 `41087` `ForbiddenMask`）、`Guillotine`（0.6f 延迟与终点补帧）、`DominionSlash`（`0x1EBCC7` 宝珠 6 码）、`Rampage`、`Raiton`（`GlobalHints` `"Raidwide"`）、`ArroganceIncarnate`（`Icon 305` / `5.8f` / `UniformStack` 24 人）。

3. **`A14ShadowLord`（12 常驻 + `Teleport` 分支 + 状态期 `TeraSlash`）**：
   - 客户端校验 71 个 AID（对齐 `40766/40767/40772/40773/42020..42023/40789=10`、`40795/40787=5`）。
   - 对齐 `Teleport` 阶段退出移除、`UmbraSmash`（四方双排与单排推进 Exaflare）、`Implosion`、`GigaSlash`（两连/入夜三连扇形与中圈安全孔）、`CthonicFury`（`40778` 切至 `ComplexBounds` 四圆+四桥、`40779` 恢复 `DefaultArena Circle 30f`）、`BurningCourtMoatKeepBattlements`（`40780..40783` 保留原始 `spell.Rotation`、`40783` 中心方孔多边形）、`DarkNebula`（对齐上游 `-135f.Degrees().ToDirection()` / `-45f.Degrees().ToDirection()` 一元负号优先级与 `ExactDir`、单施法 `JeunoInvertedRectIntersectionTemplate` 与双施法单线）、`DamningStrikes`（24 人 8 人塔、`40792/41110/41111` Effect `ForbiddenMask` 传递与 `"GTFO from tower!"` 优先提示）、`EchoesOfAgony`（`Icon 545`、9.2s、5 击 `41900` 清除、24 人分摊）、`BindingSigil`（1s 截止窗口 + `41514` 队列出队）、`UnbridledRage`（`Icon 471` 直线死刑引导扇区与 `40808` 清除）、`DoomArc` 与 `DarkNova`。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-alliance-jeuno-p2-20261204/client-query/client-query.csproj` → `.tmp/dt-alliance-jeuno-p2-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.DtAllianceJeunoP2.cs`）：
  - `--filter="ArkAngels"` → `.tmp/dt-alliance-jeuno-p2-20261204/model-ark-angels.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="ShadowLord"` → `.tmp/dt-alliance-jeuno-p2-20261204/model-shadow-lord.log` 退出 `0`，`PASS: 2 regression scenarios`。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-alliance-jeuno-p2-20261204/build01.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`DE7394C0C3BED772F5C4D637E405AA07D044DC2B03C88900DD080DCF4FDF6208`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtAllianceJeunoP2.cs`）：
  - `--native-replay=ArkAngels,ShadowLord,Prishe` → `.tmp/dt-alliance-jeuno-p2-20261204/replay-jeuno-p2.log` 退出 `0`，输出 `PASS production Prishe`、`PASS production ArkAngels`、`PASS production ShadowLord`。
  - `--scripts-only` → `.tmp/dt-alliance-jeuno-p2-20261204/scripts-only.log` 全部 `488` 个内置入口输出 `PASS independent script compilation`（含 `ArkAngels.cs` 与 `ShadowLord.cs`；随后在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行家族增量与定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
