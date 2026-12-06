# 黄金黎明 24 人本风之第三巡行家族迁移规格（`Shantoto` / `AlexanderA32` / `Promathia`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `AllianceTrashCatalog` / `WindurstSafeWallGeometry` 基础设施上连续完成黄金黎明 24 人联盟副本（`Territory=1368`, `CFC=1117`）剩余全部 3 个 Boss（共 57 个 BMR 组件），经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证通过。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Dawntrail.Alliance.A30Shantoto.A30Shantoto` | `Presets/Alliance/Entries/Shantoto.cs` | `1368` | `1117` | `14778` | `0x4D9F` | 19 |
| `BossMod.Dawntrail.Alliance.A32Alexander.A32Alexander` | `Presets/Alliance/Entries/AlexanderA32.cs` | `1368` | `1117` | `14529` | `0x4D5C` | 18 |
| `BossMod.Dawntrail.Alliance.A34Promathia.A34Promathia` | `Presets/Alliance/Entries/Promathia.cs` | `1368` | `1117` | `14779` | `0x4DEE` | 20 |

## 2. 关键机制与源差异处理

1. **共用几何与基础设施**：
   - `Presets/Alliance/Windurst/WindurstSafeWallGeometry.cs` 实现 `WindurstSafeWall`、`WindurstSafeWallKnockbackTemplate/Geometry`、`WindurstInvertedConeTemplate/Geometry`、`WindurstKnockbackHelper` 与 `WindurstArenaHelper`，对齐源 `KnockbackAgainstSafewalls` 射线投影与内壁拦截判定。
   - `Presets/Alliance/Trash/ThaliakTriConeTemplate.cs` 增加可选 `HalfAngleRadians`（默认 30 度，复用 `SDTri` 等腰三角形判定并保留 `Thaliak` 既有一致性）。
   - `BozjaScript` 接入 `ShantotoProjectedMarker`、`PromathiaProjectedMarker`、`RenderFlags` 变动监听、64 槽位团队数据与 `IsAlexanderA32` / `IsPromathia` 规划目标提示（保持 `Invincible` 仅作低优先级与提示，不扩大攻击禁止）。

2. **`A30Shantoto` (`Shantoto`, 19 组件)**：
   - 完整迁移读条 AOE（按完整宽度传参 `RayRectangleTemplate.Symmetric(width, length)`）、连续击退 / 安全墙投影、点名引导与全屏伤害提示。
   - 修复初始 `InfernalDeliveranceTower` 的 `TowerMinSoakers`/`TowerMaxSoakers` 与 `Aoe` 规则类型对齐问题。

3. **`A32Alexander` (`AlexanderA32`, 18 组件)**：
   - `DivineSpear` 通过带 `HalfAngleRadians` 的 `ThaliakTriConeTemplate` 对齐 `SDTri` 几何。
   - `DivineArrowCone` 对齐 `.67f` 时刻序列与 `Icon(691)` 触发；`DivineArrowLines` / `ImpartialRuling` 与源 `GroupedFinish: true`、`ExpectedNumCasters = 6 / 1`（无额外危险颜色）对齐；`DivineBolt` 对齐 `BaitAway` 个人 `FanTemplate` 禁区与 `"Tankbuster cleave"` 全局提示。

4. **`A34Promathia` (`Promathia`, 20 组件)**：
   - `ArenaChanges` (`50343` / `MapEffect 0x0C:0x00080004`) 精确建模三平台菱形拼接区域（中心空洞剔除）与恢复默认 25 码圆场。
   - `WheelofImpregnability`（`50321` 开 / `50323` Effect 关）、`BastionOfTwilight`（`50322` 开 / `50324` Effect 关）、`WindsOfPromyvion`（`Icon 689/690` `GenericRotatingAOE(maxShownAOEs = 2)` 与 `RenderFlags == 16384` 清零）、`EmptySeed`（`WindurstInvertedConeTemplate` 安全锥区与 8 面安全墙击退投影、`shapeDistance.Distance <= 1e-5f` 对齐）。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-alliance-a30-20261204/client-query/ClientQuery.csproj` → `.tmp/dt-alliance-a30-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.DtAllianceWindurst.cs`）：
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="Shantoto"` → `.tmp/dt-alliance-a30-20261204/model-shantoto.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="AlexanderA32"` → `.tmp/dt-alliance-a30-20261204/model-alexander.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="Promathia"` → `.tmp/dt-alliance-a30-20261204/model-promathia.log` 退出 `0`，`PASS: 3 regression scenarios`。
  - `dotnet run --project C:\Users\xiaos\Documents\GitHub\MasterPlayer\tests\MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="Thaliak"` → `.tmp/dt-alliance-a30-20261204/model-thaliak.log` 退出 `0`，`PASS: 11 regression scenarios`。
- 生产构建：`dotnet build C:\Users\xiaos\Documents\GitHub\MasterPlayer\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-alliance-a30-20261204/build02.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`3242E3AD5FE023C1247805B138C8A263529943148E8E0DBB73AF43C3875F0F5D`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayDtAllianceWindurst.cs`）：
  - `--native-replay=Shantoto,AlexanderA32,Promathia,AlZahbi` → `.tmp/dt-alliance-a30-20261204/replay-windurst.log` 退出 `0`，显式输出 `PASS production Shantoto`、`PASS production AlexanderA32`、`PASS production Promathia`、`PASS native AlZahbi actual DLL sixteen source components`。
  - `--scripts-only` → `.tmp/dt-alliance-a30-20261204/scripts-only.log` 全部 `476` 个内置入口输出 `PASS independent script compilation`（后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
