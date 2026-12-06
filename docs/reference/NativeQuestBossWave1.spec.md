# NativeQuestBossWave1 Spec（Batch `20261206-QuestBossWave1`）

## 1. 范围与 CN Lumina 核表

本批次将 8 个不含 `QuestBattle.RotationModule` 的 Heavensward / Stormblood / Shadowbringers 单人剧情 `BossModule` 原生迁移至 `MasterPlayer`（`Presets/Quests/SoloWave1/` + `Presets/Quests/Entries/`），统一默认启用（`ScriptManager.IsScriptEnabled`）：

| BMR 源模块 | GroupID / 任务名 | CFC / T | NameID / PrimaryOID | Arena | MP 入口 |
|---|---|---:|---|---|---|
| `Heavensward.Quest.MSQ.OneLifeForOneWorld.WarriorOfDarkness` | `67885` 纠缠不清的宿命 | `194` / `592` | `5240` 暗之战士 / `0x17CD` | `36` 边形 `R=19.5` `@ (0, 0)` | [WarriorOfDarkness.cs](../../Presets/Quests/Entries/WarriorOfDarkness.cs) |
| `Stormblood.Quest.Job.Dragoon.DragonSound.Faunehm` | `68450` 红血之龙骑士 | `273` / `714` | `6347` 法乌涅姆 / `0x1CDD` | 圆 `R=25` `@ (4, 248.5)` | [Faunehm.cs](../../Presets/Quests/Entries/Faunehm.cs) |
| `Stormblood.Quest.MSQ.Naadam.Ovoo` | `68051` 那达慕 | `246` / `688` | EObj 无垢的大地 / `0x1EA4E1` | 圆 `R=20` `@ (354, 296.5)` | [Ovoo.cs](../../Presets/Quests/Entries/Ovoo.cs) |
| `Stormblood.Quest.MSQ.ReturnOfTheBull.Lakshmi` | `68508` 英雄归来 | `282` / `403` | `6385` 吉祥天女 / `0x1FD2` | 方 `23` `@ (250, -353)` | [Lakshmi.cs](../../Presets/Quests/Entries/Lakshmi.cs) |
| `Stormblood.Quest.MSQ.TheResonant.FordolaRemLupis` | `68086` 于里昂热的秘策 | `269` / `684` | `6104` 芙朵拉·雷姆·卢普斯 / `0x1B7D` | 方 `19.5` `@ (0, 0)` | [FordolaRemLupis.cs](../../Presets/Quests/Entries/FordolaRemLupis.cs) |
| `Shadowbringers.Quest.Job.Dancer.SaveTheLastDanceForMe.AethericShadow` | `68790` 最精彩的演出 | `671` / `868` | `8493` 染污意 / `0x2AC7` | 圆 `R=20` `@ (73.6, -743.6)` | [AethericShadow.cs](../../Presets/Quests/Entries/AethericShadow.cs) |
| `Shadowbringers.Quest.MSQ.TheGreatShipVylbrand.SecondOrderRocksplitter` | `69551` 威尔布兰德扬帆起航 | `764` / `954` | 碎岩 / `0x3187` | `24` 边形 `R=26.5` `@ (0, 0)` | [SecondOrderRocksplitter.cs](../../Presets/Quests/Entries/SecondOrderRocksplitter.cs) |
| `Shadowbringers.Quest.Role.TheSoulOfTemperance.Sophrosyne` | `68808` 光荣的被驱逐者 | `673` / `870` | `8777` 节德 / `0x29CE` | 圆 `R=20` `@ (-651.8, -127.25)` | [Sophrosyne.cs](../../Presets/Quests/Entries/Sophrosyne.cs) |

CN `sqpack`（`Action` 表）全量 64 项唯一 AID 均存在且 `ExtraCastTime100ms == 0`。

## 2. 机制契约与边界说明

- **不自动执行动作或交互**：按 `NativeQuestControl.spec.md` 省略源中的 `ActionsToExecute`（后跳、Deflect、Siphon 特殊动作、ClosedPosition、Repose 自动咏唱）、`WantDismount` 与 `InteractWithTarget` / `ForcedMovement`，完整保留几何提示、目标优先级、前景连线与避险/目标安全区。
- **独立封装与共用时钟**：通过 `IsQuestBossWave1`、`UsesRawNpcClock` 与 `PrimaryDutyActionId`（读取本地回放或实时 `DutyActions`）接入 `BozjaEncounter`，不改变现有 `QuestControl` / `RoleDefense` / `EndwalkerMsqSolo` 契约。
- **特色机制对齐**：
  - `WarriorOfDarkness`：`Skydrive`（Icon `23`、`5.1d`、AID `6686` 清除）、`SkydrivePuddle`（`0x1EA19C` `EventState != 7` 毒圈障碍）、`TargetPriorityHandler`（`Knight 0x17CE` 连线被保护者、`BladeOfLight 0x1EA19E` 优先级切换）及 `Overpower`/`UnlitCyclone`/`RollingBlade`/`UtterDestruction`。
  - `Faunehm`：`Enervation`（`SID 1401` 映射 `0x1CDF` `R3` Goal，权重 `100`）、`DarkStar` 全屏与 `AbyssicBuster`/`Heavensfall`。
  - `Ovoo`：15y 接近即拉怪（`PullWhileUntargetable: true`），三阶段切换（`0x1B38` 可选中 → P1、`0x1B3A` 可选中 → P2、`CFC != 246` 结束），`DrawOvoo` `KeepOnPhaseChange`，`ActivateOvoo`/`ProtectOvoo`/`ProtectSadu` 优先级链。
  - `Lakshmi`：`Deflect`（依据 `PrimaryDutyActionId == 10006u` 切换 `R2` / `R18` Goal）、`FordolaShield`（`0x1EA080` R4 安全区与 `+5s` 反向圆禁区）、`BlissfulHammer`（Icon `109`、`12.1f`、AID `9874`）、`BlissfulSpear` 十字与 `ThePallOfLight` 分摊（`MinStackSize: 1`）。
  - `FordolaRemLupis`：`Siphon`（`SID 780` 禁攻 `-3`）、`TerminusEst`（`9106` `+0.8d` 预判非中点 `0x1BCA`、`9108` 清除）与 `Skullbreaker`（R12）。
  - `AethericShadow`：`ForebodingAura`（`0x2ACB` 存活黑水障碍）、`WhelmingLoss`（7 步 `BozjaExaflare` 按施法者位置推进）、`Anguish`、`Dread`、`BitterLove`。
  - `SecondOrderRocksplitter`：玩家进战即拉怪、`Breakthrough` 多矩形 `SDUnion(SDInvertedRect)` 顺分摊与提示、`Bulldoze`（`22957` 队列、`Danger` 首圈与 `22955|22956` 出队）、`Uplift` 三段同心圆、`BombTether`（`TetherID 97` 拦截矩形精确起点方向与 `Alphinaud 0x30FE` 连线）、`Grenade2` `-1` 优先级及 `0x3107 HP == 1 || CFC != 764` 退出。
  - `Sophrosyne`：P0（`HolyBlur`、`Focus` 动态长度 `BaitAwayChargeCast` 含纯预伤不发 `"Tankbuster cleave"` 全局提示）切至 `BossP2 0x29D0` 可选中 → P1 7 组件与 `0x29D0` 全灭或 `CFC != 673` 退出。

## 3. 离线验证与证据边界

- **差分回归（`--filter=QuestBossWave1`，`exit 0`）**：`9/9` 用例全通过（Lumina 客户端表 + 8 场地网格与 8 Boss 源差分及冷激活/阶段切换/退出）。
- **受影响共享消费者（`--no-build`，`exit 0`）**：`EndwalkerMsqSoloDuels`（`5/5`）、`Quest control batch`（`15/15`）、`Role defense batch`（`8/8`）。
- **生产构建与实际 DLL 冒烟**：`MasterPlayer.csproj -p:CI=true` `exit 0`（0 错 14 既有警告，DLL SHA256 `ECDDAC1AE065349A9A6DCB8C128ADF84811A61733D28536999614C9953AAFC54`）；`--native-replay=QuestBossWave1,EndwalkerQuest,WorthyOfHisBack` `exit 0`（8 项 Wave 1 入口 + `EndwalkerQuest` + `WorthyOfHisBack` 全数 PASS）；`--scripts-only --no-build` 跑通 `586` 内置编过入口与 `1044` 条 `^PASS ` 后于既有无关 `RunFaded` 中止。
- **按 `AGENTS.md §4.3`**：本批全目录回归 `0` 次；全量仍为离线合成验证，尚未实机验证（`not verified in-game`）。
