# C02AMR（异闻六根山 / Another Mount Rokkon）原生迁入规格

批次：`20261204-CriterionC02AMR`  
区域：Normal `CFC 946 / Territory 1155`、Savage `CFC 947 / Territory 1156`  
覆盖源类型（6 个 `BossModule`）：
- `BossMod.Endwalker.VariantCriterion.C02AMR.C021Shishio.C021NShishio` → [C021NShishio.cs](Presets/Criterion/Entries/C021NShishio.cs) (`masterplayer.criterion.c021nshishio`, OID `0x3F48`)
- `BossMod.Endwalker.VariantCriterion.C02AMR.C021Shishio.C021SShishio` → [C021SShishio.cs](Presets/Criterion/Entries/C021SShishio.cs) (`masterplayer.criterion.c021sshishio`, OID `0x3F4D`)
- `BossMod.Endwalker.VariantCriterion.C02AMR.C022Gorai.C022NGorai` → [C022NGorai.cs](Presets/Criterion/Entries/C022NGorai.cs) (`masterplayer.criterion.c022ngorai`, OID `0x3F61`)
- `BossMod.Endwalker.VariantCriterion.C02AMR.C022Gorai.C022SGorai` → [C022SGorai.cs](Presets/Criterion/Entries/C022SGorai.cs) (`masterplayer.criterion.c022sgorai`, OID `0x3F63`)
- `BossMod.Endwalker.VariantCriterion.C02AMR.C023Moko.C023NMoko` → [C023NMoko.cs](Presets/Criterion/Entries/C023NMoko.cs) (`masterplayer.criterion.c023nmoko`, OID `0x3F89`)
- `BossMod.Endwalker.VariantCriterion.C02AMR.C023Moko.C023SMoko` → [C023SMoko.cs](Presets/Criterion/Entries/C023SMoko.cs) (`masterplayer.criterion.c023smoko`, OID `0x3F8E`)

## 1. 客户端 Sqpack 核表

经本机 Lumina (`Language.ChineseSimplified`) 核对 `CFC 946/947`、`Territory 1155/1156`：
- **C021Shishio**（`BNpcName 12428` 狮子王）：82 个 AID 全部命中，`ExtraCastTime100ms` 均为 `0`。
- **C022Gorai**（`BNpcName 12373` 铁鼠豪雷）：79 个 AID 全部命中，非零 `ExtraCastTime100ms`：`34095=4`（炎流）、`34077=4`（指向炎流）、`34088=8`（袭雷）、`34091=15`（般若汤）。
- **C023Moko**（`BNpcName 12357` 怨灵猛虎）：112 个 AID 全部命中，非零 `ExtraCastTime100ms`：`34201=6`（赤帝空闪刃）、`34205=6`（青帝空闪刃）。

## 2. 原生实现结构

- **目录与定义**：[C02AmrCatalog.cs](Presets/Criterion/C02AMR/C02AmrCatalog.cs) 保留 6 组 N/S 独立定义、场地边界（Shishio 49x49 → 40x40 → R20 圆、Gorai 45x45 → 40x40 与 `GoraiBorderTemplate`、Moko 49.2x49.2 → 40x40 与 `RokkonMokoBorderTemplate`）及 `ExtraCastTime` 补偿。
- **时间轴**：[BozjaDelubrumTimeline.C02Amr.cs](Presets/Criterion/C02AMR/BozjaDelubrumTimeline.C02Amr.cs) 完整映射 Shishio、Gorai、Moko N/S 状态机与 `"Boss death"`。
- **机制宿主与分 Boss 实现**：
  - [BozjaEncounter.C02Amr.cs](Presets/Criterion/C02AMR/BozjaEncounter.C02Amr.cs)：公共计数清零、`C02AmrGlobalHints`、`C02AmrStackSpreadHints`/`Navigation`（精确对齐 `Spread! -> Stack! -> GTFO from spreads!`、`numParticipatingStacks == 1 -> false` 及 `addfz`）。
  - [BozjaEncounter.C021Shishio.cs](Presets/Criterion/C02AMR/BozjaEncounter.C021Shishio.cs)：`ArenaChange`、`SplittingCry`（`FanTemplate(100f, 2*Asin(7/len))`）、`Slither`、`RokujoRevel`、`CloudToCloud`、`NoblePursuit`、`UnnaturalWail`、`HauntingCry` 鬼魂/连线/分摊/幽灵塔、`EyeThunderVortex` 及 `C021ShishioDamage`。
  - [BozjaEncounter.C022Gorai.cs](Presets/Criterion/C02AMR/BozjaEncounter.C022Gorai.cs)：`ArenaChange`、`TorchingTorment`、`SealOfScurryingSparks`、`FlameAndSulphur`、`ImpurePurgationBait`、`Thundercall`、`Flintlock`（`JeunoInvertedRectTemplate`）、`RousingReincarnation`、`MalformedPrayer` 1/2 塔、`PointedPurgation` 连线、`CloudToGround`（`GTFO from exaflare!`）、`FightingSpirits`、`WorldlyPursuit` 及 `MalformedReincarnation`。
  - [BozjaEncounter.C023Moko.cs](Presets/Criterion/C02AMR/BozjaEncounter.C023Moko.cs)：`ArenaChange`、`LateralSlice`（计数在 `OnEventCast` 递进）、`TripleKasumiGiri`、`InvocationOfVengeance`、`FleetingIaiGiriBait`/`DoubleIaiGiriBait`/`IaiGiriResolve`、`Clearout`、`AccursedEdge`（含 `mokoAccursedForbidden`）、`Upwell` 及 `IronRainStorm`。
- **共享层接入**：[BozjaEncounter.Output.cs](Presets/Foray/Bozja/BozjaEncounter.Output.cs) 接入 `C02AmrGlobalHints` 与 `CloudToGround` 提示；[BozjaScript.cs](Presets/Foray/Bozja/BozjaScript.cs) 渲染 C02AMR 背景/前景提示、塔圈、连线、安全点与引导扇形。

## 3. 离线验证记录

- **模型差分回归**：`--filter="C02AMR"`（[BozjaRegression.C02Amr.cs](tests/BozjaRegression.C02Amr.cs)）12 场景全通过（6 Boss 各含完整时间轴差分与冷启动/重置检查，退出码 0，`FFXIV_SQPACK` 开启）。
- **生产构建**：`dotnet build MasterPlayer.csproj -p:CI=true` 退出码 0（0 错误，11 个既有警告），`bin/Debug/MasterPlayer.dll` SHA256 `98747E2DE306EA889663303BFFE2A4B266808A604AFA6D63C61214AE4FE3919B`。
- **实际 DLL 专项**：`MasterPlayer.ScriptSmoke.csproj --native-replay=C021NShishio,C021SShishio,C022NGorai,C022SGorai,C023NMoko,C023SMoko`（[NativeDungeonReplayC02Amr.cs](tests/ScriptCompilation/NativeDungeonReplayC02Amr.cs)）6/6 全过，退出码 0。
- **全脚本编译**：`--scripts-only` 503 个内置入口全部独立编过并完成 10 项 ScriptCatalog/Settings 检查（其后在既有无关 `RunFaded` Territory 932 中止）。
- **未验证范围**：本批未运行全目录回归（按 `AGENTS.md §4.3`）、未验证根 SDK 11 构建、未进行游戏实机测试。
