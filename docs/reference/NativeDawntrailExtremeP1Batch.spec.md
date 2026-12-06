# 曦光之遗迹 7.x 极神第一批（艳翼蛇鸟 / 佐拉加）

原生入口：`Presets/Trials/Entries/ValigarmandaExtreme.cs`（`masterplayer.trial.ex1-valigarmanda`，Territory `1196` / CFC `833`）与 `Presets/Trials/Entries/ZoraalJaExtreme.cs`（`masterplayer.trial.ex2-zoraal-ja`，Territory `1201` / CFC `996`）。模型、目录与时间轴位于 `Presets/Trials/DawntrailExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

两作模型定向差分（`5/5`）、共享消费者复验（`EndwalkerExtreme` `16/16`）与生产实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex1Valigarmanda`：`ContentFinderCondition 833` <-> `Territory 1196`，`Primary 0x4118` / `BNpcName 12854`（`Rectangle(40x30)`，`Center=(100,0,100)`，`SampleRadius=20f`）。
  - `Ex2ZoraalJa`：`ContentFinderCondition 996` <-> `Territory 1201`，`Primary 0x42B5` / `BNpcName 12882`（`Rectangle(40x40, rot=45°)`，`Center=(100,0,100)`，`SampleRadius=20f`，并在 `SmallBounds` 与 `NW/NEPlatformBounds` 动态缩放）。
- **动作时序**：
  - 客户端 `sqpack` 核表确认全部目录规则 AID `ExtraCastTime100ms = 0`（除显式列出的非零项外）；Ex1 非零前摇/施法偏移：`36850`=5、`38340/36817/38339`=53、`36825/36821/36823/36848`=8、`36858`=10、`36829`=20、`36831`=8、`36834`=9、`36860`=16、`36866`=9、`36872`=30、`36871`=33、`37452`=30；Ex2 非零项：`37755..37758`=10、`37774`=6、`39322..39325`=10。
- **公共接入与修复**：
  - 新增 `DawntrailExtremeCatalog.Definitions`、`Presets/Trials/Entries/ValigarmandaExtreme.cs`、`Presets/Trials/Entries/ZoraalJaExtreme.cs`，接入 `BozjaCatalog`、`AllianceTrashCatalog.IsScript`（默认启用 `masterplayer.trial.ex1-valigarmanda` 与 `masterplayer.trial.ex2-zoraal-ja`）、`BozjaDelubrumTimeline`、`BozjaEncounter.EndwalkerExtreme`（`IsDawntrailExtreme` 分发）、`BozjaEncounter.Cll3`（`BeginDtEx1Frame()`）、`BozjaEncounter.cs`（`Ex2ZoraalJa` 动态 `SampleRadius`）、`BozjaEncounter.Hoof.cs`（`0x411Au`/`0x4118u` 选敌优先级）、`BozjaEncounter.Output.cs` 与 `BozjaScript.cs`（`EndwalkerExtremeSpecialMode`）。
  - 共享辅助（`BozjaEncounter.DawntrailExtreme.cs`）：`EwExTowers*`、`EwExWildCharge*`、`EwExRectSdfTemplate` / `EwExInvertedRectSdfTemplate` 与 `EndwalkerExtremeSpecialMode`。

## 模型合同与关键对齐

- **Ex1Valigarmanda（CFC 833 / T1196）**：
  - 多分支三段阶段机（含 `0xB0000u` 阶段分叉）；对齐 `Spikesicle`、`SphereShatter`、`Stance`（`CharringCataclysm` / `ChillingCataclysm` / `CracklingCataclysm`）、`NorthernCross`、`VolcanicDrop` / `VolcanicDropPuddle`、`MountainFire` / `MountainFireCone`、`RuinfallTower` / `RuinfallKnockback` / `RuinfallAOE`、`FireScourgeOfFire` / `Voidzone`（`0.9f`）/ `FireScourgeOfIce`、`IceScourgeOfFireIce`、`FireIceScourgeOfThunder`、`ThunderScourgeOfFire` / `ThunderScourgeOfIceThunder`、`ThunderPlatform`、`HailOfFeathers`、`FeatherOfRuin`、`BlightedBolt`、`ThunderousBreath`、`ArcaneLighning`、`IceTalon`、`Beacons` 与 `CalamitousCry` / `CalamitousEcho`。
- **Ex2ZoraalJa（CFC 996 / T1201）**：
  - 完整时间轴与动态边界；对齐 `DawnOfAnAgeArenaChange`（空心菱形 `JeunoClipperPolygonTemplate`）与 `SmallBounds` / `NWPlatformBounds` / `NEPlatformBounds`、`MultidirectionalDivide*`、`ForwardBackwardHalf`、`HalfFull`、`RegicidalRage`、`ChasmOfVollokFangSmall` / `ChasmOfVollokFangLarge` 与左结合 `ChasmOfVollokPlayer`、`ForgedTrack`（`1.4f/1.9f/1.3f` 经 `AllianceRaidwideActivation`）与 `ForgedTrackKnockback`、`DrumOfVollokPlatforms` / `DrumOfVollok` / `DrumOfVollokKnockback`、`AeroIII`、`DutysEdge`、`BurningChains`、`ProjectionOfTriumph` / `ProjectionOfTurmoil`、`BitterWhirlwind` 与 `HalfCircuit*`。

## 验证与限制

- 模型差分：`--filter="DawntrailExtremeP1"`（`task-19086`）退出 `0`，5 场景全 PASS（`DawntrailExtremeP1Client`、`Ex1ValigarmandaFullTest`、`Ex1ValigarmandaColdReset`、`Ex2ZoraalJaFullTest`、`Ex2ZoraalJaColdReset`）。
- 受影响消费者复验：`--no-build --filter="EndwalkerExtreme"` 退出 `0`（16/16 PASS）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-19165`，补充 `AllianceTrashCatalog.IsScript` 注册后重编）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `FC04849DE0B54700D2A7894675097E5DFDF7D0A4317505900A3D8F1BDFC84828`。
  - `ScriptSmoke` `--native-replay=Ex1Valigarmanda,Ex2ZoraalJa,Ex4Barbariccia` 退出 `0`，全部通过（`Ex4Barbariccia`、`Ex1Valigarmanda`、`Ex2ZoraalJa`）。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-19199`）验证全部 `528` 个内置入口独立 Roslyn 编译（含 `ValigarmandaExtreme.cs`、`ZoraalJaExtreme.cs`）与前序/无关检查共 986 项 `PASS`（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
