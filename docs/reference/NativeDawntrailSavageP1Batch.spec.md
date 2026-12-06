# 阿卡狄亚零式登天斗技场·轻量级 P1（M01S 黑猫 / M02S 蜂蜂小甜心 / M03S 野蛮爆弹）

原生入口：`Presets/Raids/Entries/BlackCatSavage.cs`（`masterplayer.raid.blackcatsavage`，Territory `1226` / CFC `986`）、`Presets/Raids/Entries/HoneySavage.cs`（`masterplayer.raid.honeysavage`，Territory `1228` / CFC `988`）与 `Presets/Raids/Entries/BomberSavage.cs`（`masterplayer.raid.bombersavage`，Territory `1230` / CFC `990`）。模型、目录与时间轴位于 `Presets/Raids/DawntrailSavage/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。

模型定向差分（`DawntrailSavageP1` `4/4`）、受影响消费者复验（`ForayTowersFinal` `3/3`）、生产 CI 构建与实际 DLL 专项均已通过，三项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `M01SBlackCat`：`ContentFinderCondition 986` <-> `Territory 1226`，`Primary 0x4329` / `BNpcName 12686`（分身 Soulshade `0x432A`、LeapTarget `0x432B`、Copycat `0x432D`；16 格 `BlackCatNormalArena` 动态破坏/修复场地与 33 条规则）。客户端核表 `ExtraCastTime100ms`：`37981/37983/38015/38017/38019/38021/37963 = 10`（1.0s）。
  - `M02SHoneyBLovely`：`ContentFinderCondition 988` <-> `Territory 1228`，`Primary 0x422D` / `BNpcName 12685`（Sweetheart `0x422F`、毒沼 `0x1EBAA1`；圆半径 `20` 场地与 25 条规则）。客户端核表 `ExtraCastTime100ms`：`37275/37276/37292/37293/39805/37288 = 10`、`37254/37255/37272/37264/37265/39692/39693 = 7`、`37268 = 16`、`37290 = 40`、`39972/39973/39974 = 63`。
  - `M03SBruteBomber`：`ContentFinderCondition 990` <-> `Territory 1230`，`Primary 0x42C6` / `BNpcName 13356`（Clone `0x42C9`、Bombarino `0x42CA`、Bomb `0x42C8`、ShortFuse `0x42C7`；正方形 `15` 与 Fusefield 镂空多边形切换场地及 27 条规则）。客户端核表 `ExtraCastTime100ms`：`37848..37851/37854..37857 = 8`、`39656..39659/39724/39726/39896/39898 = 12`、`37916/37917 = 5`。
- **公共接入与修复**：
  - 新增 `Presets/Raids/DawntrailSavage/`（`DawntrailSavageCatalog.cs`、`BozjaDelubrumTimeline.DawntrailSavage.cs`、`BozjaEncounter.DawntrailSavage.cs`、`BozjaEncounter.M01SBlackCat.cs`、`BozjaEncounter.M02SHoneyBLovely.cs`、`BozjaEncounter.M03SBruteBomber.cs`）与 3 个入口文件；`src/Scripting/ScriptManager.cs` 默认启用上述 3 个入口。
  - 修复 `BlackCatSavage.cs`、`HoneySavage.cs`、`BomberSavage.cs` 命名空间与 `[MechanicScript]` 位置构造签名以通过独立编译与主工程构建。
  - `BozjaEncounter.DawntrailSavage.cs` 对已激活 `BozjaRuleKind.Aoe` 在 `StartDawntrailSavage`/`FinishDawntrailSavage` 返回 `false` 使全部 `Aoe` 规则经基类 `Casts` 管道；`ObserveDawntrailSavageTether` 向 `M01STether` 透传 `cancel` 以处理 `OnUntethered` 解绑。
  - `JeunoGeometry.cs` 新增 `JeunoClipperPolygonTemplate.InvertedDistance` 与 `DtSavClipperSdfTemplate`（`!Polygon.Contains` 短路 `0f`、安全多边形内返回正向 `EdgeDistance`），对齐上游 `SDPolygonWithHolesBase.DistanceInverted`。

## 模型合同与关键对齐

- **M01SBlackCat**：对齐 `ArenaChanges`（16 格网格与破损瓦片）、双 `NineLives2` 分支（`ProteansFirst` / `CleavesFirst`）、`Mouser` 高危格就地持久化标记、`GrimalkinGaleShockwave` `spell.Location` 原点与击退、`CastStackSpread` 类子类无 `PredictedDamage`（`QuadrupleSwipe`/`DoubleSwipe`/`Nailchipper`/`GrimalkinGaleSpread`）以及 `RainingCatsTether` 首线时钟、`M01SForegroundLines` 与断线回收。
- **M02SHoneyBLovely**：对齐 `DropSplashOfVenom`、`HoneyBeeline`/`TemptingTwist`/`HoneyBeelineBeat`/`TemptingTwistBeat`/`Loveseeker`/`Fracture1..3`（原点使用 `spell.Location`）/`BlindingLoveBait`（`MaxDangerColor = 2`）/`PoisonStingBait` 等 `OnEventCast` 计数、`StageCombo` 精确小数角、Beat1/2/3 与 `AlarmPheromones`、`PoisonStingVoidzone` 临时障碍标记及 `RottenHeart`。
- **M03SBruteBomber**：对齐 `M03SLariatResolve` 与 `M03SDiveboom` 精确组件激活顺序、`SimpleAOEs`/`SimpleKnockbacks` `OnEventCast` 计数、`Diveboom`/`BombarianSpecialKnockback` `spell.Location` 原点、`BarbarousBarrage1/2`、`TagTeamLariatCombo` 正向导航标志及反转 Clipper 多边形边界、`FinalFusedown`、`Fusefield`（0x13 MapEffect 切换镂空安全场）、`BombarianSpecial`、`FusesOfFury` 与 `FuseOrFoe`。

## 验证与限制

- 模型差分与共享消费者（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP1`（`task-25162`）退出 `0`，**4/4 PASS**（Lumina/Bounds [1.8s]、M01SBlackCat [2.8s]、M02SHoneyBLovely [0.6s]、M03SBruteBomber [0.2s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=ForayTowersFinal` 退出 `0`，**3/3 PASS**（验证共用 `JeunoGeometry`/Bozja 改动未回退 FTB4/BA4）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-25206`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `F00DBE1AFAE8DB5DAFB2D2DEBBD0348470CF478A23A9D9613FCC97E2EC7C6A32`。
  - `ScriptSmoke` `--native-replay=M01SBlackCat,M02SHoneyBLovely,M03SBruteBomber,BlackCatNormal`（`task-25378`）退出 `0`：`BlackCatNormal`、`M01SBlackCat`、`M02SHoneyBLovely` 与 `M03SBruteBomber`（默认启用、区域边界、预览与危险发布、通用躲避抑制、逆 `Seek`、Stop 清理）全部 `PASS`。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-25382`）完成全部 `541` 个内置入口独立 Roslyn 编译（含 3 个新零式入口）及 Catalog/Settings/行为断言（后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，退出码 `1`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
