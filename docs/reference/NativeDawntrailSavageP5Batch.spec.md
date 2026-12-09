# 阿卡狄亚零式登天斗技场 重量级2 & 重量级3 M10S & M11S（`20261206-DawntrailSavageP5`）

原生入口：
- `Presets/Raids/Entries/XtremesSavage.cs`（`masterplayer.raid.xtremessavage`，Territory `1323` / CFC `1071`），对应 `M10STheXtremes`
- `Presets/Raids/Entries/TyrantSavage.cs`（`masterplayer.raid.tyrantsavage`，Territory `1325` / CFC `1073`），对应 `M11STheTyrant`

模型、目录与时间轴位于 `Presets/Raids/DawntrailSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`DawntrailSavageP5` `3/3` `exit 0`）、受影响消费者复验（`DawntrailSavageP4` `3/3`、`EndwalkerExtreme` `16/16`，均 `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `M10STheXtremes`：`ContentFinderCondition 1071` <-> `Territory 1323`，`Primary 0x4B57` / `BNpcName 14370`（`41` 条规则，`M10SDefaultArena` / `M10SSplitArena`，28 项非零 `ExtraCastTime100ms` 含 M10S `46486u`/`46528u`/`46530u`/`46537u`=0.7s、`47249u`=1.0s、`46566u`/`46567u`/`47255u..47258u`=1.5s）。
  - `M11STheTyrant`：`ContentFinderCondition 1073` <-> `Territory 1325`，`Primary 0x4AEC` / `BNpcName 14305`（`56` 条规则，`M11SDefaultArena` / `M11SFlatlinerArena`，非零 `ExtraCastTime100ms` 含 `46098u`/`46120u`/`46127u`/`46140u`/`46150u`/`46170u`/`46173u`/`47037u`=1.0s、`46121u`/`46143u`=2.0s、`46114u`/`46115u`/`47035u`=4.0s、`46154u`/`46156u`/`46158u`/`46160u`=9.5s）。
- **公共接入**：
  - 扩展 `Presets/Raids/DawntrailSavage/`（`DawntrailSavageCatalog.cs`、`BozjaEncounter.DawntrailSavage.cs` 转发 `rotationInt` 到 `M10SEffect`、`BozjaDelubrumTimeline.DawntrailSavage.cs` 使用 `EnterDtSav` 匹配 `ActivateComponent<T>()` 尾插顺序、`BozjaEncounter.M10STheXtremes.cs`、`BozjaEncounter.M11STheTyrant.cs`）及 `Presets/Foray/Bozja/`、`src/Scripting/ScriptManager.cs` 对应接入。
  - 新增 `Presets/Raids/Entries/XtremesSavage.cs` 与 `Presets/Raids/Entries/TyrantSavage.cs`。

## 模型合同与关键对齐

- **M10STheXtremes**：对齐全部全角 `FanTemplate`（`330°/45°/30°/15°/120°`）与动态玩家目标 `Bait` 默认 `CustomRotation=null`、`AlleyOopInferno`/`AwesomeSplashSlab` 零预伤、`DiversDare*`/`Watersnaking`/`Firesnaking`/`ScathingSteam`/`Xtreme*` 按帧实时 `DtSavCastFinish`、去除 `M10SHints` 重复 `"Raidwide"`、`M10SEffect` 透传 `rotationInt` 处理 `AlleyOopWaterAfter`（`46558u`/`46561u`）、以及 `M10SIcon` 对 `RedTether`/`BlueTether` 直接采用图标目标角色。
- **M11STheTyrant**：对齐 `EnterDtSav` 复用激活尾插语义（`GreatWallOfFire`/`GreatWallOfFireExplosion`/`OrbitalOmen`/`FireAndFury`）、`m11sFearsomeLine` `FtbLineStackState.Baits`、`RawSteelTrophyAxe`/`CrushingComet`/`EyeOfTheHurricane` 零预伤与 `CrownOfArcadia`/`OneAndOnly` 实时时钟、`ExplosionTowers`/`HeartBreakerTower` 预伤、全部全角 `FanTemplate`（`20°/30°/90°`）与动态 `Bait`、非夹紧 `Math.Asin(hw / dist)`（`M11SBaitRectNavigation`，匹配 `BaitAway.cs:263`）、`AtomicImpactVoidZones` 设为 `Obstacle: true`（`TemporaryObstacles`）、`CometTethers` `DistanceSquared` 与去除 `M11SHints` 重复全局提示。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP5`（`task-33158`）退出 `0`，**3/3 PASS**（`Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity [2.0s]`、`M10S TheXtremes FlameFloater InsaneAir Snaking DeepAerial SplitArena parity [0.9s]`、`M11S TheTyrant AssaultEvolved Comets LoS SplitArena Meteorain Ecliptic parity [1.1s]`）。
  - 受影响消费者（`task-33163`，`--no-build`）退出 `0`：`DawntrailSavageP4` **3/3 PASS**、`EndwalkerExtreme` **16/16 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-33178`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `4B61C0719DBD0AF76B1C2B82C09A49AD19526E2ACC4BFEB0CF638B1C555628CB`。
  - `ScriptSmoke` `--native-replay=M10STheXtremes,M11STheTyrant,M09SVampFatale`（`task-33178`）退出 `0`：3 项实际 DLL 回放全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-33178`）完成全部 `561` 个内置入口独立 Roslyn 编译（含 `XtremesSavage.cs`、`TyrantSavage.cs`），随后按预期在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止（合并日志 `1026` 条 `^PASS `）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。

## `2026.12.09` M11S ARR 录像核对与修复

对照实机 ARR 录像 `阿卡狄亚零式登天斗技场 重量级3 2026.12.09 16.07.59.dat`（build `14363711`，content `1073`，时长 `581.752s`，包含两轮从开怪至 `UltimateTrophyWeapons` 的完整战斗，录制视角 `P4_PLD`）核查并修复了以下冲突：

1. **时间轴规则激活漏项（`BozjaDelubrumTimeline.DawntrailSavage.cs`）**：P1 `CrownOfArcadia` 退出时补全激活 `DanceOfDomination`、`Charybdistopia`、`UltimateTrophyWeapons`、`OneAndOnly`、`Shockwave`（并在 `MajesticMeteor` 退出时一并停用），P2/P3 补全激活 `AtomicImpactBaitPath`。
2. **`RawSteelTrophyAxe`（`46114` -> `46091` / `46092`）**：实测 `46091` 坦克双人分摊命中在 `finish + 6.35s`，`46092` 6 人分散命中在 `finish + 7.50s`（晚 `1.15s`）。拆分为两阶段激活时间与独立 `M11SEffect` 清理，避免 `46091` 结算时提前清空仍在判定的 `46092` 分散；为坦克分摊设置 `M11SNonTankMask()` 禁入掩码。
3. **`RawSteelTrophyScythe`（`46115` -> `46095` / `46096`）**：拆出独立 `m11sRawScytheStacks`（`DtSavBaitStack*`，`finish + 7.45s`），使非坦克在 90° 坦克死刑扇形（`46095`）外进入治疗 30° 分摊扇形（`46096`），坦克禁止进入 `46096`；同步修复 `M11STankMask()` / `M11SNonTankMask()` 改用真实队伍槽位 `slot` 而非存活顺位索引 `idx`。
4. **`AssaultWeaponTimeline` 与 `AssaultFloorPredictor`**：
   - `M11SBuildWeaponRotationOrder` 优先按录像几何关系（`atan2(W2.pos - W1.pos) == W2.rot`）判别第二把武器，同时支持顺时针与逆时针旋转序列。
   - `46104/46105/46106` 直接记录真实读条为 `m11sActiveWeaponCast`（使用 `AssaultFloorPredictor` 规则构造，不依赖时间轴发现顺序），空窗期将下一把武器以预测激活时间标为 `Risky: true`，支持 `46103`/`47086` 期间及武器间隔期提前预站位。
5. **`AssaultEvolvedSword` / `Scythe` / `AxeStack`**：
   - `46109` 修正为 6y 宽矩形（`M11SRect60x6`）并在 `46109` 结算时清理；对非点名玩家以软 `Goal`（`GoalPriority: 100`）引导进 4+4 分摊，点名治疗互相避让；补充 `46109u` 至目录。
   - `46108` 排除查看者自身 ±10° 扇形于危险区外（仅保留队友扇形危险区与自身前景轮廓），并在 `46108` 结算时清理；补充 `46108u` 至目录。
   - `46403` -> `46107` 改为对全团显示 `"Party stack"` 提示并以软 `Goal` 引导至目标 6y 圈内，`46104` 读条结束兜底清理；补充 `46104u` 至目录。
6. **`Explosion`（`46112` / `47036`）实机 `CastInfo.TargetLocation` 缺失修复**：
   - `46112` / `47036` 为 `CastType=12`、`TargetArea=false` 自目标技能，Helper 实体站在 60y×10y 直线中点，而 `ActorCast` 包内 `Pos` 为后方 30y 起点。FFXIV 客户端仅将 `TargetArea=true` 技能的 `Pos` 写入 `CastInfo.TargetLocation`，导致 `ReplayWorldCapture` 与 `LiveWorldSampler` 读取到 `0`/旧落点/施法者中心。
   - 新增 `src/Replay/LiveCastLocationCache.cs`（在 `MasterPlayerPlugin` 订阅 `PromeEventBus.OnStartCast` 缓存包内 `EffectPosition` 与可选包朝向，切图和卸载时清理）并接入 `ReplayWorldCapture` / `LiveWorldSampler`；同时在 `BozjaEncounter.M11STheTyrant.cs` 对 `46112` / `47036` 增加中点退化兜底 `M11SResolveCenteredLineOrigin`（当 `spell.Location` 为零或等于 `actor.Position` 时按 `actor.Position - 30 * Forward(rot)` 还原后边起点）。

- 定向验证（SDK `10.0.303`，`FFXIV_SQPACK=C:\Games\ffxiv_game\sqpack`）：
  - `dotnet run --project tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP5`：退出 `0`，**4/4 PASS**（含新增 `M11S TheTyrant Recorded 2026-12-09 ARR Replay mechanics`）。
  - 录像未覆盖到 P2/P3（两轮均于 `UltimateTrophyWeapons` 灭团），P2/P3 实机行为仍待后续录像或实机验证（not verified in-game）。
