# NativeQuestBossWave2 & QuestZoneTargetWave2 Spec（Batch `20261207-QuestWave2`）

## 1. 范围与 CN Lumina 核表

本批次将 **19 个含真实战斗机制的 Quest `BossModule`**（`Presets/Quests/SoloWave2A/`、`SoloWave2B/`、`SoloWave2C/`）及 **12 个无状态选敌优先级 Quest `ZoneModule`**（`Presets/Quests/TargetPriority/QuestZoneTargetWave2Rules.cs`）原生迁移至 `MasterPlayer`，入口位于 `Presets/Quests/Entries/`（共 `+31` 入口，统一 `DefaultEnabled = true`、`Version = "1.0.0"`、`Author = "PromeRadar"`）。

### 1.1 19 个 Quest BossModule

| 分组 | BMR 源模块 | QuestID / 任务名 | CFC / T | PrimaryOID | 入口 |
|---|---|---:|---:|---|---|
| Wave2A | `Global.Quest.FF15Collab.Garuda.Garuda` | `68696` 风之使者 | `646` / `834` | `0x257A` | [FF15Garuda.cs](../../Presets/Quests/Entries/FF15Garuda.cs) |
| Wave2A | `Heavensward.Quest.MSQ.FlyFreeMyPretty.Grynewaht` | `67894` 启动欧米茄 | `222` / `633` | `0x195E` | [Grynewaht.cs](../../Presets/Quests/Entries/Grynewaht.cs) |
| Wave2A | `Stormblood.Quest.MSQ.EmissaryOfTheDawn.HostileSkyArmor` | `68612` 拂晓的少年 | `582` / `769` | `0x234B` | [HostileSkyArmor.cs](../../Presets/Quests/Entries/HostileSkyArmor.cs) |
| Wave2A | `Stormblood.Quest.MSQ.TheWillOfTheMoon.SaduHeavensflame` | `68683` 楔石洞 | `609` / `797` | `0x24A0` | [SaduHeavensflame.cs](../../Presets/Quests/Entries/SaduHeavensflame.cs) |
| Wave2A | `Endwalker.Quest.MSQ.AnUnforeseenBargain.P1Furcas.Furcas` | `70209` 一块面包的交易 | `910` / `1120` | `0x3D71` | [Furcas.cs](../../Presets/Quests/Entries/Furcas.cs) |
| Wave2A | `Dawntrail.Quest.MSQ.TakingAStand.TakingAStand` | `70438` 为守护笑容而战 | `983` / `1211` | `0x4211` | [TakingAStand.cs](../../Presets/Quests/Entries/TakingAStand.cs) |
| Wave2B | `Endwalker.Quest.MSQ.AsTheHeavensBurn.P1TerminusIdolizer.TerminusIdolizer` | `69975` 扩散的末日 | `804` / `1012` | `0x35E9` | [TerminusIdolizer.cs](../../Presets/Quests/Entries/TerminusIdolizer.cs) |
| Wave2B | `Endwalker.Quest.MSQ.AsTheHeavensBurn.P2TerminusLacerator.TerminusLacerator` | `69975` 扩散的末日 | `804` / `1012` | `0x35EC` | [TerminusLacerator.cs](../../Presets/Quests/Entries/TerminusLacerator.cs) |
| Wave2B | `Shadowbringers.Quest.MSQ.DeathUntoDawn.P1.TelotekGamma` | `69602` 死斗至黎明 | `780` / `977` | `0x3376` | [TelotekGamma.cs](../../Presets/Quests/Entries/TelotekGamma.cs) |
| Wave2B | `Shadowbringers.Quest.MSQ.DeathUntoDawn.P2.LunarOdin` | `69602` 死斗至黎明 | `780` / `977` | `0x3200` | [LunarOdin.cs](../../Presets/Quests/Entries/LunarOdin.cs) |
| Wave2B | `Shadowbringers.Quest.MSQ.DeathUntoDawn.P3.LunarRavana` | `69602` 死斗至黎明 | `780` / `977` | `0x3201` | [LunarRavana.cs](../../Presets/Quests/Entries/LunarRavana.cs) |
| Wave2B | `Shadowbringers.Quest.SorrowOfWerlyt.SleepNowInSapphire.P1GuidanceSystem.GuidanceSystem` | `69431` 飞翔吧，前往维尔利特！ | `740` / `925` | `0x2DFF` | [GuidanceSystem.cs](../../Presets/Quests/Entries/GuidanceSystem.cs) |
| Wave2B | `Shadowbringers.Quest.SorrowOfWerlyt.SleepNowInSapphire.P2SapphireWeapon.TheSapphireWeapon` | `69431` 飞翔吧，前往维尔利特！ | `741` / `926` | `0x2DFA` | [TheSapphireWeapon.cs](../../Presets/Quests/Entries/TheSapphireWeapon.cs) |
| Wave2C | `Shadowbringers.Quest.MSQ.ComingClean.Ranjit` | `69155` 废都拿巴示艾兰 | `680` / `860` | `0x295C` | [Ranjit.cs](../../Presets/Quests/Entries/Ranjit.cs) |
| Wave2C | `Shadowbringers.Quest.MSQ.VowsOfVirtueDeedsOfCruelty.ArchUltima` | `69218` 纯白誓约、漆黑密约 | `702` / `893` | `0x2C85` | [ArchUltima.cs](../../Presets/Quests/Entries/ArchUltima.cs) |
| Wave2C | `Shadowbringers.Quest.Role.NyelbertsLament.Bovian` | `69162` 奈贝尔特的后悔 | `686` / `876` | `0x2977` | [Bovian.cs](../../Presets/Quests/Entries/Bovian.cs) |
| Wave2C | `Shadowbringers.Quest.Role.TheHardenedHeart.TadricTheVainglorious` | `68783` 摇摆的天平 | `678` / `873` | `0x2919` | [TadricTheVainglorious.cs](../../Presets/Quests/Entries/TadricTheVainglorious.cs) |
| Wave2C | `Shadowbringers.Quest.Role.TheHuntersLegacy.BalamQuitz` | `68812` 勇敢的猎人 | `691` / `875` | `0x29EE` | [BalamQuitz.cs](../../Presets/Quests/Entries/BalamQuitz.cs) |
| Wave2C | `Shadowbringers.Quest.Role.TheLostAndTheFound.Yxtlilton.Yxtlilton` | `68806` 古代大再生魔法 | `679` / `874` | `0x29B0` | [Yxtlilton.cs](../../Presets/Quests/Entries/Yxtlilton.cs) |

### 1.2 12 个无状态选敌 Quest ZoneModule

`PincerManeuver`（T287/CFC347）、`ViolatorsWillBeShot`（T228/CFC302）、`ADangerousProposition`（T237/CFC307）、`TheRematch`（T257/CFC318，`0x52C => -4`）、`TheBeastWithin`（T329/CFC378，`0x5F3 => -1`，省略 Obj4 `Physick` 自动奶）、`TheThreatOfSuperiority`（T266/CFC324）、`InTheEyesOfGodsAndMen`（T301/CFC343）、`UnderneathTheSultantree`（T270/CFC335）、`FortuneFavorsTheBole`（T473/CFC411）、`ICouldHaveTrancedAllNight`（T502/CFC439）、`WhenItRains`（T862/CFC663）、`InCrimsonItBegan`（T659/CFC464）。

## 2. 机制契约与边界说明

- **省略自动循环/交互/自动治疗**：所有 `QuestBattle.RotationModule` / `UnmanagedRotation` 自动技能循环、自动治疗（含 `AutoLamitt` 与 `TheBeastWithin` `Physick`）、`ActionsToExecute`（`Warpstrike`、`PyreticBooster`、`Starstorm` 等）、`InteractWithTarget`、`WantDismount`、`ForcedMovement` 与 `WithConnection`/`WithInteract` 均省略；保留其中的战斗选敌优先级（`Grynewaht`、`TakingAStand`、`LunarRavana`、`ArchUltima`、`TadricTheVainglorious`）。
- **未迁保留 `bmr_pending`**：`ZenosP1`（无战斗机制，仅 `HienAI`）、`Tturuhhetso`（导航合同未闭合）、`AnAntidoteForAnarchy`（含自动 Esuna），以及其余 61 个纯寻路/多 Objective 状态/Territory 已被占用的 `QuestBattle` ZoneModule。
- **上游已知 defect 记录**：`PolygonBoundaryIndex2D.Build` 对旋转/偶边正多边形可能越界；`TheWillOfTheMoon.AutoYshtola(BossModule, WorldState)` 与 `P3LunarRavana.GrahaAI(BossModule, WorldState)` 两参构造函数不符合 `RotationModule<R>` 单参要求，相关回归在触发点之后采用原生验证。

## 3. 离线验证与登记

- `MasterPlayer.csproj -p:CI=true`（SDK 10.0.303）：退出码 `0`，0 错误，迁移 `Presets/` 与 `src/` 为 0 警告。
- `MasterPlayer.RegressionTests --filter=QuestBossWave2,QuestZoneTargetWave2,QuestBossWave1,QuestControl,RoleDefense,QuestTargetPriority`：退出码 `0`，`32/32` PASS。
- `MasterPlayer.ScriptSmoke --native-replay=QuestBossWave2A,QuestBossWave2B,QuestBossWave2C,QuestZoneTargetWave2,QuestBossWave1`：退出码 `0`，`46` 条 PASS。
- `bmr_migration_audit.py --check`：退出码 `0`，总计更新为 `1136` 已验 / `77` 待迁 / `1` 待复核 / `45` 排除（`+31`）。
- 全部为离线构建与合成/oracle 验证，**未在游戏实机中验证**（`not verified in-game`）。
