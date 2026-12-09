# Dawntrail Ultimate DMU 原生迁移规格

## 批次范围

本批次完成 `Dawntrail/Ultimate` 绝境源类型 **`BossMod.Dawntrail.Ultimate.DMU.DMU`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，5 阶段，登记后正式进度由 `1139 verified / 74 pending / 1 review` 推进至 `1140 verified / 73 pending / 1 review`，另 `45 excluded`）：

1. **`BossMod.Dawntrail.Ultimate.DMU.DMU`**
   - 入口：`Presets/Raids/Entries/DancingMadUltimate.cs`（`masterplayer.raid.dmu`，CFC `1094`「妖星乱舞绝境战」，Territory `1363`，`BNpcName 7131`「凯夫卡」，Primary OID `0x4C30` `BossP1`，`DefaultEnabled = true`）。
   - 原生实现：
     - `Presets/Raids/DawntrailUltimate/DmuCatalog.cs`（CN sqpack 客户端核表：`CFC 1094` ↔ Territory `1363`、`BNpcName 7131`、183 项 `AID` `ExtraCastTime100ms`、R20 圆形场地 `ArenaCircle20`、`PullRadius: 25f, SampleRadius: 20f` 及 P1–P5 全部几何模板与规则映射）。
     - `Presets/Raids/DawntrailUltimate/BozjaDelubrumTimeline.DMU.cs`（P1–P5 完整时间轴状态机，对齐 `DMUStates.cs`）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMU.cs`（5 阶段分发与生命周期、角色销毁清理及 `DmuSpecialMode`）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMUP1.cs`（P1 17 个组件：对齐 `WaveCannonTowers` `DtSavTower`、`HyperDrive` 激活与无禁忌掩码、`BlizzardSafeSpots` 计数）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMUP2.cs`（P2 15 个组件：对齐 `UltimateEmbrace` `DtSavSharedTb`、`Forsaken` 8 套塔序、`AllThingsEnding` 与 `Trine` 分色）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMUP3.cs`（P3 30 个组件：对齐 `GenericKnockback` `AeroIIIAssault`/`HeadTailWind` 零禁区与碰壁提示、`GenericBaitProximity` `WaterCrystal`/`FireCrystal`/`UmbraSmash` 零禁区与 `GTFO from baited AOE!` 提示、`Crystals` 停用后保留 `dmuP3CrystalNext`、`ThunderIIITB` 与 `BlackHoleActors` Voidzone）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMUP4.cs`（P4 17 个组件：对齐 `GrandCrossOrder`、`TsunamiInfernoOrder`、`AntiLight`、`EdgeOfDeath` `Rect47x2`、`ForkedWater`、`AccelerationBomb`、`CursedShriek`、`Inferno`/`Tsunami` `onlyShowOutlines: true`、`P4LightningSafeSpots`）。
     - `Presets/Raids/DawntrailUltimate/BozjaEncounter.DMUP5.cs`（P5 15 个组件：对齐 `FellForces`/`ChaoticFlareTB` `GenericBaitStack`（`Source=player, Target=boss`）、`ChaoticFlood` `Colors.Enemy` 与原点、`MaddeningOrchestra`、`ChaoticHolyFlareDiffusion` `onlyShowOutlines: true`、`Celestriad`、`StrayApocalypse`）。
     - 共享接线：`BozjaCatalog.cs`、`BozjaDelubrumTimeline.cs`、`BozjaEncounter.cs`、`BozjaEncounter.Hoof.cs`、`BozjaEncounter.Output.cs`（DMU 非 `GenericAOEs` 去重与 `BlackHoleActors` Voidzone 提示）、`BozjaEncounter.UWU.cs`、`BozjaEncounter.UCOB.cs`、`BozjaEncounter.DSW2.cs`。

## 验证摘要

- **生产 CI 构建**（工作目录 `.tmp/dmu-stage1`）：
  - `dotnet build ../../MasterPlayer.csproj -p:CI=true` → exit `0`，0 错误，4 既有 Crucible 警告；`bin/Debug/MasterPlayer.dll` SHA256 `CC2DA0EDD728059CA59A2102F34B8A2D60044C780069EF1B9932BD0D565723C8`。
- **模型差分回归**（`.tmp/dmu-stage1`，`FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`，`MP_SIM_FIXED_LATENCY = 1`）：
  - `..\..\tests\bin\Debug\net10.0-windows\MasterPlayer.RegressionTests.exe "--filter=DawntrailUltimateDMU"` → exit `0`，`PASS: 7 regression scenarios`（Lumina 核表/R20、P1、P2、P3、P4、P5、冷激活/0x40000005u 团灭复位重拉/P5 死亡完成）。
  - 受影响共享消费者：`"--filter=DawntrailUltimateFRU"` → exit `0`，`PASS: 4 regression scenarios`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --no-build --project '../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj' -p:CI=true -- '../..' '../../bin/Debug/MasterPlayer.dll' --native-replay=Dmu,Fru` → exit `0`（`PASS production Fru`、`PASS production Dmu`）。
  - `dotnet run --no-build --project '../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj' -p:CI=true -- '../..' '../../bin/Debug/MasterPlayer.dll' --scripts-only` → exit `0`（`619` 个内置脚本独立编译与目录校验全部通过）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`实机未验`）。
