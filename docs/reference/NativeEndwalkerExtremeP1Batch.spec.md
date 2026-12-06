# 晓月之终途 6.x 极神第一批（佐迪亚克 / 海德林 / 终结之讴）

原生入口：`Presets/Trials/Entries/ZodiarkExtreme.cs`（`masterplayer.trial.ex1-zodiark`，Territory `993` / CFC `803`）、`Presets/Trials/Entries/HydaelynExtreme.cs`（`masterplayer.trial.ex2-hydaelyn`，Territory `996` / CFC `791`）与 `Presets/Trials/Entries/EndsingerExtreme.cs`（`masterplayer.trial.ex3-endsinger`，Territory `998` / CFC `846`）。模型、目录与时间轴位于 `Presets/Trials/EndwalkerExtreme/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

三作模型定向差分（`7/7`）、共享消费者复验（`StormbloodExtreme` `7/7`）与生产实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `Ex1Zodiark`：`ContentFinderCondition 803` <-> `Territory 993`，`Primary 0x324D` / `BNpcName 10456`。
  - `Ex2Hydaelyn`：`ContentFinderCondition 791` <-> `Territory 996`，`Primary 0x34ED` / `BNpcName 10453`。
  - `Ex3Endsinger`：`ContentFinderCondition 846` <-> `Territory 998`，`Primary 0x38BF` / `BNpcName 10448`。
- **动作时序**：
  - `Ex1Zodiark`：规则 AID `ExtraCastTime100ms = 0`；前兆读条 `AlgedonTL (26604)` / `AlgedonTR (26605)` 经客户端 `sqpack` 核表确认 `ExtraCastTime100ms = 10`（`cast100=70`）。
  - `Ex2Hydaelyn` 与 `Ex3Endsinger`：规则及关键时间轴 AID `ExtraCastTime100ms = 0`。
- **公共接入与修复**：
  - 接入 `BozjaCatalog`（`EndwalkerExtremeCatalog.Definitions`）、`AllianceTrashCatalog.IsScript`（默认启用 `masterplayer.trial.ex1-zodiark` / `ex2-hydaelyn` / `ex3-endsinger`）、`BozjaEncounter.AllianceTrash`（`IsEndwalkerExtreme` + `UpdateEndwalkerExtreme` 主目标死亡完成停机与清理）、`BozjaEncounter.PhantomSavage`（`ewExActiveRules`）、`BozjaEncounter`（64 槽派对、全生命周期复位、`EndwalkerExtremeStartCast` / `EndwalkerExtremeFinishCast` 隔离 `Artillery` 与通用 `Aoe`）、`BozjaEncounter.Statuses` / `Patriot` / `Wind` / `Seeker`（`MapEffect`） / `Crystals` / `Output` 与 `BozjaScript`（时间轴、背景与前景轮廓/连线/击退/重要玩家与敌人清单）。
  - 对齐公共辅助：`EwExUniformStack*`（`Styx` / `Echoes` / `ShiningSaber`，`Forbidden == 0` 时不产生 `PredictedDamage`）、`((float, float))Math.SinCos` 双精度强转以精确匹配上游 `Angle.ToDirection()` 与 `WPos.RotateAroundOrigin` 浮点舍入、`EwExHealer`（Job `6/24/28/33/40`）。

## 模型合同与关键对齐

- **Ex1Zodiark（CFC 803 / T993）**：
  - `Square(20)` 场地，9 项目录规则覆盖 `Kokytos`、P1–P9 `Paradeigma` + CW/CCW `AstralFlow` 顺逆转场预测、转场小怪、`AstralEclipse` 三轮火球安全线与序列清除、`Exoterikos` 边/后/三连印记去重、`Adikia`、`Algedon`、`Ania` 死刑与换T诊断、`Phlegethon` 及 `Styx`（6/7/8/9 击分摊）。
- **Ex2Hydaelyn（CFC 791 / T996）**：
  - `Circle(20)` 场地，17 项目录规则与双阶段 + 双武器分支（Staff / Chakram）动态重排时间轴；对齐 `CrystalOfLight`（`0x34F0`）触发 P0→P1 相位切换、`WeaponTracker`（`SID 2273` `0x1B4`/`0x1B5`/Sword 消失反手十字）、`Crystallize`（水四人/土全员/冰分散及前景/重要玩家标识）、`MousaScorn` 共享死刑、`HerosSundering` 扇形死刑、`IntermissionAdds` 连线/点亮水晶、`Lightwave1`/`Lightwave2`/`Lightwave3`（含 `PtDonutSectorTemplate` 绿色安全锥）、`ParhelicCircle`（六/三角全圆旋转）、`Parhelion`/`Subparhelion`、`Echoes` 与 `Spectrum`。
- **Ex3Endsinger（CFC 846 / T998）**：
  - `Circle(20)` 场地，10 项目录规则（对应上游拼写 `BossMod.Endwalker.Extreme.Ex3Endsigner.Ex3Endsinger`）与全单相时间轴；对齐 `Planets`（头半圆、红球、蓝球 25 码击退落点线与出界提示）、`Elenchos`（居中矩形 `13x80` 与对称中线矩形）、`TwinsongAporrhoia`（中头/危险头/安全头按 `RewindTwinsong` `SID 2056` `0x178..0x17A` 轮转推算）、`DespairUnforgotten`（4 种点名 + `RewindDespair` `SID 2397` 回溯、`Risky: false` 提示）、`Endsong`（连线 `189/181` 激活与断线移除）及 `Elegeia` / `Telomania` / `Hubris` / `Eironeia` / `UltimateFate` 计数。

## 验证与限制

- 模型差分：`--filter="EndwalkerExtreme"`（`task-17377`）退出 `0`，7 场景全 PASS（`EndwalkerExtremeClient`、`Ex1FullTest`、`Ex1ColdReset`、`Ex2FullTest`、`Ex2ColdReset`、`Ex3FullTest`、`Ex3ColdReset`）。
- 受影响消费者复验：`--no-build --filter="StormbloodExtreme"` 退出 `0`，7 场景全 PASS。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ..\..\MasterPlayer.csproj -p:CI=true`（`task-17405`）退出 `0`（0 错误、14 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `339BC915367B9C00E4703904406C10965BBD5F48DF39665816D6E4EA78C8EBF9`。
  - `ScriptSmoke` `--native-replay=Ex1Zodiark,Ex2Hydaelyn,Ex3Endsinger,Ex6Byakko`（`task-17409`）退出 `0`，4 项全部通过。
  - `ScriptSmoke` `--scripts-only`（`task-17413`）验证全部 `522` 个内置入口独立 Roslyn 编译（含 `ZodiarkExtreme.cs`、`HydaelynExtreme.cs`、`EndsingerExtreme.cs`）与 458 项检查共 980 PASS（后在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
