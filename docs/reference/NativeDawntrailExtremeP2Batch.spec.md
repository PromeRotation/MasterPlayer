# 曦光之遗迹 7.x 极神第二批（永恒女王 / 泽莲尼娅）

原生入口：`Presets/Trials/Entries/QueenEternalExtreme.cs`（`masterplayer.trial.ex3-queen-eternal`，Territory `1243` / CFC `1017`）与 `Presets/Trials/Entries/ZeleniaExtreme.cs`（`masterplayer.trial.ex4-zelenia`，Territory `1271` / CFC `1031`）。模型、目录与时间轴位于 `Presets/Trials/DawntrailExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

两作模型定向差分（`5/5`）、受影响消费者复验（`DawntrailExtremeP1` `5/5`、`EndwalkerExtreme` `16/16`）与生产实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex3QueenEternal`：`ContentFinderCondition 1017` <-> `Territory 1243`，`Primary 0x4677` / `BNpcName 13029`（P2 Boss `0x4678`，`DefaultBounds Rectangle(20x20)` / `HalfBounds Rectangle(20x10, Center=(100,0,110))` / `WindBounds Rect+WindBridge` / `EarthBounds Left+Right+Bridge` / `IceBounds Donut/Cross` / `P2Bounds` 复杂分离台，`SampleRadius=20f`）。
  - `Ex4Zelenia`：`ContentFinderCondition 1031` <-> `Territory 1271`，`Primary 0x47C6` / `BNpcName 13861`（`Circle(16f)` 与 P2 `DonutArena(2f, 16f)`，`Center=(100,0,100)`，`SampleRadius=16f`）。
- **动作时序**：
  - 客户端 `sqpack` 核表确认全部目录规则 AID `ExtraCastTime100ms = 0`（除显式列出的非零项外）；Ex3 非零前摇：`41013/41042`=10；Ex4 非零项：`43187/43188/43448/43449/43231/43233`=7、`43191/43192`=62、`43193/43540..43544/43545`=4。
- **公共接入与修复**：
  - 扩展 `DawntrailExtremeCatalog.Definitions`、`BozjaDelubrumTimeline.DawntrailExtreme.cs`、`BozjaEncounter.EndwalkerExtreme.cs`（`TransitionEwExPhase` 为 `Ex3QueenEternal` 保留 `ArenaChanges` 状态）、`BozjaEncounter.DawntrailExtreme.cs`（精确分发各作清空/事件并新增 `DtExDonutSectorSdfTemplate` 解析式与 `DtExInvertedPolySdfAdapter`）、`BozjaRegression.Cll3.cs`（`CFC 1017/1031` 映射及 `ActiveTiles` `Colors.AOE` 颜色对齐）及 `BozjaRegression.DawntrailExtremeP1.cs`（限定 P1 客户端动作核表范围至 `Ex1Valigarmanda`/`Ex2ZoraalJa`）。
  - 移除 `BuildEx3QueenEternal` 与 `BuildEx4Zelenia` 中的阻塞型 `0xFFFFFFFFu` 空状态，改为直接挂接在首步 `DtEx3P1Aethertithe`（`EwExCastStart` + `EwExCastEnd`）与 `DtEx4BlessedBarricade`/`DtEx4AlexandrianThunderIIplusIII`。

## 模型合同与关键对齐

- **Ex3QueenEternal（CFC 1017 / T1243）**：
  - 两阶段切换（`BossP1 Hp==1 && Cast 41034` 及 `BossP2 0x4678` 存活判定，`BossP1` 死亡不提前结束 P2）与各风/土/冰/P2 场地变换（`ArenaChanges` 随 `KeepOnPhaseChange` 跨阶段保留）。
  - 对齐 `Aethertithe`、`Retribute`、`ProsecutionOfWar`、`DivideAndConquer*`、`LegitimateForce`（`3.1f` 与 `Danger` 仅首个激活）、`Aeroquell`（`MaxSize = int.MaxValue`、完成清理与禁 `PredictedDamage`）、`AeroquellTwister`（`Obstacle: true`）、`MissingLink`、`WindOfChange`、`LawsOfEarthBurst1/2`、`GravityPillar`/`GravityRay`、`MeteorImpact`/`WeightyBlow`、`Coronation`/`AtomicRay`、`AbsoluteAuthority*`（`Puddles`、`ExpansionBoot` `MaxSize = int.MaxValue`、`Heel` 零 `PredictedDamage`、`Knockback` `OnCastFinished`）、`LawsOfIce`（`Freezing`）、`Rush`（`0.2f`）、`IceDart`（即时激活+坦克伤害）、`RaisedTribute`、`RadicalShift*`（`JeunoClipperHelper.BuildFromRelative` 12 顶点十字区）、`DimensionalDistortion`（`1.1d` 且 `FutureAOEs` 先行 `Colors.AOE`）、`TyrannysGrasp*`（只对 `targets` 禁踩塔）与 `RoyalBanishment`。
- **Ex4Zelenia（CFC 1031 / T1271）**：
  - 三阶段切换（P0 → P1 `BlessedBarricade` `43189` → P2 `PerfumedQuietusVisual` `43191`）、8 组内外玫瑰磁砖状态（`FloorTiles` / `ActiveTiles`）与 `RosebloodDrop` 选敌优先级 `0`。
  - 对齐 `Towers1`、`ShockSpread`/`ShockAOE`、`SpecterOfTheLost`（`TankbusterTether` 无 `PredictedDamage`）、`EscelonsFall`、`StockBreak`、`Towers2`、`SpearpointPushAOE`/`SpearpointPushBait`（去重通用 AOE 输出，自身安全点 `default` 时钟）、`AlexandrianThunderII`（`Colors.AOE` 未来锥面与 `RotationInt 0x8000` 序列推进）、`AlexandrianThunderIIISpread`/`AOE`、`ThunderSlash`（`Count > 2` 标红）、`AlexandrianThunderIV`、`DonutSectorTowers`（初始解析 `DtExDonutSectorSdfTemplate` + 泛洪后 `DonutSegmentV` `Math.SinCos` 顶点序 + `SDIntersection`）、`Emblazon`（`0UL` 初始禁踩及 4 标记后转 `~Allowed` + `SDIntersection`）、`AlexandrianBanishII`/`III`/`TargetHint`（`"Stack!"` 与相对 `Center` 多边形）、`ThornyVine`、`PowerBreak`、`ValorousAscensionRect` 与 `HolyHazard`。

## 验证与限制

- 模型差分：`--filter="DawntrailExtremeP2"`（`task-20393`）退出 `0`，5 场景全 PASS（`DawntrailExtremeP2Client`、`Ex3QueenEternalFullTest`、`Ex3QueenEternalColdReset`、`Ex4ZeleniaFullTest`、`Ex4ZeleniaColdReset`）。
- 受影响消费者复验（`task-20358`）：`--filter="DawntrailExtremeP1"`（`5/5`）与 `--no-build --filter="EndwalkerExtreme"`（`16/16`）均退出 `0`。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-20397`）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `13758542C91E790CCFA2721A2D1D81ED85FB6C2E69BF9BF0E9875FC3D7FD92BD`。
  - `ScriptSmoke` `--native-replay=Ex3QueenEternal,Ex4Zelenia,Ex1Valigarmanda`（`task-20406`）退出 `0`，全部通过（`Ex1Valigarmanda`、`Ex3QueenEternal`、`Ex4Zelenia`）。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-20406`）验证全部 `530` 个内置入口独立 Roslyn 编译（含 `QueenEternalExtreme.cs`、`ZeleniaExtreme.cs`）与其余检查共 `995` 项 `PASS`（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
