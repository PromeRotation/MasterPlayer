# VariantCriterion 收尾批（V20ShishuChochin / C011DaryaTheSeaMaid / C013PariOfPlenty）原生迁入规格

批次：`20261204-VariantCriterionFinish`  
区域：多变迷宫六根山 `CFC 945 / Territory 1137`、异闻商客奇谭 `CFC 1079 / Territory 1317`  
覆盖源类型（3 个 `BossModule`，合并后 `VariantCriterion` 类别待迁清零）：
- `BossMod.Endwalker.VariantCriterion.V2MountRokkon.V20ShishuChochin.V20ShishuChochin` → [V20ShishuChochin.cs](Presets/Variant/Entries/V20ShishuChochin.cs) (`masterplayer.variant.v20shishuchochin`, OID `0x3EFC`)
- `BossMod.Dawntrail.Criterion.C01AMT.C011DaryaTheSeaMaid.DaryaTheSeaMaid` → [C011DaryaTheSeaMaid.cs](Presets/Criterion/Entries/C011DaryaTheSeaMaid.cs) (`masterplayer.criterion.c011daryatheseamaid`, OID `0x4A99`)
- `BossMod.Dawntrail.Criterion.C01AMT.C013PariOfPlenty.PariOfPlenty` → [C013PariOfPlenty.cs](Presets/Criterion/Entries/C013PariOfPlenty.cs) (`masterplayer.criterion.c013pariofplenty`, OID `0x4A70`)

## 1. 客户端 Sqpack 核表

经本机 Lumina (`Language.ChineseSimplified`, `.tmp/variant-criterion-finish-20261204/client-query.log`) 核对：
- **V20ShishuChochin**（`CFC 945 / Territory 1137`，`BNpcName 12396` 紫州提灯）：核对 `6499` / `33618`（2 个 AID，无非零 `ExtraCastTime100ms`）。
- **C011DaryaTheSeaMaid**（`CFC 1079 / Territory 1317`，`BNpcName 14291` 人鱼达莉娅）：38 个 AID 全部命中，非零 `ExtraCastTime100ms`：`45771=10`、`45773=5`、`45844=5`、`45865=10`、`45862=10`、`45849=10`、`45867=10`、`45856=10`；核对 `SID 1257/2161..2164/4726/4724/4725/4968`。
- **C013PariOfPlenty**（`CFC 1079 / Territory 1317`，`BNpcName 14274` 火仙女佩莉）：62 个 AID 全部命中（无非零 `ExtraCastTime100ms`）；核对 `SID 2941/2970/3619/4615..4617/2937/4627/4844/4845/769/2939/2056`。

## 2. 原生实现结构

- **V20ShishuChochin**：[V20ShishuChochinCatalog.cs](Presets/Variant/Rokkon/V20ShishuChochinCatalog.cs)、[BozjaEncounter.V20ShishuChochin.cs](Presets/Variant/Rokkon/BozjaEncounter.V20ShishuChochin.cs)、[ShishuLanternsTemplate.cs](Presets/Variant/Rokkon/ShishuLanternsTemplate.cs) 与字面量 `1137` 入口 [V20ShishuChochin.cs](Presets/Variant/Entries/V20ShishuChochin.cs)。覆盖灯笼多边形地图/点位安全区、`Illume`（`33618`）扇形与双 `0x3EFC` 多体死亡结束及 [BozjaEncounter.cs](Presets/Foray/Bozja/BozjaEncounter.cs) 重复重置清理。
- **C01AMT 目录与时间轴**：[C01AmtCatalog.cs](Presets/Criterion/C01AMT/C01AmtCatalog.cs)、[BozjaEncounter.C01Amt.cs](Presets/Criterion/C01AMT/BozjaEncounter.C01Amt.cs)、[BozjaDelubrumTimeline.C01Amt.cs](Presets/Criterion/C01AMT/BozjaDelubrumTimeline.C01Amt.cs) 与字面量 `1317` 入口 [C011DaryaTheSeaMaid.cs](Presets/Criterion/Entries/C011DaryaTheSeaMaid.cs)、[C013PariOfPlenty.cs](Presets/Criterion/Entries/C013PariOfPlenty.cs)。补全 `DaryaFamiliarCall`/`DaryaEnrage`/`PariFireFlight`/`PariWheelOfFableFlight`/`PariSpurningFlames`/`PariDoubling` 状态机转换与 `rule.Actions` 事件捕获，接入 `PhantomSavage.cs` `IsC01Amt` 与 `AllianceTrash.cs` `UsesRawNpcClock`。
- **C011DaryaTheSeaMaid**：[BozjaEncounter.C011Darya.cs](Presets/Criterion/C01AMT/BozjaEncounter.C011Darya.cs) 对齐 `EchoedSerenade`（`2746=>0x4A9E`、`2743=>0x4A9B`）与 `Risky` 标记、`Hydrobullet`（`OnCastFinished` 完成清零，无多余 `Raidwide` 预测伤）、`AquaBall`（`Artillery` 规则）、`CeaselessCurrent`（基数角对齐、`2.1f` 步进、`Future`/`Imminent` 排序、`Left==0` 危险槽保留与缓存脏标志重建）、`AquaSpear`（使用 `actor.Position` 落格与入队瞬时坐标/时间）及 `AlluringOrder`/`Tidalspout` 强行军与互斥分摊交集（复用 `UniformStackSpreadNavigation` `ExclusiveJoin: true`）。
- **C013PariOfPlenty**：[BozjaEncounter.C013Pari.cs](Presets/Criterion/C01AMT/BozjaEncounter.C013Pari.cs) 对齐 `RotationOffsetTemplate` + `RayRectangleTemplate` 旋转偏移、`FireOfVictory`/`WitchHunt`/`WitchHuntStack`（独立 `pariWitchStackNextActivation`、不误报非擦边 `"GTFO from baited aoe!"`、正确发出 `"Shared"` 预测伤）、`ParisCurse`（4x4 晶格安全位置与缺职责回退）、`BurningPillarSpreads`（`11f` 含 `ExtraAISpreadThreshold`）、`FireChains`、`Doubling`（四塔提示/`SDIntersection` 交集避让/`Raidwide` 预测伤）与 `KindleFlameStackIcon`（`5s`/`6f`/单人空集 `JoinRadii`）。

## 3. 离线验证记录

- **本批模型差分回归**：`dotnet run --project tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter="VariantCriterionFinish"`（[BozjaRegression.VariantCriterionFinish.cs](tests/BozjaRegression.VariantCriterionFinish.cs)，`FFXIV_SQPACK` 开启）7/7 场景全通过，退出码 `0`（`.tmp/variant-criterion-finish-20261204/model35.log`）。
- **共享合同消费者核验**：`--filter="Ad01"`（[BozjaRegression.Ad01MerchantsTale.cs](tests/BozjaRegression.Ad01MerchantsTale.cs) 验证 `UniformStackSpreadNavigation` 修改）3/3 场景（`Ad01Pari`/`Ad01Darya`/`Ad01Sword`）全通过，退出码 `0`（`.tmp/variant-criterion-finish-20261204/ad01-check.log`）。
- **生产构建**：`dotnet build MasterPlayer.csproj -p:CI=true` 退出码 `0`（0 错误，11 个既有警告），`bin/Debug/MasterPlayer.dll` SHA256 `9A3E18D0558554D6AB9CD43DAC83E2CA5DD3D29B72F880B475DC21C7DDF1A67F`（`.tmp/variant-criterion-finish-20261204/build02.log`）。
- **实际 DLL 专项**：`MasterPlayer.ScriptSmoke.csproj --native-replay=V20ShishuChochin,C011DaryaTheSeaMaid,C013PariOfPlenty`（[NativeDungeonReplayVariantCriterionFinish.cs](tests/ScriptCompilation/NativeDungeonReplayVariantCriterionFinish.cs)）3/3 模块 + 4 项共用基础用例全过，退出码 `0`（`.tmp/variant-criterion-finish-20261204/replay02.log`）。
- **全脚本独立编译**：`--scripts-only` 512 个内置入口全部独立编过（含 `V20ShishuChochin.cs`、`C011DaryaTheSeaMaid.cs`、`C013PariOfPlenty.cs`）并完成 10 项 `ScriptCatalog`/`Settings` 检查（后在既有无关 `RunFaded` Territory 932 中止，`.tmp/variant-criterion-finish-20261204/scripts-only.log`）。
- **未验证范围**：按 `AGENTS.md §4.3` 本批未运行全目录回归（`fullCatalogRuns=0`）、未验证根 SDK 11 构建、未进行游戏实机测试；回放严格只规划与绘制。
