# 黄金黎明普通 Raid 家族迁移规格（`VampNormal` / `SugarNormal` / `DaringNormal`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` 基础设施上连续完成 3 个 Dawntrail 普通难度 8 人 Raid（共 54 个 BMR 组件），并经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | 副本名 / 主目标 (`BNpcName`) | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Modules.Dawntrail.Raid.M09NVampFatale.VampFatale` | `Presets/Raids/Entries/VampNormal.cs` | `1320` | `1068` | 阿卡狄亚登天斗技场 重量级1 / 致命美人 (`14300`) | `0x4ADC` | 20 |
| `BossMod.Dawntrail.Raid.M06NSugarRiot.M06NSugarRiot` | `Presets/Raids/Entries/SugarNormal.cs` | `1258` | `1021` | 阿卡狄亚登天斗技场 中量级2 / 狂热糖潮 (`13822`) | `0x4799` | 13 |
| `BossMod.DawnTrail.Raid.M10NDaringDevils.M10NDaringDevils` | `Presets/Raids/Entries/DaringNormal.cs` | `1322` | `1070` | 阿卡狄亚登天斗技场 重量级2 / 炽红 (`14370`) + 深蓝 | `0x4B53` | 21 |

## 2. 关键机制与源差异处理

1. **`M09NVampFatale` (`VampNormal`)**：
   - 客户端 `Action.ExtraCastTime100ms` 非零项：`45886`（全场杀伤）= `49`（`4.9s`）、`45892`（贪欲无厌）= `22`（`2.2s`）、`45917`（粗暴之雨）= `12`（`1.2s`），其余 24 个动作均为 `0`。`BozjaEncounter.VampExtraCastTime` 仅对 M09N 按此表补偿 `Advance` 的 `RawElapsed` 夹紧上界（对应源 `ActorState.AdjustedTotalTime`），不改写其他遭遇。
   - `ArenaChanges` 处理 `MapEffect`（`0x00`/`0x10`）缩宽/还原矩形与圆形场地，同时 `45877` 与 `DeadWake` 共同分发：仅 `Artillery` 规则缩短场地长度与中心 Z（前 3 次生效），`DeadWake` 保留自身 AOE 完成清理。
   - `BrutalRain`（图标 `305`）支持 `0` 延迟堆叠、`45917` 首次清栈，以及空队列递增计数器与死亡清理。
   - **上游 `EventState == 7` 空数组缺陷**：源 `NeckBiter`（`0x4AE5`）与 `CoffinMaker`（`0x4AE6`）在固定数组计数与 `EventState != 7` 过滤之间未缩容，遇到 `EventState == 7` 会抛出 `NullReferenceException`。MP `VampVoidzones` 先按 `EventState != 7` 过滤再构造几何与 4 段扩张+半径 3 障碍物，避免空引用（已有单独原生行为测试覆盖）。

2. **`M06NSugarRiot` (`SugarNormal`)**：
   - `RiverArena` 多边形与 `RiverAOE` 由 `SugarNormalArena` 使用 `Clipper64` 与原顶点构造，并在实例级 `SugarRiverTemplate(Origin, Inverted)` 持有反转状态，消除上游 `SugarRiotSharedBounds.RiverAOE.InvertForbiddenZone` 静态可变字段的跨会话串扰。
   - `SugarRiverTemplate.ContainsPoint` 与 `AOEShapeCustom.Check` 对齐（不随反转翻转可视化包含判定），`SugarRiverTemplate.Distance` 复现上游 5 码 `SpatialIndex` 网格的 `SDPolygonWithHolesBase.Distance / DistanceInverted` 精确距离。
   - `ArenaChanges` 在 `TasteOfFire`（`42588`）下输出 `Risky = true, SafeColor = true` 与反转禁区，仅在 `SugarHints` 中给出 `"Be inside river!"`。
   - `SugarWantJump` 跨越 `SugarNormalArena` 6 条 `JumpEdge` 的自动跳跃请求仅在 `!IsReplay && EnableSmartMovement && MovementAllowed` 时驱动 `sugarJumpControl`；回放隔离仅保留规划/边界更新，不触发任何实时输入或移动。
   - 完整实现 `SingleDoubleStyle`（`319`/`320`/`324` 连线及 `0x479C` 重定向）、`WarmBomb`/`CoolBomb` 动态引导、`PuddingParty`（首轮 5 击清、后续 6 击清）、`Quicksand` 与 `Highlightning`（`0x479E` 出生及移动角度映射）。

3. **`M10NDaringDevils` (`DaringNormal`)**：
   - 双 Boss 机制：延迟绑定 `daringDeepBlue`（`0x4B54`）按 `BMR` 原绘制顺序优先于 `Primary`（`0x4B53`）输出敌人列表；仅当红/蓝双 Boss 均死亡或销毁时结束遭遇。
   - `HotImpact` 共享坦克死刑（6 码）、`DeepImpact`（读条后延续至 `ActionEffect(46465)`）、`CutbackBlaze`（图标 `664` 引导 60 度扇形并在 `46479` 转持续地形）、`AlleyOopInfernoPuddles`、`AlleyOopMaelstromSequential`（30 度 `46495` 优先于 15 度 `46496`，支持 `Finish` 与销毁清理）、`HotAerial`（1.5 秒激活延迟）、`Pyrotation`（图标 `659` 分摊与 `46473` 清栈+落水坑）、`InsaneAirSnaps`（`0x4AE7` + 状态 `4974`/`4975` + 图标 `651`/`665`，按 `46506`/`46505` 分别清理并落地持久扇形）及 `DiversDare`/`DiversDareBlue`（`46466`/`46467`）清场。
   - `SickSwellKB` 基础组件保留 10 码显示与危险提示，定制导航 `DaringKnockbackTemplate` 使用 15 码击退位移与 9 码火焰落点并集构造精确可站立方形补集，覆盖免疫状态（160）与多波方向投影。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-normal-raids-20261204/client-query/ClientQuery.csproj` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`）：
  - `dotnet run --project "..\..\tests\MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter="VampNormal"` → 退出 `0`，`PASS: 3 regression scenarios`（`.tmp/dt-normal-raids-20261204/model-vamp.log`）。
  - `--no-build -- --filter="SugarNormal"` → 退出 `0`，`PASS: 3 regression scenarios`（`.tmp/dt-normal-raids-20261204/model-sugar.log`）。
  - `--no-build -- --filter="DaringNormal"` → 退出 `0`，`PASS: 3 regression scenarios`（`.tmp/dt-normal-raids-20261204/model-daring.log`）。
- 生产构建：`dotnet build "..\..\MasterPlayer.csproj" -p:CI=true` → `.tmp/dt-normal-raids-20261204/build02.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`C7367A1CEB2DD31A1EC25D5B87E75CE600AF499054309131DCC17335763E5F08`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`）：
  - `--scripts-only` 独立编过全部 `470` 个内置入口（`.tmp/dt-normal-raids-20261204/scripts-only.log` 中 470 条 `PASS independent script compilation`；后续因既有 Territory `932` `Ardbert`/`FadedMemories` 并存冲突在 `RunFaded` 第 14 行 `Single()` 中止，与本批次无关未触碰）。
  - `--native-replay=VampNormal,SugarNormal,DaringNormal` → `.tmp/dt-normal-raids-20261204/replay-dt-normal-raids.log` 退出 `0`，显式输出 `PASS production VampNormal`、`PASS production SugarNormal`、`PASS production DaringNormal`。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、未提交或部署。
