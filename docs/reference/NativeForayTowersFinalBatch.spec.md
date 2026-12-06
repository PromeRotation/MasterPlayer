# 黄金黎明新月岛·血之魔之塔终章 & 巴尔德西昂兵武塔终章（魔陶洛斯 / 奥兹玛原型）

原生入口：`Presets/Foray/Crescent/Entries/ForkedBloodMagitaur.cs`（`masterplayer.foray.forked.blood.magitaur`，Territory `1252` / CFC `1018`）与 `Presets/Foray/Entries/BaldesionProtoOzma.cs`（`masterplayer.foray.baldesion.protoozma`，Territory `827` / CFC `639`）。模型、目录与时间轴位于 `Presets/Foray/ForkedTowerBlood/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript`、`BozjaScript` 与公共几何/导航门面输出；BMR 仅作源码与测试 oracle。随着这两项完成，`ForkedTowerBlood`（4/4，连同前期 `FTB0SanguineRecluse`）与 `BaldesionArsenal` 全部 Boss 模块均已完成原生接入。

模型定向差分（`ForayTowersFinal` `3/3`）、受影响消费者复验（`ForkedBloodP1` `4/4`）、生产 CI 构建与实际 DLL 专项均已通过，两项源类型正式登记为 `mp_native_offline_verified`。

## 客户端 Lumina 核表与公共接入

- **区域与实体**：
  - `FTB4Magitaur`：`ContentFinderCondition 1018` <-> `Territory 1252`，`Primary 0x46E3` / `BNpcName 13947`（三方块平台、无敌导体 `0x46EB`/`0x46EC`、`UniversalConduit 0x46F9`、匕首 `0x46E6`、星形长矛 `0x46E4`；Clipper 旋转方台减形多边形边界与 16 条规则）。客户端核表 `ExtraCastTime100ms`：`41543=11`、`41547=14`、`41562=10`、`41563=10`、`41568=3`、`41572=8`、`41573=5`、`41575=8`。
  - `BA4ProtoOzma`：`ContentFinderCondition 639` <-> `Territory 827`，`Primary 0x25E8` / `BNpcName 7981`（奥兹玛阴影 `0x25E9`、陨石怪 `0x25EB`、辅助体 `0x2629`、黑洞塔 `0x1EA1A1`、球体 `0x25EA`；Clipper 三爪平台与环道减形场，中心 `Ba4Center` 经精确 `RelRotatedRectContour` / `BuildFromRelative` 原点平移构造，13 条常驻规则）。
- **公共接入与修复**：
  - 扩展 `Presets/Foray/ForkedTowerBlood/`（`ForkedBloodCatalog.cs`、`BozjaDelubrumTimeline.ForkedBlood.cs`、`BozjaEncounter.ForkedBlood.cs`、新增 `BozjaEncounter.Ftb4Magitaur.cs` 与 `BozjaEncounter.Ba4ProtoOzma.cs`）并新增 2 个入口脚本；`src/Scripting/ScriptManager.cs` 默认启用上述 2 个入口。
  - 修复 `JeunoGeometry.cs` 中 `RelRotatedRectContour`、`RelRotatedSquareContour` 与 `JeunoClipperHelper.BuildFromRelative` 先在相对原点构形再平移，消除约 700y 世界坐标偏移导致的 `5.9e-5` Clipper SDF 浮点相消误差。
  - `BozjaEncounter.Cll3.cs`、`Presets/Alliance/Trash/BozjaEncounter.HeavyFlight.cs`、`Presets/Foray/Bozja/BozjaScript.cs` 与 `Presets/Foray/Bozja/BozjaEncounter.Output.cs` 接入位置帧快照、`ForkedBloodPlayActionTimeline`、`ForkedBloodSpecialMode`（`Pyretic`）及 `GTFO from aoe!` 分组抑制列表。

## 模型合同与关键对齐

- **FTB4Magitaur（魔陶洛斯）**：
  - 对齐 `UnsealedAura`、`Unseal`（近/远目标筛选与方块安全区）、`AssassinsDagger`（忠实复用 `RefSort.QuickSort` Lomuto 右轴快速排序 `Ftb4QuickSortDaggers` 选前 6 线危险区及 sticky `Danger`）与 `CriticalAxeLanceBlow`。
  - 对齐 `ForkedFury`、`AuraBurstHoly` / `AuraBurstHolyRaidwide` / `ArcaneRecoil`（共用 `ftb4RecoilConduits` 无敌导体与坦克优先引线） / `ArcaneReaction`、`SagesStaff`（继承 `GenericBaitStack` 仅由时间轴 `.ResetComp` 清理而非 `41567` Effect 移除）。
  - 对齐 `RuneAxeStatus` / `RuneAxeAOEs` / `RuneAxeSmallSpreadAOEs`（按 status 计数与安全方格内外模板引导分摊/分散及 `"Too many targets, mechanic potentially unsolveable!"`）与 `HolyLance` / `HolyIV` / `HolyIVHints`；`Ftb4SpecialMode`（`Unseal` / `RuneAxe` 等诊断状态提示）。
- **BA4ProtoOzma（奥兹玛原型）**：
  - 对齐 `TransitionAttacks`（圆/月环/三角矩分形转场精确 `7.8d` 窗口与数量裁剪）、`AutoAttacksCube`（3 人 45 次连发与 `4.3d` / `2.6d` 重装）、`AutoAttacksPyramid` / `AutoAttacksStar`（保留首 tick 先读 `countP` 后填缓存的 `Ba4PlatformClosest` 原生行为）。
  - 对齐 `BlackHole`（过滤 `Z == 44` 与 `9.1d` 全覆盖优先塔）、`Tornado`（`BaitAwayCast` 默认 `Raidwide` 伤害预测）、`ShootingStar`（8y 击退及结合 `TransitionAttacks` 过滤的反锥 `SDInvertedCone` 交集）。
  - 对齐 `MeteorStack`（`62u`、`5.1f`）/ `MeteorBait`（`57u`、`8.9f`）/ `MeteorImpact`、`Ozmaspheres`（坦克 `SDInvertedRect` 交集撞球 vs DPS `Capsule(6, 3)` 避让及提示抑制）、`Holy`（3y 击退 `spell.Location` 原点与 `SDInvertedCircle(21.5f)`）及 `AccelerationBomb`（`SID 1072` `"Stop everything!"` + `ForkedBloodSpecialMode` `"Pyretic"` 仅文本/诊断）。

## 验证与限制

- 模型差分与回归（SDK `10.0.303`）：
  - `dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=ForayTowersFinal`（`task-24015`）退出 `0`，**3/3 PASS**（Lumina/Clipper [2.7s]、FTB4Magitaur [5.2s]、BA4ProtoOzma [0.6s]）。
  - `dotnet run --no-build --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=ForkedBloodP1`（`task-24020`）退出 `0`，**4/4 PASS**（确认共用 `ForkedBloodCatalog` / 调度未回退 FTB1–FTB3）。
- 生产构建与实际 DLL 专项（SDK `10.0.303`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true`（`task-24030`）退出 `0`（`0` 错误、`14` 个既有警告），产物 `bin/Debug/MasterPlayer.dll` SHA256 `7994D50863517308E068282B38AAC414C73F4B335BE0BEFFA706E5E789AB2E95`。
  - `ScriptSmoke` `--native-replay=Ftb4Magitaur,Ba4ProtoOzma,Ftb1DemonTablet`（`task-24093`）退出 `0`：`Ftb1DemonTablet`、`Ftb4Magitaur`（`Clipper ArenaBoundary`、`Unseal`、`AssassinsDagger`、通用躲避抑制、逆 `Seek` 与 `Stop` 清理）与 `Ba4ProtoOzma`（`Clipper ArenaBoundary`、`TransitionAttacks`、`MeteorImpact`、`AccelerationBomb` `"Stop everything!"`、通用躲避抑制、逆 `Seek` 与 `Stop` 清理）全部 `PASS`。
  - `ScriptSmoke` `--no-build ... --scripts-only`（`task-24098`）完成全部 `538` 个内置入口独立 Roslyn 编译（含 `ForkedBloodMagitaur.cs`、`BaldesionProtoOzma.cs`）及 Catalog/Settings/行为断言共 `996` 项 `PASS`（随后在既有无关 Territory `932` `RunFaded` `Single()` 冲突中止，退出码 `1`）。
- 全目录回归 `0` 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 与实机游戏画面未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
