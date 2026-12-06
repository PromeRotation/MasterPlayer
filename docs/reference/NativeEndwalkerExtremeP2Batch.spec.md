# 晓月之终途 6.x 极神第二批（巴尔巴莉希娅 / 卢比坎特 / 高贝扎 / 泽罗姆斯）

原生入口：`Presets/Trials/Entries/BarbaricciaExtreme.cs`（`masterplayer.trial.ex4-barbariccia`，Territory `1072` / CFC `871`）、`Presets/Trials/Entries/RubicanteExtreme.cs`（`masterplayer.trial.ex5-rubicante`，Territory `1096` / CFC `924`）、`Presets/Trials/Entries/GolbezExtreme.cs`（`masterplayer.trial.ex6-golbez`，Territory `1141` / CFC `950`）与 `Presets/Trials/Entries/ZeromusExtreme.cs`（`masterplayer.trial.ex7-zeromus`，Territory `1169` / CFC `965`）。模型、目录与时间轴位于 `Presets/Trials/EndwalkerExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

四作模型定向差分（`9/9`）、共享消费者复验（`EndwalkerExtreme` `16/16`、`StormbloodExtreme` `7/7`）与生产实际 DLL 专项均已通过，四项源类型正式登记为 `mp_native_offline_verified`（`Endwalker/Extreme` 类别待迁归零）。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex4Barbariccia`：`ContentFinderCondition 871` <-> `Territory 1072`，`Primary 0x39CE` / `BNpcName 11398`（`Circle(20)` 48 边形）。
  - `Ex5Rubicante`：`ContentFinderCondition 924` <-> `Territory 1096`，`Primary 0x3D8C` / `BNpcName 12057`（`Circle(20)` 64 边形）。
  - `Ex6Golbez`：`ContentFinderCondition 950` <-> `Territory 1141`，`Primary 0x3F57` / `BNpcName 12365`（`Square(15)`）。
  - `Ex7Zeromus`：`ContentFinderCondition 965` <-> `Territory 1169`，`Primary 0x40AD` / `BNpcName 12586`（`Square(20)`）。
- **动作时序**：
  - 客户端 `sqpack` 核表确认全部目录规则 AID `ExtraCastTime100ms = 0`；前兆主目标读条（Ex4 `30080`=10；Ex5 `32006`=57；Ex6 `33892/33896/33887/33973/33956`=10、`33869`=20、`33905/33978`=30；Ex7 `35651/35654`=8、`35715/35677/35671/35670/35678/35679/36136/36090`=10）由客户端 `sqpack` 验证并对齐 `AllianceRaidwideActivation(actor, extra)`。
- **公共接入与修复**：
  - 接入 `EndwalkerExtremeCatalog.Definitions`、`AllianceTrashCatalog.IsScript`（默认启用 `masterplayer.trial.ex4-barbariccia`..`ex7-zeromus`）、`BozjaEncounter.AllianceTrash`（`AllianceRaidwideActivation(actor, double extra = 0)` 兼容上游 `Module.CastFinishAt(spell, extraDelay)`）、`BozjaEncounter.Wind` / `Time`（`EndwalkerExtremeAnimation`）/ `HeavyFlight`（`EndwalkerExtremePlayActionTimeline`）/ `Statuses`（`!IsEndwalkerExtreme`）/ `Output`（`Ex4 StiffBreeze` 与 `Ex5 ArchInferno` 为 `"GTFO from voidzone!"`、`Ex7 Nox` 为 `"GTFO from chasing aoe!"`）。
  - 共享辅助（`BozjaEncounter.EndwalkerExtreme.cs`）：`EwExUniformStackSpread*`（严格对齐上游 `CastStackSpread` 错位 `alwaysShowSpreads -> raidwideOnResolve` 传递导致的伤害预测行为）、`EwExBait*`（按上游 `BaitAway.BaitOrigin` 非量化 `+ Offset` 语义）、`EwExOutsideOfUnionSdfTemplate`、`EwExCapsuleSdfTemplate`，以及 P2 `Artillery` 规则的 `Casts` 可见/导航/结束清理分发（排除 `ImpactKnockback`）。

## 模型合同与关键对齐

- **Ex4Barbariccia（CFC 871 / T1072）**：
  - 单相完整时间轴；拉怪即激活 `StiffBreeze` 障碍（`0x39D0` `EventState != 7`），对齐 `SavageBarbery` / `HairRaid` / `BrutalRush`（`RayRectangleTemplate.Symmetric` 全宽 `4f`/`12f`）、`HairSprayDeadlyTwist` / `HairFlayUpbraid` / `BrittleBoulder` / `BoldBoulderTrample`、`Tangle` 连线、`WindingGale`（`PtDonutSectorTemplate`）/ `WindingGaleCharge`、`SecretBreezeCones` / `SecretBreezeProteans`、`VoidAeroTankbuster`（Target 半径 5 圆死刑）、`BoulderBreak`（分摊死刑）与 `ImpactKnockback`（6 码击退移动线与 `"About to be knocked into danger!"` 诊断，无 `ForbiddenZone`）。
- **Ex5Rubicante（CFC 924 / T1096）**：
  - 双阶段时间轴（`32006` 切换 P0→P1）；对齐 `OrdealOfPurgation`（三环状态 `2056` + `PATE 0x11D1` 图形索引 + `MapEffect(1..3)` 旋转、`33001` 触发）、`ArchInferno` 持续地面与动态轮转轨迹、`RadialFlagration`、`Flamesent` 小怪连线/扇形/点名、`Welts`（双阶段切换与全员分散无重复自排 `other` 禁区）、`Flamerake`（`MapEffect(4)` 十字+四矩形推进）、`ScaldingFleetFirst` / `Dualfire` / `FlamespireClaw` 诱导、`SweepingImmolation` 与 `PartialTotalImmolation`（`alwaysShowSpreads: true` 发伤预测）。
- **Ex6Golbez（CFC 950 / T1141）**：
  - 全单相时间轴；对齐 `GaleSphere`（4 轮 4 向波次与全局顺序提示 `Order: S -> ...`）、`AzdajasShadow`（`33912/33913` 预告提示）、`EventideFallTriad`（`33925/33920` 分组提示）、`VoidMeteor` / `FlamesOfEventide`（坦克换T/`Taunt!`/`Pass aggro!`） / `Cauterize` 诱导、`BurningShade` / `ImmolatingShade` / `VoidBlizzard` / `VoidAero` / `VoidTornado` / `AbyssalQuasar`、`DragonsDescent`（13 码无视免疫击退移动线与边界诊断，无 `ForbiddenZone`）、`DoubleMeteor`、`Explosion` 双塔分角色与禁区提示、`VoidStardust`（前 2 Danger、`AllianceRaidwideActivation(actor, 2.9f)`）。
- **Ex7Zeromus（CFC 965 / T1169）**：
  - 三阶段时间轴（`35853` / HP≤1 P0→P1、`35870` P1→P2）；对齐 `AbyssalEchoes`（`MaxCasts` 0↔5 动态门控）、`SableThread`（全宽 12 矩形分担排序与 `Hide behind tank!`）、`DarkMatter`、`ForkedLightningDarkBeckons`、`VisceralWhirl`、`VoidBio`（`Angle.AnglesCardinals[1] == -0.003f.Degrees()` 胶囊前向预测）、`BondsOfDarkness`、`DarkDivides`、`FlareTowers` / `FlareScald`、`SparklingBrandingFlare`、`Nox`（追踪预测与 `"GTFO from chasing aoe!"`）、`BigBangSpread` / `BigCrunchSpread`、`MeteorImpactCharge`（连线顺序、Clipper 阴影多边形与首帧绘制后缓存对齐）、`BlackHole`、`FracturedEventide`（21 连 ±7° 0.5s 扇形序列）、`FlowOfTheAbyssSpreadStack` / `AkhRhai` 与 `ChasmicNails`。

## 验证与限制

- 模型差分：`--filter="EndwalkerExtremeP2"`（`task-18243`）退出 `0`，9 场景全 PASS（`EndwalkerExtremeP2Client`、`Ex4BarbaricciaFullTest`、`Ex4BarbaricciaColdReset`、`Ex5RubicanteFullTest`、`Ex5RubicanteColdReset`、`Ex6GolbezFullTest`、`Ex6GolbezColdReset`、`Ex7ZeromusFullTest`、`Ex7ZeromusColdReset`）。
- 受影响消费者复验：`--no-build --filter="EndwalkerExtreme"` 退出 `0`（16/16 PASS）；`--no-build --filter="StormbloodExtreme"` 退出 `0`（7/7 PASS）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-18305`）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `759CBCD427E182F8838703808525EA4B33E35F04E9948BD10A6F2B15521C0A48`。
  - `ScriptSmoke` `--native-replay=Ex4Barbariccia,Ex5Rubicante,Ex6Golbez,Ex7Zeromus,Ex1Zodiark`（`task-18344`）退出 `0`，5 项全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-18344`）验证全部 `526` 个内置入口独立 Roslyn 编译（含 `BarbaricciaExtreme.cs`、`RubicanteExtreme.cs`、`GolbezExtreme.cs`、`ZeromusExtreme.cs`）与前序/无关检查共 993 项 `PASS`（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
