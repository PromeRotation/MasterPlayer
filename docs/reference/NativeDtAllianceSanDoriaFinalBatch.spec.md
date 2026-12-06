# 黄金黎明 24 人本桑多利亚：第二巡行收尾家族迁移规格（`FaithboundKirin` / `Ealdnarche`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` / `SanDoriaKnockbackGeometry` 基础设施上完成《桑多利亚：第二巡行》剩余 2 个 Boss（共 46 个 BMR 组件），经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证通过，`CFC 1058` / `Territory 1304` 全部源模块至此迁移收口。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Alliance.A21FaithboundKirin.A21FaithboundKirin` | `Presets/Alliance/Entries/FaithboundKirin.cs` | `1304` | `1058` | `14053`（信仰之麒麟） | `0x493C` | 23 |
| `BossMod.Dawntrail.Alliance.A24Ealdnarche.A24Ealdnarche` | `Presets/Alliance/Entries/Ealdnarche.cs` | `1304` | `1058` | `14086`（埃尔德纳修） | `0x460F` | 23 |

## 2. 关键机制与源差异处理

1. **共用几何与基础设施**：
   - `Presets/Alliance/SanDoria/SanDoriaKnockbackGeometry.cs` 新增 `SanDoriaInvertedCircleTemplate/Geometry`（反向圆精确 SDF 导航）与 `SanDoriaTornadoPullTemplate/Geometry`（`TornadoPull` 16 码聚拢+`TornadoFlareBurst` 6 码落点危险区+中心瓦片 9 码并集交集判定）；接入 `BozjaZone.Distance`。
   - `Presets/Alliance/Trash/AllianceTrashCatalog.cs` 注册 `masterplayer.alliance.faithbound-kirin`、`masterplayer.alliance.ealdnarche` 默认启用；`BozjaEncounter.cs` 与 `BozjaScript.cs` 接入两作渲染/绘制、`EaldBaitOutlines`、`EaldMovements`、`EaldLevinSources` 与 `KirinDrawEnemies`（`0x4A21`/`0x4A20`）。

2. **`A21FaithboundKirin` (`FaithboundKirin`, 23 组件)**：
   - 对齐客户端 5 个非零 `ExtraCastTime100ms` 动作（`44437=6`, `44453=6`, `44448=6`, `44426=35`, `44423=10`）。
   - `ArenaChanges` 对齐 `KirinDefaultArena`（60 边 R29.5）、`ByakkoArena`（8 墙 Clip + `ClipperOffset(-0.5f, Round)`，含 NW `5f, 2.5f`）、`RectArena`（含 `0x46:0x00200010u` 预告 AOE 轮廓）与 `SuzakuArena`。
   - `DeadlyHold`（`0x52` 时快照 64 槽坦克与 NPC `Oid != 0` 踩塔权限）、`Bury`（`SID 4618` → `Effect 44479`）、`Shockwave`（`0x46` + `Effect 44480` 第 2/6 次续钟）、`KirinCaptivator`（`TimedCastHint` `"Enrage! {remaining:f1}s left"`）、`MoontideFont`（1 秒分组窗口）、`MidwinterMarchNorthernCurrent`（阶段 0 内圈+15 码反向圆）、`EastwindWheel`（4 次 Effect 退队）、`SynchronizedStrikeSmite`（左右雕臂 `0x4942`/`0x4941` 延迟解析与角度突变 `Danger` 标记）、`Wringer`、`StrikingSmiting` 通过源差分。

3. **`A24Ealdnarche` (`Ealdnarche`, 23 组件)**：
   - 对齐客户端 7 个非零 `ExtraCastTime100ms=10` 动作（`44369/44397/44371/44380/44407/44405/44402`）。
   - `ArenaChanges` 对齐 `0x1A..0x22` 缺失格与 `count is 2 or 3` 跳过逻辑及 `QuakeFreeze` 切格。
   - `UranosCascade`（`"Tankbuster cleave"` 全局提示、个人躲避/引导与伤害）、`EmpyrealVortexRW`（+1s 与 5 次 `44399`）、`Sleepga`、`Sleep`（`SID 3466`）与 `Paralysis`（`SID 3463` — **仅提示 parity，绝不自动按 `Esuna` / `Warden's Paean`**）。
   - `GaeaStream`（Future+Imminent 显式 `Colors.AOE`/`Colors.Danger` + `"GTFO from exaflare!"` 仅 Imminent 导航）、`OmegaJavelinSpread`（`Icon 466` + `7f` 导航 + `"GTFO from spreads!"` + `44381`）、`StellarBurst`（`Icon 608` + 目标 `Join(2.5f)` / 他人 `SanDoriaInvertedCircleTemplate(5f)` + `"Stack!"` 零 `PredictedDamage` + `44404`）、`Duplicate`（`0x24` P2 与 `0x2C..0x3D` 十字/单格）、`FloodConcentric`（4 段同心）、`Tornado`（`0x493B` `RenderFlags==0` 胶囊 `default` 时钟与四档时长+圆障碍+`"GTFO from voidzone!"`）、`TornadoPull`（`SanDoriaTornadoPullTemplate` + 16 码聚拢线投影，不自动防击退）、`OrbitalLevin`（`TetherId=6` `"Kite the add!"` 与死亡清理）通过源差分。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-alliance-a21-a24-20261204/client-query/ClientQuery.csproj` → `.tmp/dt-alliance-a21-a24-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.DtAllianceA21A24.cs`）：
  - `--filter="FaithboundKirin"` → `.tmp/dt-alliance-a21-a24-20261204/model-kirin.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `--filter="Ealdnarche"` → `.tmp/dt-alliance-a21-a24-20261204/model-ealdnarche.log` 退出 `0`，`PASS: 3 regression scenarios`。
- 生产构建：`dotnet build C:\Users\xiaos\Documents\GitHub\MasterPlayer\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-alliance-a21-a24-20261204/build01.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`0C098E2D8A002DFD4AE531A20557CD9510A22B05EDD5B502A32E546BC7E659C6`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtAllianceA21A24.cs`）：
  - `--native-replay=FaithboundKirin,Ealdnarche,Kamlanaut,AlZahbi` → `.tmp/dt-alliance-a21-a24-20261204/replay-a21-a24.log` 退出 `0`，显式输出 `PASS production FaithboundKirin`、`PASS production Ealdnarche`、`PASS production Kamlanaut`、`PASS native AlZahbi actual DLL sixteen source components`。
  - `--scripts-only` → `.tmp/dt-alliance-a21-a24-20261204/scripts-only.log` 全部 `481` 个内置入口输出 `PASS independent script compilation`（后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
