# 黄金黎明 24 人本《朱诺：第一巡行》P1 家族迁移规格（`A11Prishe` / `A12Fafnir`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` 与新共享几何单元 `Presets/Alliance/Jeuno/JeunoGeometry.cs` 上，完成《朱诺：第一巡行（Jeuno: The First Walk）》（`CFC 1015` / `Territory 1248`）前两战（`A11Prishe`、`A12Fafnir`，共 33 个常驻激活 BMR 组件 + `A12Fafnir` 1 个状态期 `CastCounterMulti`）的原生迁移与离线差分/实际 DLL 专项验收。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 实际常驻组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Alliance.A11Prishe.A11Prishe` | `Presets/Alliance/Entries/Prishe.cs` | `1248` | `1015` | `13351`（遥远的咒缚 普利修） | `0x4673` | 12 |
| `BossMod.Dawntrail.Alliance.A12Fafnir.A12Fafnir` | `Presets/Alliance/Entries/Fafnir.cs` | `1248` | `1015` | `13662`（法芙尼尔） | `0x41E5` | 21（另有 1 个状态机过渡计数器 `HurricaneWingRaidwide`） |

## 2. 关键机制与源差异处理

1. **共用 `JeunoGeometry.cs` 与默认启用**：
   - 新增 `Presets/Alliance/Jeuno/JeunoGeometry.cs`：`JeunoInvertedPolygonTemplate`（对齐上游 `SDPolygonWithHolesBase.DistanceInverted` 5 码 `SpatialIndex` 网格过滤及浮点精度）、`JeunoInvertedRectTemplate`（`MathF.SinCos` 匹配 `SDInvertedRect`）、`JeunoArcCapsuleTemplate`（精确圆弧胶囊 `Distance`/`Contains` 匹配 `SDArcCapsule`）及 `JeunoClipperHelper`，均接入 `BozjaZone` 与 `BozjaCast`。
   - `AllianceTrashCatalog.IsScript` 注册 `masterplayer.alliance.prishe` 与 `masterplayer.alliance.fafnir` 默认启用；两个入口脚本 `[MechanicScript]` 与基类调用使用字面量 `1248` 以通过 `--scripts-only` 独立 Roslyn 编译。

2. **`A11Prishe`（12 组件）**：
   - 客户端校验 30 个 AID（对齐 10 项非零 `ExtraCastTime100ms`：`40936/40937/40938/40962/40948=10`、`40945=15`、`40950/40951/40952=16`、`40956=5`）及 `SID 3517`。
   - 对齐 `ArenaChanges` 与 `CrystallineThornsHint`（`ENVC 00020001`/`02000100` 预告与 `00200010`/`08000400` 多边形安全区切换、`00080004`/`00800004` 复位 `Square 35f`）、`BanishStorm`（`UpdatePrishe()` 按行数与版本号缓存 `BozjaExaflarePublication` 以对齐 `Exaflare.Update()` 未来时钟缓存）、`Explosion`（1s `Risky`/非首项 `Danger` 切分）、`KnuckleSandwich`（次级 `Donut` 内圈延迟变红及 `SanDoriaInvertedCircleTemplate(innerRadius + 2f)`）、`AsuranFists`（`EAnim 0x00100020u` 更新绘制/提示/伤害 `Origin` 而不改动初始施法 `NavOrigin` 解析圆、`MinSoakers=MaxSoakers=24` 塔提示分支）、`AuroralUppercut` / `AuroralUppercutHint`（12/25/38 码多边形击退投影 + `BozjaScript` 补齐落点三角 `ProjectedActor`，`SID 3517` 失活清除）、`Holy` 与 `NullifyingDropkick`（`AlthykTank` 分摊极性 `!otherTank` / `!inAoe` 与非坦规避区）。

3. **`A12Fafnir`（21 常驻组件 + 状态期 `HurricaneWingRaidwide` 计数器）**：
   - 客户端校验 57 个 AID（对齐 7 项非零 `ExtraCastTime100ms`：`40811/40855=10`、`40814=11`、`40816=12`、`40845/40847=14`、`40817=25`）。
   - 对齐起始 `Circle 34.5f` → `DarkMatterBlast` 收缩至 `DefaultArena Circle 30f` → `DragonBreath EAnim 0x00010002u` 切至 `FireArena Circle 16f` 并压制 `Touchdown`（保留 `actor.Cast.Rotation ?? 0f`）→ `EAnim 0x00040008u` 解除 `DragonBreath`、释放 `Touchdown` 并触发每秒 `30°` 旋转 `Circle(16) ∪ Cone(30)` 场地展开恢复；`BalefulBreath`（`Icon 568` + 3 次 `40853` 结束 + 直线分摊提示/Join/避让）、`SharpSpike`（`Icon 342` + `40856` 清除）、`HurricaneWingRW`（`2.7d` 延迟 + `GlobalHints` `"Raidwide x9"` + `40818` 清除）、`HurricaneWingAOE`（4 层同心圆环排序）、`Whirlwinds`（大小旋风 `JeunoArcCapsuleTemplate` / `BozjaCapsuleTemplate` + `TemporaryObstacles` 半径 10/4 隔离 + `Timeline 0x1E39`/`0x1E3C` 清除）及 `Darter`（`0x41E9` 优先目标 `1` 与绘制）。`HurricaneWingRaidwide` 在源中为纯状态机计数辅助组件 `CastCounterMulti`，不常驻挂载且无输出，未计入常驻 `ActiveRules`。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-alliance-jeuno-p1-20261204/client-query/client-query.csproj` → `.tmp/dt-alliance-jeuno-p1-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.DtAllianceJeunoP1.cs`）：
  - `--filter="Prishe"` → `.tmp/dt-alliance-jeuno-p1-20261204/model-prishe.log` 退出 `0`，`PASS: 2 regression scenarios`。
  - `--filter="Fafnir"` → `.tmp/dt-alliance-jeuno-p1-20261204/model-fafnir.log` 退出 `0`，`PASS: 2 regression scenarios`（`AssertWhirlwindsParity` 严格分别校验 `ForbiddenZones` 与 `TemporaryObstacles`）。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-alliance-jeuno-p1-20261204/build02.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`8B6C8F14DDEA23DF81E4BF7DB95F35FC2DE29E96CB7CD584F3FEF3916F175648`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtAllianceJeunoP1.cs`）：
  - `--native-replay=Prishe,Fafnir,Kamlanaut` → `.tmp/dt-alliance-jeuno-p1-20261204/replay-jeuno-p1.log` 退出 `0`，显式输出 `PASS production Kamlanaut`、`PASS production Prishe`、`PASS production Fafnir`。
  - `--scripts-only` → `.tmp/dt-alliance-jeuno-p1-20261204/scripts-only.log` 全部 `486` 个内置入口输出 `PASS independent script compilation`（含 `Prishe.cs` 与 `Fafnir.cs`；后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行家族增量与定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
