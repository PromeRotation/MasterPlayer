# Dawntrail Extreme & Foray Finish（Batch 40）原生迁移规格

## 批次范围

本批次完成 Dawntrail Extreme 与 Crescent Foray 剩余非阻塞收尾模块的原生迁移与定向离线验收（共 3 个源类型，登记后正式进度 advancing from `1084 verified / 129 pending / 1 review` to `1087 verified / 126 pending / 1 review`，另 `45 excluded`）：

1. **`BossMod.Dawntrail.Foray.FATE.InconstantGardener.InconstantGardener`**
   - 入口：`Presets/Fates/Crescent/Entries/InconstantGardener.cs`（`masterplayer.fate.inconstantgardener`，Territory `1346`，FATE `2079`，CFC `1093`，Primary OID `0x4C41`）
   - 原生实现：`Presets/Fates/Crescent/CrescentFateCatalog.cs`、`Presets/Fates/Crescent/CrescentFateEncounter.InconstantGardener.cs`
   - 关键对齐：
     - `GardenersHymn`（`48032u`）、`OdeOfTheUnderfoot`（`48037u`）、`Burst`（`48032u`/`48033u`）及 `IambicMarch` 强制移动预测与落点导航。
     - `StartGardenerBurst` 修复 `48032u`/`48033u` 使用 `source.Actor.Position`（匹配上游 `caster.Position`，修复花种辅助体 `0x4C42` 在 `(108, 0, 100)` 的爆裂位置）。
2. **`BossMod.Dawntrail.Extreme.Ex6GuardianArkveld.Ex6GuardianArkveld`**
   - 入口：`Presets/Trials/Entries/GuardianArkveldExtreme.cs`（`masterplayer.trial.ex6-guardian-arkveld`，Territory `1306`，CFC `1044`，BNpcName `14237`，Primary OID `0x48E5`）
   - 保留既有用户脚本：`Presets/Trials/Entries/ArkveldExtreme.cs`（`masterplayer.trial.arkveld-ex`）保持默认禁用并保留原文未改。
   - 原生实现：`Presets/Trials/DawntrailExtreme/DawntrailExtremeCatalog.cs`、`Presets/Trials/DawntrailExtreme/BozjaDelubrumTimeline.DawntrailExtreme.cs`、`Presets/Trials/DawntrailExtreme/BozjaEncounter.Ex6GuardianArkveld.cs`、`Presets/Foray/Bozja/BozjaEncounter.Output.cs`（抑制通用 Artillery 重复提示）及 `rotationInt` 透传（`BozjaEncounter.Wind.cs` / `EndwalkerExtreme.cs` / `DawntrailExtreme.cs`）
   - 关键对齐：
     - 40 边形场地多边形逐点网格与上游 `ArenaBounds` 一致；24 组件完整实现（含塔、连线引导、Exaflare 倾斜角度 `44.998f` / `-45.003f`、`ClamorousChase` 基于 `rotationInt` 计算朝向）。
     - `Roar`/`ForgedFury`（仅按施法者发射 `PredictedDamage`，`WyvernsWeal` 对齐 `DamageType.None` 零预伤）与 `SimpleAOEGroups` 计数迁移至 `DtEx6Effect`（`OnEventCast`）。
3. **`BossMod.Dawntrail.Foray.ForkedTowerMagic.Normal.FTMN4Index.Index`**
   - 入口：`Presets/Foray/Crescent/Entries/ForkedNormalIndex.cs`（`masterplayer.crescent.ftmn4index`，Territory `1346`，CFC `1093`，BNpcName `14717`，Primary OID `0x4B5F`）
   - 原生实现：`Presets/Foray/Crescent/ForkedNormalIndexCatalog.cs`、`Presets/Foray/Crescent/ForkedIndexGoalTemplate.cs`、`Presets/Foray/Crescent/BozjaEncounter.ForkedNormalIndex.cs`、`Presets/Foray/Bozja/BozjaEncounter.Statuses.cs`
   - 关键对齐：
     - `InitialPoly` / `FullPoly` 与 `ExtraPoly` 基于 `ArenaCenter = (0, 0, -628)` 相对构建、`Math.SinCos` 与倒数归一化，消除浮点误差。
     - 6 阶段 15 组件：`ForkedIndexFloorDir` 对齐 `Actor.Rotation + MathF.PI`、属性塔/球连线与 `ObserveStatuses` 状态 `2552u`、`FlyingDecreeGuide`、按规则顺序的危险提示（含 `"About to be knocked into danger!"`）与序列击退累加、跨阶段重建已有 `NativeNpc` 组件及冷回放死亡重置。

## 验证摘要

- **模型差分回归**：
  - `.tmp/halatali-verify`: `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=DawntrailExtremeForayFinish` → exit `0`，`PASS: 6 regression scenarios`（Lumina 核表与多边形边界、`InconstantGardener`、`Ex6GuardianArkveld` 24 组件及冷激活/团灭重置、`FTMN4Index` 6 阶段 15 组件及冷激活/早死/团灭重置）。
- **受影响共享消费者回归（`--no-build` 复用已验证消费面）**：
  - `--filter=DawntrailExtremeP3` → exit `0`（`7/7`）
  - `--filter=WavedAway` → exit `0`（`4/4`）
  - `--filter=ForkedNormalSword` → exit `0`（`11/11`）
- **生产 CI 构建**：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `F23CD3EE4ECDBA46409BA8F558A149FCE14655E0287B0FF809D4B785328B69F6`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `--native-replay=Ex6GuardianArkveld,InconstantGardener,FTMN4Index,Ex8Enuo,WavedAway,ForkedNormalSword` → exit `0`（6/6 专项及基础套件全 PASS）。
  - `--scripts-only` → 编译通过 `569` 个内置入口（含本批三项新入口）并完成目录与 `arkveld-ex` 默认禁用校验（共 `1027` 条 `^PASS ` 后按既有一贯在无关 `932 RunFaded` 中止）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量与受影响消费者验证）。
- **实机验证**：未执行（`not verified in-game`）。
