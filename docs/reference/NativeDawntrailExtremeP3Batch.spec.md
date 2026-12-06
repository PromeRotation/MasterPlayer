# 曦光之遗迹 7.x 极神第三批（永远之暗 / 格莱杨拉波尔 / 恩欧）

原生入口：`Presets/Trials/Entries/NecronExtreme.cs`（`masterplayer.trial.ex5-necron`，Territory `1296` / CFC `1062`）、`Presets/Trials/Entries/DoomtrainExtreme.cs`（`masterplayer.trial.ex7-doomtrain`，Territory `1308` / CFC `1077`）与 `Presets/Trials/Entries/EnuoExtreme.cs`（`masterplayer.trial.ex8-enuo`，Territory `1362` / CFC `1116`）。模型、目录与时间轴位于 `Presets/Trials/DawntrailExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

三作模型定向差分（`7/7`）、受影响消费者复验（`DawntrailExtremeP1` `5/5`、`DawntrailExtremeP2` `5/5`、`EndwalkerExtreme` `16/16`）与生产实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。本批完成后 `Dawntrail/Extreme`（连同既有 `Ex6GuardianArkveld`）待迁归零。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex5Necron`：`ContentFinderCondition 1062` <-> `Territory 1296`，`Primary 0x490B` / `BNpcName 14093`（`Rectangle(20x12)`、`MementomoriSplit` 两端分离通道、`GrandCross` `Circle(20f)` 与 `Prisons` 4 座 17.5 码六角牢房，`Center=(100,0,100)`，`SampleRadius=20f`）。
  - `Ex7Doomtrain`：`ContentFinderCondition 1077` <-> `Territory 1308`，`Primary 0x4A37` / `BNpcName 14284`（`Car 1/2/3p1` 车厢多变矩形场地及 `SafeWalls` 防护墙、`Overdraught` 矩形列车车厢、`Aether` `Circle(22f)` / `Center=(-400,0,-400)`）。
  - `Ex8Enuo`：`ContentFinderCondition 1116` <-> `Territory 1362`，`Primary 0x4DC1` / `BNpcName 14749`（`Circle(20f)` 与 Adds 阶段 `Circle(40f)`，`Center=(100,0,100)`，`SampleRadius=20f`/`40f`）。
- **公共接入与修复**：
  - 扩展 `DawntrailExtremeCatalog.Definitions`、`BozjaDelubrumTimeline.DawntrailExtreme.cs`（`BuildEx5Necron`、`BuildEx7Doomtrain`、`BuildEx8Enuo`）、`BozjaEncounter.DawntrailExtreme.cs`（新增 `DtExInvertedConeSdfTemplate : SbExSdfTemplate` 解析式反向锥 SDF 并接入分发/清零）、`BozjaEncounter.EndwalkerExtreme.cs`（为 `Ex5Necron` 保留跨阶段牢房规则），`BozjaEncounter.Output.cs`（通用 AOE 提示排除列表与 `VacuumAOE` `"GTFO from voidzone!"`）与 `BozjaRegression.Cll3.cs`（`Prisons.DrawArenaBackground` 阶段对齐）。

## 模型合同与关键对齐

- **Ex5Necron（CFC 1062 / T1296）**：
  - 对齐 `BlueShockwave`、`FearOfDeath` / `FearOfDeathAOE`（显式 `DateTime?` 激活）、`ColdGripExistentialDread`、`MementoMori`（`SplitArena` / `SmiteOfGloom` / `ChokingGraspMM`）、`Aetherblight`（`ModelState` 顺序旋转 `604..607` + 四段 `Shockwave` 队列）、`GrandCross`（`Circle(20f)`、`AzureAether1/2` 连线、`GrandCrossRect` `RectangleTemplate(4.5f, 100f)`、双轮 `Shock` 塔与 `NeutronRing`）、`LimitBreakAdds` 选敌优先级、`Prisons`（牢房切场 + 3 传送门 `Teleporters`、`SpreadingFearInterrupt` 打断全局提示）、`Slow`（`SID 3464` 严格仅文本提示 `"You were slowed! Get cleansed fast."`，零自动驱散/光阴神）及 `MassMacabre`（`44595u` 量化塔与 `MacabreMark` 禁踩掩码）。
- **Ex7Doomtrain（CFC 1077 / T1308）**：
  - 忠实遵循上游 `WIP` 作用域（Car 1、Car 2、Car 3p1、Intermission；Car 3p2–Car 6 上游注释未启用），提取 `DtEx7Arenas` 静态类消除初始化环，对齐 `DeadMansOverdraught`（在 `EwExCastEnd` 激活）、`DeadMansExpress`/`Windpipe`/`Blastpipe`（保留上游 `DeadmansExpressWindpipeBlastpipe.cs` 未递增 `NumCasts` 与 `-0.003f * DtEx1Rad` 朝向，以及 `approxHitBoxRadius = 0.499f` 防壁截断误差）、`Electray`、`LightningBurst`/`AetherialRay` 全局坦克死刑提示及 `OID.Aether` `SinglePhase` 退出契约。
- **Ex8Enuo（CFC 1116 / T1362）**：
  - 修正全角/半角几何模板（`PtDonutSectorTemplate` 40°/60°/20° 与 `FanTemplate` 100°/60°）及 `50032u`/`50033u` 映射，实现 `GenericBaitStack` 完整逻辑（`DenseAiryEmptiness` 与 `DimensionZero` 的 `SDOutsideOfUnion`/`DtExInvertedConeSdfTemplate`/`EwExInvertedRectSdfTemplate`、`onlyShowOutlines == false` 无描边、`"Shared"` 预测伤、`DimensionZero` 3 击后清零），对齐 `NaughtGrowsWildCharge` 反向/正交矩形与角色顺序、`VacuumAOE`（`Obstacle: true` 进 `TemporaryObstacles`）、`MeltdownWait`/`DeepFreeze`（`"NoMovement"`/`"Freezing"`）、`AddsPhase`（`BeaconInTheDark` 死亡缩回 20f、`DrainTouch` 打断、`CurseoftheFlesh` `SID 3943` 严格仅提示零自动驱散）及 `NaughtHunts`（`GenericChasingAOEs` 双轮圆禁区 `8.9f/7f`、`PredictedPosition` 方向角与 `"GTFO from chasing aoe!"`）。

## 验证与限制

- 模型差分：`--filter=DawntrailExtremeP3`（`task-21469`）退出 `0`，7 场景全 PASS（Lumina Client、`Ex5Necron` x2、`Ex7Doomtrain` x2、`Ex8Enuo` x2）。
- 受影响消费者复验（`task-21474`，`--no-build`）：`DawntrailExtremeP1`（`5/5`）、`DawntrailExtremeP2`（`5/5`）、`EndwalkerExtreme`（`16/16`）全部退出 `0`。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-21480`）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `4F9887A9CC7180F27781F4D9AAC46454C1D6624DDC214321ADF5BE8A6700A5D5`。
  - `ScriptSmoke` `--native-replay=Ex5Necron,Ex7Doomtrain,Ex8Enuo,Ex3QueenEternal`（`task-21537`）退出 `0`，4 项全部 `PASS production ...`。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-21537`）验证全部 `533` 个内置入口独立 Roslyn 编译（含 `NecronExtreme.cs`、`DoomtrainExtreme.cs`、`EnuoExtreme.cs`）与其余检查共 `991` 项 `PASS`（后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
