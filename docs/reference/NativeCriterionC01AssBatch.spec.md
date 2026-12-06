# 异闻希拉狄哈水道（`C01ASS`）全 Boss 家族迁移规格（`C011Silkie` / `C012Gladiator` / `C013Shadowcaster`）

本批次完成端晓月多变/异闻迷宫《异闻希拉狄哈水道》（Normal `CFC 878` / `Territory 1075` `w5d2` 与 Savage `CFC 879` / `Territory 1076` `w5d2_2`）全 3 场 Boss 共 6 个源类型（共 84 项次 BossComponent，含 6 个独立内置入口脚本 `C011NSilkie`..`C013SShadowcaster`，内置入口数由 `491` 增至 `497`）的原生状态机与机制迁移。

## 1. 客户端查表与入口映射（Lumina 简体中文客户端 `sqpack`）

| 源模块 | 入口脚本 | 区域 ID | CFC | `BNpcName` | `PrimaryOid` | 成熟度 | 实际组件 |
|---|---|---|---|---|---|---|---|
| `BossMod.Endwalker.VariantCriterion.C01ASS.C011Silkie.C011NSilkie` | `Presets/Criterion/Entries/C011NSilkie.cs` | `1075` | `878` | `11369`（羽衣精） | `0x39F2` | `Verified` | `15` |
| `BossMod.Endwalker.VariantCriterion.C01ASS.C011Silkie.C011SSilkie` | `Presets/Criterion/Entries/C011SSilkie.cs` | `1076` | `879` | `11369`（羽衣精） | `0x39F5` | `Verified` | `15` |
| `BossMod.Endwalker.VariantCriterion.C01ASS.C012Gladiator.C012NGladiator` | `Presets/Criterion/Entries/C012NGladiator.cs` | `1075` | `878` | `11387`（希拉狄哈剑斗士） | `0x39A5` | `Verified` | `15` |
| `BossMod.Endwalker.VariantCriterion.C01ASS.C012Gladiator.C012SGladiator` | `Presets/Criterion/Entries/C012SGladiator.cs` | `1076` | `879` | `11387`（希拉狄哈剑斗士） | `0x3A10` | `Verified` | `15` |
| `BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster.C013NShadowcaster` | `Presets/Criterion/Entries/C013NShadowcaster.cs` | `1075` | `878` | `11393`（鬼阴火 泽雷斯·夏） | `0x39AA` | `Verified` | `12` |
| `BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster.C013SShadowcaster` | `Presets/Criterion/Entries/C013SShadowcaster.cs` | `1076` | `879` | `11393`（鬼阴火 泽雷斯·夏） | `0x39E1` | `Verified` | `12` |

- 客户端 `Action` 表核实非零 `ExtraCastTime100ms` 项（`C01AssCatalog.ExtraCastTime`）：Silkie `30554=10`、`30589=10`、`30545/30546/30580/30581=15`，Gladiator 78 AID 均 `0`，Shadowcaster `29850=7`；全部 26 个状态 ID 经客户端 `Status` 表核实。

## 2. 关键机制、状态机与源对齐说明

1. **共享目录、时间轴与组件对齐**：
   - 新增 [C01AssCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/C01AssCatalog.cs)、[BozjaDelubrumTimeline.C01Ass.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/BozjaDelubrumTimeline.C01Ass.cs) 与 [BozjaEncounter.C01Ass.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/BozjaEncounter.C01Ass.cs)，并接入 [BozjaCatalog.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaCatalog.cs)、[BozjaEncounter.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaEncounter.cs)、[BozjaEncounter.Statuses.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaEncounter.Statuses.cs)（`!IsC01Ass` 放行 `ObserveStatuses` 与 `ImmuneStatus`）、[BozjaScript.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Foray/Bozja/BozjaScript.cs) 及 [ScriptManager.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/src/Scripting/ScriptManager.cs#L471) 默认启用列表。
   - **关键对齐修正**：
     - `C01AssCast` 将 `enter` 挂载在 `Add(id + 1, ...)`（`BossCastEnd`），精确复刻 BossMod `Cast(...).ActivateOnEnter<T>()` 时序；`C01AssCatalog` 对 BossMod 拆分为 `N`/`S` 子类的组件保持精确类名，内部通过 `C01AssCanonical(...)` 归一化。
     - `BozjaRuleKind.Aoe` 使用原始 `cast.Location`（不作 `QuantizedDungeonPosition` 二次量化，匹配 `SimpleAOEs` `spell.LocXZ`），并在 `C01AssEffect`（`OnEventCast`）递进 `c01AssCounts`。
     - `ActivateC01AssRule` 对现有存活 NPC / 读条 / 连线 / 60 槽状态执行冷激活重放。

2. **`C011NSilkie` / `C011SSilkie`（15 组件）**：
   - 复用 [SilkieBorderTemplate.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Variant/Sildihn/SilkieBorderTemplate.cs) 配合 `MapEffect(0x01, 0x00020001)` 从 59×59 缩至 40×40。
   - 实现 [BozjaEncounter.C011Silkie.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/BozjaEncounter.C011Silkie.cs)：`PuffTracker`（`SID 3305/3306/3307`）、`PuffTethers1/2`（连线色块 + Boss 着色跟随）、`NDustBluster/SDustBluster`（16 码击退 + `WindImmune` 严格免疫与危险提示）、`SlipperySoapCharge`（`31227` 目标矩形冲锋 + Green 15 码击退投影 / Blue `Move!` / Yellow `Prepare to spread`）、`SlipperySoapAOE`（Green 环 / Blue 十字 / Yellow 四角扇）、`SoapsudStatic`（4 人 R5 分散 + 伤害预测）、`EasternEwers`（`BozjaExaflarePublication.Publish` 按 `silkieAssEwers.Count`/版本号发布 11 跳纵列水流）。

3. **`C012NGladiator` / `C012SGladiator`（15 组件）**：
   - 实现 [BozjaEncounter.C012Gladiator.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/BozjaEncounter.C012Gladiator.cs)：`NRushOfMightFront/Back`、`NSculptorsPassion`（`26708` 目标分摊队列角色 + 伤害预测）、`CurseOfTheFallen`（`3290/3293/3292` 分散/分摊与 `_lingering` `ForbiddenPlayers`；严格对齐 `StackSpread.cs:459`，仅 `ForbiddenPlayers != 0` 时输出 `Shared` 伤害预测）、`NRingOfMight1Out..3In`、`GoldenSilverFlame`（`SID 3295/3296` 四角塔层数与安全高亮）、`NRackAndRuin`（MaxCasts 8）、`NNothingBesideRemains`、`NSunderedRemains`、`ScreamOfTheFallen`（`3004/3005` 两轮分摊 + R3 塔 `OnCastFinished` 计数）。

4. **`C013NShadowcaster` / `C013SShadowcaster`（12 组件）**：
   - 复用 [ZelessBorderTemplate.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Variant/Sildihn/ZelessBorderTemplate.cs) 配合 `MapEffect(0x02, 0x00080004)` 从 49×59 缩至 30×40。
   - 实现 [BozjaEncounter.C013Shadowcaster.cs](file:///C:/Users/xiaos/Documents/GitHub/MasterPlayer/Presets/Criterion/C01ASS/BozjaEncounter.C013Shadowcaster.cs)：`NFiresteelFracture/SFiresteelFracture`（40 码扇形顺劈描边与导航）、`NPortalsBurn/SPortalsBurn` 与 `NPortalsMirror/SPortalsMirror`（`0x1EB761` EObjAnimation 方位映射）、`FiresteelStrike`（严格仅读 `targets[0]` 不回退 `mainTarget`，匹配上游 `FiresteelStrike.cs:59`，两跳后转 2 拦截线）、`NBlazingBenifice/SBlazingBenifice`、`CrypticFlames`（1..4 破线顺序彩色连线）、`CastShadow`（12 披萨扇按 6 分组排序）、`NInfernWave1/2`（`AnimationState1 == 1` 激活信标与 `"Baiting mulitple cones!"` 原文）、`PortalsWave` 与 `NPureFire/SPureFire`。

## 3. 离线验证与构建产物

- 工具链：`.tmp/halatali-verify/global.json`（`.NET SDK 10.0.303`）；根 `global.json` 为 `11.0.100`，未改动。
- Lumina 客户端查询：`.tmp/criterion-c01ass-20261204/client-query.log` 退出 `0`（临时 query 目录已清理）。
- 模型源差分（`FFXIV_SQPACK="C:\Games\最终幻想XIV\game\sqpack"`，`tests/BozjaRegression.C01Ass.cs`）：
  - `--filter="C01ASS"` → `.tmp/criterion-c01ass-20261204/model.log` 退出 `0`，`PASS: 12 regression scenarios`（全 6 源类型 × 2 场景通过，含全组件激活序、时间轴状态 ID 逐帧对齐、几何/SDF、Hint、PredictedDamage、Knockback 与冷重启）。
- 生产构建：`dotnet build ..\..\MasterPlayer.csproj -p:CI=true` → `.tmp/criterion-c01ass-20261204/build03.log` 退出 `0`，`0` 错误、`11` 既有警告。
  - `bin/Debug/MasterPlayer.dll` SHA256：`EF96D037A1B8C8EE26D67B0BF4E7B7C78E82E38959E8AD2D139262257E24A4B4`。
- 实际 DLL 专项验证（`MasterPlayer.ScriptSmoke.csproj`，新增 `NativeDungeonReplayC01Ass.cs`，更新 `ScriptCatalogRegression.BUILT_IN_COUNT = 497`）：
  - `--native-replay=C011NSilkie,C011SSilkie,C012NGladiator,C012SGladiator,C013NShadowcaster,C013SShadowcaster` → `.tmp/criterion-c01ass-20261204/replay.log` 退出 `0`，全部 6 项 `PASS production ...`。
  - `--scripts-only` → `.tmp/criterion-c01ass-20261204/scripts-only.log` 全部 `497` 个内置入口通过 `PASS independent script compilation` 且 9 项 Catalog 检查全过（随后在既有无关 Territory `932` `RunFaded` 处中止）。
- 全目录回归：`0` 次（按 `AGENTS.md §4.3` 执行增量与定向验证）；未做实机进本、像素渲染、根 SDK11 构建、提交或部署。
