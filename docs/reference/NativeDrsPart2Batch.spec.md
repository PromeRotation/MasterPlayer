# 女王古殿（零式）第二批：女王卫兵 / 誓约之三位一体 / 女王

原生入口：复用 `Presets/Foray/Entries/DelubrumSavage.cs`（`masterplayer.foray.delubrum.savage`，Territory `937` / CFC `761`）。模型、目录与时间轴位于 `Presets/Foray/DelubrumSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

证据目录 `.tmp/drs-part2-20261204/`。三作模型定向差分、共享消费者复验（`DrsPart1`、`DRN3`、`DRN6`）与生产实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。既有 `DRN5` 仍按原规格维持现状，零式共 6 个剩余/第一+第二批模块已全部完成。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：`ContentFinderCondition 761` <-> `Territory 937`；`DRS4QueensGuard` `Primary 0x30C3` / `NameID 9838`、`DRS6TrinityAvowed` `Primary 0x30DC` / `NameID 9853`、`DRS8Queen` `Primary 0x3114` / `NameID 9863`。
- **动作时序**：三作全部规则 AID 经客户端 `sqpack` 核表确认 `ExtraCastTime100ms` 均为 `0`。
- **公共接入与修复**：
  - 接入 `BozjaCatalog`（`DrsPart2Catalog.Definitions`）、`BozjaEncounter.AllianceTrash`（`IsDrsPart2` + `UpdateDrsPart2`）、`BozjaDelubrumTimeline`（`BuildDrs4`/`BuildDrs6`/`BuildDrs8` 与阶段报告）、`BozjaEncounter`（64 槽派对与生命周期重置）、`BozjaEncounter.Output`、`BozjaScript`（前景轮廓、移动投影、象棋折线、优先级标记、`CoatOfArms` 四边格挡弧、雪球/保护罩轮廓）及 `BozjaRegression.Cll3`（`DrsPart2SpecialMode` 与 `DrsPart2Movements` 对比）。
  - 修复 `DrsPart2StartCast` / `DrsPart2FinishCast` 在 `!IsDrsPart2` 时必须返回 `false`（防止提前短路其他区域 `Start`/`Finish` 链路），以及 `DrsPart2FinishCast` 内按 `rule.Actions.Contains(spell.ActionId)` 过滤防止跨规则误清空。

## 模型合同与关键对齐

- **DRS4QueensGuard（CFC 761 / T937）**：
  - 实现 P0 → P1（全四守卫 `!Targetable`）→ P2（Knight+Warrior `Hp<=1 && !Targetable`）→ P3（Soldier+Gunner `Hp<=1 && !Targetable`，仅 `Primary.Destroyed` 停机）四阶段状态机与时间轴。
  - 对齐 `ArenaChange` 25 码缩圈（`0x13 0x00020001`）与 `SpellforgeSteelstingHint`；`OptimalOffensiveSword`/`OptimalOffensiveShield` 量化冲锋与 `OptimalOffensiveShieldKnockback`（`cast.Location`，`ignoreImmunes: true`）；`UnluckyLot`；`AboveBoard` 大小炸弹状态机与 64 槽翻转；`WindsOfWeight`；`OptimalPlay*`；`GreatBallOfFire`；`QueensShotUnseen`/`TurretsTourUnseen` 弱点视线；`FieryPortent`/`IcyPortent`（`GlobalHints` 读写追踪）；`PawnOff`（仅 `22585`）；`TurretsTour`；`CoatOfArms` 四方位格挡与仅诊断 `Drs4ForbiddenTargets`（不扩大 PR 控制）；`Fracture`。
- **DRS6TrinityAvowed（CFC 761 / T937）**：
  - 实现开场状态与全部 6 条 `AllegiantArsenal` 武器顺序分支时间轴（仅由前两次武器预告定序且不因后续预告被 `Unknown` 覆盖），`Drs2ActorCast` 通用 `Cast != null` 推进与 `Drs2Condition` 默认 `maxOverdue = 1f`（`Staff2` 显式保留 `10f`）。
  - 对齐 `ArenaChanges`（`0x11` Default、`0x12`/`0x13` 东/西移除与 `0x00080004` 还原 + Clipper64 `Drs6ArenaChange1Template`）、`WrathOfBozja`/`WrathOfBozjaBow` 坦克分摊提示（含非坦克 `"GTFO from tank!"` 原版提示极性）、`FlamesOfBozja1/2`（`OnCastFinished` 清场与 `Effect 22841` 计数）、`QuickMarchBow1/2`/`QuickMarchStaff1` 强行军、`ShimmeringShot1/2`（分离 `0x16`/`0x17` MapEffect、居中 10×10 `RectangleTemplate`、`WENormal`/`WEInverted` 校验）、`ElementalImpact`（`0.3f` 浮点加算精准时钟）、`FreedomOfBozja1/2`、`BladeOfEntropy` 与 `GleamingArrow`。
- **DRS8Queen（CFC 761 / T937）**：
  - 实现 P0（`ArenaChange` 保留跨阶段）→ P1（`Hp<=1 || 23034` 触发 `GodsSaveTheQueen`）状态机，Diamond/Square 场地切换（`0x19`）。
  - 对齐 `QueensWill`/`QueensEdict`（十字网格与 `0x1C`/`0x1D` + 眩晕计数 + 3 步安全格序列）、`NorthswainsGlow`、`CleansingSlashSecond`、`GodsSaveTheQueen`、`MaelstromsBolt`（球体/保护罩绘制与计数）、`WindsOfWeight`、`QueensShot`/`TurretsTourUnseen` 弱点、`OptimalOffensive`/`OptimalOffensiveKnockback`（`cast.Location`，`ignoreImmunes: true`）、`UnluckyLotAetherialSphere`、`JudgmentBlade`、`PawnOff`、`OptimalPlay*`、`TurretsTour`、`HeavensWrathAOE`/`HeavensWrathKnockback`（仅 AOE 写导航、击退独立预览）、`FieryIcyPortent`（`SpecialMode` 诊断与提示）及 `AboveBoard`。

## 验证与限制

- 模型差分：`--filter="DrsPart2"`（`model23.log`）退出 0，7 场景全 PASS（`DrsPart2Client`、`DRS4` 2/2、`DRS6` 2/2、`DRS8` 2/2）。
- 共享消费者复验：`--filter="DrsPart1"`（`drspart1.log`）6/6 PASS、`--filter="DRN3"`（`drn3.log`）13/13 PASS、`--filter="DRN6"`（`drn6.log`）8/8 PASS，均退出 0。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `build01.log` 退出 0（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `ACCD4856B249F1EEB3B6522AFE353079611E4530DF92811B6BF9DAA287F88090`。
  - `replay02.log`（`--native-replay=Drs4,Drs6,Drs8,Drs1,DelubrumPhantomSavage`）退出 0，`PASS production Drs1 / Drs4 / Drs6 / Drs8` 及 `DRS5 Phantom` 全部通过。
  - `scripts02.log`（`--scripts-only`）验证 516 个内置入口独立 Roslyn 编译与 458 项 Catalog/Settings/区域检查 PASS（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 0 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；`CoatOfArms` `ForbiddenTargets` 保持仅诊断、不修改 PR 控制；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
