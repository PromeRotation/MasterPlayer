# 女王古殿（零式）第一批：求道之三位一体 / 冥河战士 / 冥河之王

原生入口：复用 `Presets/Foray/Entries/DelubrumSavage.cs`（`masterplayer.foray.delubrum.savage`，Territory `937` / CFC `761`）。模型、目录与时间轴位于 `Presets/Foray/DelubrumSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

证据目录 `.tmp/drs-part1-20261204/`。三作模型定向差分、共享消费者复验（`DRN1`、`Dahu`、`DRS5`）与生产实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。既有 `DRN5` 仍按原规格维持现状，零式剩余 `DRS4QueensGuard`、`DRS6TrinityAvowed`、`DRS8Queen` 将在后续批次推进。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：`ContentFinderCondition 761` <-> `Territory 937`；`DRS1TrinitySeeker` `Primary 0x3135` / `NameID 9834`、`DRS2StygimolochWarrior` `Primary 0x30AB` / `NameID 9754`、`DRS7StygimolochLord` `Primary 0x30B2` / `NameID 9759`。
- **动作时序**：三作共 121 条 AID（`DRS1` 50、`DRS2` 37、`DRS7` 34）经客户端 `sqpack` 核表确认 `ExtraCastTime100ms` 均为 `0`。
- **公共接入与修复**：
  - `BozjaEncounter.cs:14` `HostArena` 扩展为 `IsSeeker || IsDrs1 ? SeekerHostArena : ...`，并在 `ClearDrs1()` 及 `Drs1MapEffect` 缩圈时清空 `seekerHostArena`，避免 `DelubrumArenas.SeekerStarting` 多环轮廓在 `BozjaScript` `.Single()` 抛出异常。
  - `BozjaScript.cs:1290-1294` 将 `foreach (var (from, to) ...)` 重命名为 `(tetherFrom, tetherTo)` 消除 `from with` LINQ 关键字歧义；`DrsPart1Catalog.RotateAroundOrigin` 对齐 `WPos.RotateAroundOrigin` 先算 `rotatedX/Z` 再加 `origin` 的结合律以消除 1-ULP 偏差，并用 `JeunoClipperHelper.BuildFromRelative` 单步构造 `Drs7BorderRelPoly`。

## 模型合同与关键对齐

- **DRS1TrinitySeeker（CFC 761 / T937）**：
  - 实现 P0–P3 阶段流转与 30→25.5 码（`0x1B` `0x00020001`）缩圈；对齐 `MercyFourfold`（`23444`）相反安全角降风险、`MercifulMoon` 视线与 `Drs1Eyes`、`MercifulArc` / `DeadIron` / `BurningChains` 玩家连线与优先目标标记、`BalefulOnslaught1/2` 量化顺劈与无 `PredictedDamage`、`BalefulBlade` 安全几何（`JeunoClipperPolygonTemplate` + `JeunoInvertedPolygonTemplate` `30f`）及 `BalefulFirestorm`（`23256` 先删后计与 `IronSplitter` 环形分割）。
- **DRS2StygimolochWarrior（CFC 761 / T937）**：
  - 实现 `Devour`、`UnrelentingCharge`（冲锋击退与 `WindImmune`）、`EntrapmentAttract`、`EntrapmentNormal`/`EntrapmentInescapable`（5+4 位掩码、`drs2TrapInitialized`、`_exploded`、`_potentiallyUnsafe` 与 `"Matching patterns: ..."` 精确全局提示）、`FocusedTremorLarge/Small`、`FlailingStrikeBait`（冻结连线激活点，最多显示 3 条并按 `[i=1, i=2, current]` 排序）及 `Coerce` 强制移动。
- **DRS7StygimolochLord（CFC 761 / T937）**：
  - 实现 P0 → P1（`!Targetable`）→ P2（`Targetable`，恢复 `Drs7DefaultArena`）3 阶段状态机，且仅在 P2 `DeathPhase`（或主目标 `Destroyed`）时停机，与 `DRS7StygimolochLordStates` P0/P1 保持一致。
  - 对齐 `Drs7BorderTemplate` 单步 Clipper64 差集多边形与 1-ULP 精确 SDF、`RapidBoltsAOE` 11 次更新后第 12 次移除（支持事件坐标）、`RapidBoltsBait`（`UniformStackSpread` `default` 时钟、`5f+1f` 量化导航半径、自身被点名时跳过其他分摊/分散目标与 `Spread!`/`GTFO from spreads!`）、`FoeSplitter` 量化顺劈、`ViciousSwipe` `CurrentExpected` 8 码限量击退、`CrushingHoof` 及 `FatefulWords` `Drs7KnockbackTemplate` 钳位拉近。

## 验证与限制

- 模型差分：`--filter="DrsPart1"`（`model20.log`）退出 0，6 场景全 PASS（`DRS1` 2/2、`DRS2` 2/2、`DRS7` 2/2，均在最终 `BozjaEncounter.cs` / `Drs1.cs` 修改之后执行）。
- 共享消费者复验：`--filter="DRN1"`（`drn01.log`）16/16 PASS、`--filter="Dahu"`（`dahu01.log`）22/22 PASS、`--filter="DRS5"`（`phantom01.log`）7/7 PASS，均退出 0（`Dahu`/`DRS5` 在公共 `DrsPart1Catalog`/`Drs7` 修复与纯 `HostArena` 仅面向 `IsDrs1` 调整前已通过；最终代码仅调整 `IsDrs1` 路由路径并用 `DRN1` 16/16 与 `DrsPart1` 6/6 覆盖）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `build02.log` 退出 0（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `C1ED0B2AD58334DBC163E0FF4624028DB134EF7EE90E244221D01CEB76F46819`。
  - `replay03.log`（`--native-replay=Drs1,Drs2,Drs7,DelubrumPhantomSavage`）退出 0，`PASS production Drs1 / Drs2 / Drs7` 及 `DRS5 Phantom` 全部通过。
  - `scripts02.log`（`--scripts-only`）验证 516 个内置入口独立 Roslyn 编译与 458 项 Catalog/Settings/区域检查 PASS（累计 974 条 PASS，后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 0 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
