# 黄金黎明新月岛·血之魔之塔 P1（恶魔板 / 星头三兄弟 / 大理石龙）

原生入口：`Presets/Foray/Crescent/Entries/ForkedBloodDemonTablet.cs`（`masterplayer.foray.forked.blood.demontablet`，Territory `1252` / CFC `1018`）、`Presets/Foray/Crescent/Entries/ForkedBloodDeadStars.cs`（`masterplayer.foray.forked.blood.deadstars`，Territory `1252` / CFC `1018`）与 `Presets/Foray/Crescent/Entries/ForkedBloodMarbleDragon.cs`（`masterplayer.foray.forked.blood.marbledragon`，Territory `1252` / CFC `1018`）。模型、目录与时间轴位于 `Presets/Foray/ForkedTowerBlood/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

三作模型定向差分（`4/4`）、相关已验消费者引用（`DawntrailExtremeP3` `7/7`、`Crescent FTB0SanguineRecluse` `1/1`；最终仅修改 FTB2 专属死亡逻辑后未重复运行无关通过项）与实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `FTB1DemonTablet`：`ContentFinderCondition 1018` <-> `Territory 1252`，`Primary 0x470A` / `BNpcName 13760`（默认中心 `(700, 0, 379)`，矩形与旋转带洞/圆弧形切割多边形场地，21 条常驻/状态期规则）。
  - `FTB2DeadStars`：`ContentFinderCondition 1018` <-> `Territory 1252`，`Primary 0x4786` / `BNpcName 13737`（`Triton` / `Phobos` `0x4788` / `Nereid` `0x4787` / `DeadStars` `0x478D` / `Deathwall` `0x1EBDAC`，中心 `(-800, 0, 360)`，48 边形缺口起始场 / `Circle(30f)` / `FistFight` 环场，29 条规则）。
  - `FTB3MarbleDragon`：`ContentFinderCondition 1018` <-> `Territory 1252`，`Primary 0x3974` / `BNpcName 13838`（中心 `(-337, 0, 157)`，48 边形缺口起始场 / `Circle(30f)`，20 条规则）。
- **公共接入与修复**：
  - 新增 `Presets/Foray/ForkedTowerBlood/`（`ForkedBloodCatalog.cs`、`BozjaDelubrumTimeline.ForkedBlood.cs`、`BozjaEncounter.ForkedBlood.cs`、`BozjaEncounter.Ftb1DemonTablet.cs`、`BozjaEncounter.Ftb2DeadStars.cs`、`BozjaEncounter.Ftb3MarbleDragon.cs`）与 3 个入口脚本；`src/Scripting/ScriptManager.cs` 默认启用上述 3 个入口。
  - `BozjaAoe` 新增可选 `BrightSafeColor` 对齐亮绿安全区着色（`BozjaScript.cs` 传 `safe:`、`BozjaRegression.Cll3.cs` 映射 `Colors.Safe`）。
  - `BozjaEncounter.cs` 移除 `IsForkedBlood` 对旧额外读条时间分支，与 `BossModule.CastFinishAt` 统一对齐。
  - 修复实际 DLL `ScriptSmoke` 检出的 `FTB2DeadStars` DeathWall 销毁引用置空问题：保留已销毁 `ftb2DeathWall` 引用并改为同帧顺序推进三阶段转场及 `UpdateForkedBlood` 后置退场清场，避免 Phase 0/1 提前清理导致残留危险区。

## 模型合同与关键对齐

- **FTB1DemonTablet（恶魔板）**：
  - 对齐 `ArenaChanges`（默认矩形缺口、`Rotation` 旋转洞轮转倒角及 `Complete` 30x66 矩形）、`DemonicDarkII`、`OccultChisel`（顺劈提示与死刑预测）、`RotationBig/Small` 与 `LacunateStream`（`FtbOffsetRectTemplate` 半室矩形）、`RayOfIgnorance` + `LandingSmall/Medium/Circle/Knockback`（击退投影与 `"About to be knocked into danger!"`）、`DemonographTowers`、`GravityTowers`（浮空/地面分组）+ `EraseGravity`、`PortentousCometeorBait`/`Cometeor`/`Comet`/`CometKnockback`（4 击 `FinishCast` 计数与击退投影）及 `Summon`/`SummonedDemons`。
  - **`DarkDefenses`（`SID 4355`）**：严格保持纯文本提示（`"Dispel {name}!"`）与诊断接口 `ForkedBloodDispelTargets()`（UI 显示 `"可驱散目标：...（仅诊断）"`），零自动驱散或辅助技能执行。
- **FTB2DeadStars（星头三兄弟）**：
  - 忠实对齐三阶段切换（`Phase 0 -> Phase 1` 经 `NpcYell 18519` / `Primary` / `Deathwall` 触发，`Phase 1 -> Phase 2` 经 `BossDeadStars.Hp <= 1` / `Deathwall` 触发，`Deathwall` 销毁退场），对齐 `DecisiveBattleStatus/AOEs`（按观测连线区分个人目标优先级）、`SliceNDice`、`PrimordialChaos`（初始化快照 `ftb2ChaosSnapTemps` 对齐 4 连色彩爆破至 `(++NumCasts & 3) == 0`）、`DeltaAttack`、`Firestrike1/2` 与 `FlameThrower`（共用 `FtbLineStackState`，非引线活人圆交集 + 双倍半宽躲避 + `"Shared"` + 仅引导者高亮 + `"GTFO from other stacks!"`）、`Snowboulder` + `SnowBoulderKnockback` + `ChillingCollision`（`ftb2SnowInit` 与矩形/脆弱通道安全色）、`Avalaunch`（`Wild charges 3` 入场激活与单图标即时加点）、`ElementalImpact`/`FireSpread`/`GeothermalRupture` 及 P1 `SixHandedFistfightArenaChange`/`CollateralDamage`。
- **FTB3MarbleDragon（大理石龙）**：
  - 对齐 `ArenaChange`（使用未量化 `Ftb3Center` `-337,0,157`）、`ImitationStar`/`WitheringEternity`/`WickedWater`（保留精确 `float` 延迟 `1.9f/2.6f/2.7f`）、`DraconiformMotion`/`Bait`（`EwExDir(180f * Ftb3Deg)` 精确反向矩形与 `-0.003f°`）、`ImitationRain 1..5` 与 `BallOfIce`/`ImitationIcicle`/`ImitationBlizzard`/`ImitationBlizzardTowers`（8 格冰柱序列与塔优先级）、`FrigidTwister`（`default` 激活与未量化相对位置进 `TemporaryObstacles`）、`FrigidDive`、`DreadDeluge`（`GlobalHint: true`）、`DamageUp`（`"Add enrage!"`）及 `LifelessLegacy`。
  - **`VulnerabilityDown`（`SID 2198`）**：严格保持纯文本提示（`"Dispel {name}!"`）与 `ForkedBloodDispelTargets()` 诊断输出，零自动驱散。

## 验证与限制

- 模型差分：`dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=ForkedBloodP1`（`task-23243`）退出 `0`，4 场景全 PASS（Lumina [2.0s]、FTB1 [0.9s]、FTB2 [2.8s]、FTB3 [1.3s]）。
- 关联消费者（在 FTB2 专属 DeathWall 修复前同一公共面下验证，本轮仅改 FTB2 专属逻辑故未重复重跑）：`DawntrailExtremeP3` `7/7`（`exit 0`）、`Crescent FTB0SanguineRecluse` `1/1`（`exit 0`）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-23243`）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `78BF2770266DB7B05A80F610FA1B37AC7C9C6878C8B96C9C2D8BC00A27ECDD46`。
  - `ScriptSmoke` `--native-replay=Ftb1DemonTablet,Ftb2DeadStars,Ftb3MarbleDragon,FTB0SanguineRecluse`（`task-23274`）退出 `0`：`Ftb1DemonTablet`（含 `DarkDefenses` 纯提示诊断）、`Ftb2DeadStars`（含 `DecisiveBattle` 与死亡清场）与 `Ftb3MarbleDragon`（含 `VulnerabilityDown` 纯提示诊断）均 `PASS native ...`，`RunFTB0SanguineRecluse` 同轮运行无异常。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-23280`）完成全部 `536` 个内置入口独立 Roslyn 编译（含 `ForkedBloodDemonTablet.cs`、`ForkedBloodDeadStars.cs`、`ForkedBloodMarbleDragon.cs`）及 Catalog/Settings/行为断言共 `994` 项 `PASS`（后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，退出码 `-532462766`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
