# 黄金黎明多变异闻迷宫《深读商客奇谭》家族迁移规格（`Ad01Pari` / `Ad01Darya` / `Ad01Sword`）

本批次在共用 `BozjaEncounter` / `BozjaScript` / `MerchantsTale` 基础设施上完成《深读商客奇谭（Another Merchant's Tale）》（`CFC 1084` / `Territory 1316`）全部 3 个 Boss（共 54 个 BMR 组件），经客户端 Lumina 查表、BMR 源码差分与实际生产 DLL 离线回放专项验证通过，`Ad01TheMerchantsTale` 至此全部迁移收口。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 实际组件数 |
|---|---|---|---|---|---|---|
| `BossMod.Modules.Dawntrail.Advanced.Ad01TheMerchantsTale.Ad011PariofPlenty.PariOfPlenty` | `Presets/Variant/MerchantsTale/Entries/Ad01Pari.cs` | `1316` | `1084` | `14274`（火仙女佩莉） | `0x4A6D` | 19 |
| `BossMod.Dawntrail.Advanced.Ad01TheMerchantsTale.Ad012DaryaTheSeamaid.DaryaTheSeaMaid` | `Presets/Variant/MerchantsTale/Entries/Ad01Darya.cs` | `1316` | `1084` | `14291`（人鱼达莉娅） | `0x4A94` | 16 |
| `BossMod.Dawntrail.Advanced.Ad01MerchantsTale.Ad013LoneSwordmaster.LoneSwordmaster` | `Presets/Variant/MerchantsTale/Entries/Ad01Sword.cs` | `1316` | `1084` | `14323`（剑术大师） | `0x4B17` | 19 |

## 2. 关键机制与源差异处理

1. **共用基础设施与默认启用**：
   - `BozjaCatalog`、`BozjaEncounter`、`BozjaScript`、`BozjaRegion` 与 `BozjaZone` 接入三作区域映射、状态槽跟踪、绘制预览与导航路径；`AllianceTrashCatalog.IsScript` 注册 `masterplayer.variant.ad01-pari`、`masterplayer.variant.ad01-darya`、`masterplayer.variant.ad01-sword` 默认启用。
   - 三个入口脚本 `[MechanicScript]` 与基类调用使用字面量 `1316`，避免独立 Roslyn 编译引用 `internal` 的 `Ad01PariCatalog.TerritoryId`。

2. **`Ad011PariofPlenty.PariOfPlenty` (`Ad01Pari`, 19 组件)**：
   - 客户端校验 50 个 AID（无非零 `ExtraCastTime100ms`）及 `SID 4615`（散火药之咒）/ `4616`（聚火药之咒）。
   - 对齐 `FireFlight` / `DoubleFableFlight` / `FireFlightFactOrFiction` / `WheelOfFireflight` / `CharmedChains` / `FellSpark`（含火花连线与 `Voidzone` 临时障碍隔离）/ `CurseOfCompanionshipSolitude` / `FireOfVictory` / `FireWell` / `SparkPuddle` / `FalseFlameDisplay`。
   - `Voidzone` 障碍区与非障碍危险区在排序前分离，保持 `RefSort` 顺序一致；`FireOfVictory` 不发射 `PredictedDamage`。

3. **`Ad012DaryaTheSeamaid.DaryaTheSeaMaid` (`Ad01Darya`, 16 组件)**：
   - 客户端校验 39 个 AID（对齐 12 项非零 `ExtraCastTime100ms`：`45773=5`；`45771/45812/45815/45801/45821/45819/45823/45826/45834/45828/45831=10`）及强制移动 `SID 1257` / `2161..2164`。
   - 对齐 `EchoedSerenade` TargetVfx、`CeaselessCurrent` Exaflare、`Hydrofall`、`NearFarTide`、`SunkenTreasure`、`Hydrocannon`、`Hydrobullet`、`SeaShackles` 锁链连线、`AquaSpear`、`TidalWave`（`Ad01DaryaTidalWaveTemplate`）、`HydrobulletSpread`、`TidalSpout`、`AlluringOrder`。
   - `Hydrobullet` / `HydrobulletSpread` / `TidalSpout` 按源保持零 `PredictedDamage`。

4. **`Ad013LoneSwordmaster.LoneSwordmaster` (`Ad01Sword`, 19 组件)**：
   - 客户端校验 49 个 AID（对齐 `46672=10`、`46679=16`）及 `SID 3619`、`4773..4787` 凶兆状态。
   - 对齐 `DebuffTracker`、<2s 与 >=2s 状态维持差异、`MaleficPortent` 魔兆连线、`UnyieldingWill` + `GoalZones`、`HeavensConfluence`、`NearFarFromHeaven`、`EchoingHushPuddle`（`Obstacle: true`）、`MaleficAlignment`、`WillOfTheUnderworld`/`WillOfTheUnderworld1`、`SilentEight`、`SteelsbreathReleaseArena` 边缘四矩形与 `ChainTether`。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json` 指定 `.NET SDK 10.0.303`（仓库根 `global.json` 为 `11.0.100`，本机未安装，未改动）。
- Lumina 客户端查询：`.tmp/dt-ad01-merchants-tale-20261204/client-query/client-query.csproj` → `.tmp/dt-ad01-merchants-tale-20261204/client-query.log` 退出 `0`。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.Ad01MerchantsTale.cs`）：
  - `--filter="Ad01Pari"` → `.tmp/dt-ad01-merchants-tale-20261204/model-pari.log` 退出 `0`，`PASS: 1 regression scenarios`。
  - `--filter="Ad01Darya"` → `.tmp/dt-ad01-merchants-tale-20261204/model-darya.log` 退出 `0`，`PASS: 1 regression scenarios`。
  - `--filter="Ad01Sword"` → `.tmp/dt-ad01-merchants-tale-20261204/model-sword.log` 退出 `0`，`PASS: 1 regression scenarios`。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/dt-ad01-merchants-tale-20261204/build04.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`6B3830E8AD057C924BDAB1B7A3BCC0B61DF960A00C5063031CD7A77B92113598`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，测试夹具 `NativeDungeonReplayAd01MerchantsTale.cs`）：
  - `--native-replay=Ad01Pari,Ad01Darya,Ad01Sword,MerchantSword` → `.tmp/dt-ad01-merchants-tale-20261204/replay-ad01.log` 退出 `0`，显式输出 `PASS native MerchantSword ...`、`PASS production Ad01Pari`、`PASS production Ad01Darya`、`PASS production Ad01Sword`。
  - `--scripts-only` → `.tmp/dt-ad01-merchants-tale-20261204/scripts-only.log` 全部 `484` 个内置入口输出 `PASS independent script compilation`（包括 `Ad01Pari.cs` / `Ad01Darya.cs` / `Ad01Sword.cs`；后续在既有无关 Territory `932` `RunFaded` `Single()` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与家族定向验证）；未做实机进本、根 SDK11 构建、提交或部署。
