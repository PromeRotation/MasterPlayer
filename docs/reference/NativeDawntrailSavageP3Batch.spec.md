# 阿卡狄亚零式轻量级4 / 中量级2 M04S & M06S（`20261205-DawntrailSavageP3`）

原生入口：
- `Presets/Raids/Entries/WickedThunderSavage.cs`（`masterplayer.raid.wickedthundersavage`，Territory `1232` / CFC `992`），对应 `M04SWickedThunder`
- `Presets/Raids/Entries/SugarRiotSavage.cs`（`masterplayer.raid.sugarriotsavage`，Territory `1259` / CFC `1022`），对应 `M06SSugarRiot`

模型、目录与时间轴位于 `Presets/Raids/DawntrailSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`DawntrailSavageP3` `3/3` `exit 0`）、受影响消费者复验（`DawntrailSavageP2` `3/3`、`SugarNormal` `3/3`、`EndwalkerExtreme` `16/16`，均 `exit 0`）、生产 CI 构建（`0` 错误 `14` 既有警告）与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `M04SWickedThunder`：`ContentFinderCondition 992` <-> `Territory 1232`，`Primary 0x43AA` / `BNpcName 13057`（`49` 条规则，`M04SP1DefaultArena` / `M04STransitionArena` / `M04SP2DefaultArena` / `M04SP2CircleArena` / `M04SP2TowersArena`，`ExtraCastTime` 计 `19` 个 AID）。
  - `M06SSugarRiot`：`ContentFinderCondition 1022` <-> `Territory 1259`，`Primary 0x479F` / `BNpcName 13822`（`32` 条规则，`SugarNormalArena.Default` / `River` 与 `DawntrailSavageCatalog.M06SLavaArena`，`ExtraCastTime` 计 `25` 个 AID）。
- **公共接入**：
  - 扩展 `Presets/Raids/DawntrailSavage/`（`DawntrailSavageCatalog.cs` 新增 `M06SRiverAoePoly`、世界 float32 差值 `M06SBridge*Rel`、`PolygonVertices` 双精度 `Math.SinCos` 与 `Electray` `BozjaRuleKind.Artillery`；`BozjaEncounter.DawntrailSavage.cs`、`BozjaEncounter.M04SWickedThunder.cs`、`BozjaEncounter.M06SSugarRiot.cs`）及 `Presets/Trials/EndwalkerExtreme/BozjaEncounter.EndwalkerExtreme.cs:1028`（`Math.Asin` float 强转），并在 `src/Scripting/ScriptManager.cs` 注册默认启用。
  - 新增 `Presets/Raids/Entries/WickedThunderSavage.cs` 与 `Presets/Raids/Entries/SugarRiotSavage.cs`。

## 模型合同与关键对齐

- **M04SWickedThunder**：修复 P2 过渡期 `!ended` 前查 `m04sBossP2` 与 `M04SActorCreated` 分发；实现 `Electray` `0x43AC` 炮台创建/回放追踪与 `38379u` 清理及导航；修复 `m04sEwHuntBaitsMask` 逐帧与 `38367u` 清理；对齐浮点字面量时钟（`0.1f`/`1.1f`/`4.6f`/`8.1f`/`11.6f`/`8.9f`）、角度乘结合律、`PredictedDamageType.None`（`WideningNarrowingWitchHuntBait` / `LightningCageWitchgleam` / `SunriseSabbathElectronStream`）、`UniformStackSpread` `maxStackSize = int.MaxValue`、`SafeColor` `Risky` 标志、`Sabertail` Future/Imminent 序 + 量化坐标 + `M04SRaycastRect`（对齐 `Intersect.RayAABB`）、`ForkedFissures` `WildCharge` 归一化/导航/`AddHints` 以及 `RainingSwords` `NumCasts` 于 `38423u` 递增。
- **M06SSugarRiot**：对齐浮点时钟（`0.7f` `Moussacre`、`7.3f` `WaterIIIBait`、`9.1f` `LightningStorm`、`1.6f`/`1.4f` Voidzone）、`WaterIIIBait` `Tankbuster`、`"Quicksand"` `Risky: false`、`ArenaChanges` / `LightningStormHint` 默认 `Risky: true`、`DtSavClipperSdfTemplate(M06SRiverAoePoly)` 与世界 float32 差值风雷桥多边形、实时 `0x1EBD91u`/`0x1EBD92u` 预测与定量化 Voidzone 清理、`TasteOfThunderFire` `42632u`/`42634u` 清理及 `DoubleStyle3` / `WantJump` / `Desert` / `Adds` 优先级 / `LavaArena` / `MousseDripTowers` 完整契约（保持非反转 `0x00800040u` 河流危险语义，不复制上游 `RiverAOE.InvertForbiddenZone` 静态残留缺陷）。

## 验证与限制

- 模型差分与受影响消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP3`（`task-30833`）退出 `0`，**3/3 PASS**（`Lumina CFC BNpcName Action ExtraCastTime and Arena Bounds parity [1.9s]`、`M04S WickedThunder full mechanics P1 IonCluster Transition P2 Sabbaths FlameSlash Sunrise SwordQuiver parity [3.8s]`、`M06S SugarRiot full mechanics ColorRiot DoubleStyle Desert AddsPriority RiverJump Highlightning Lava parity [1.0s]`）。
  - 受影响消费者（`task-30838`，`--no-build`）退出 `0`：`DawntrailSavageP2` **3/3 PASS**、`SugarNormal` **3/3 PASS**、`EndwalkerExtreme` **16/16 PASS**。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-30843`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `9962E20EB0BFF5C786B79E6F09351A33E09EB9413BFC9BF47DBA87537C4E146E`。
  - `ScriptSmoke` `--native-replay=M04SWickedThunder,M06SSugarRiot,M07SBruteAbombinator`（`task-30859`）退出 `0`：3 项实际 DLL 回放（含修复测试等距站位碰撞后的 `RunM06SSugarRiot`）全部通过。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-30863`）完成全部 `557` 个内置入口独立 Roslyn 编译（含 `WickedThunderSavage.cs`、`SugarRiotSavage.cs`）及 `458` 项 Catalog/Settings/行为断言（共 `1015` `PASS`，后在既有无关 Territory `932` `RunFaded` `Single()` 冲突抛异常中止）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；实机客户端行为未验证（not verified in-game）；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
