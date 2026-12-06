# Endwalker Ultimate TOP（Batch 45）原生迁移规格

## 批次范围

本批次完成 `Endwalker/Ultimate` 首项绝境本源类型 **`BossMod.Endwalker.Ultimate.TOP.TOP`** 的原生迁移、默认脚本启用及定向离线验收（共 1 个源类型，24 个上游文件 / 6 阶段，登记后正式进度由 `1092 verified / 121 pending / 1 review` 推进至 `1093 verified / 120 pending / 1 review`，另 `45 excluded`，`Ultimate` 待迁由 `6` 降为 `5`）：

1. **`BossMod.Endwalker.Ultimate.TOP.TOP`**
   - 入口：`Presets/Raids/Entries/OmegaProtocolUltimate.cs`（`masterplayer.raid.top`，CFC `908`「欧米茄绝境验证战」，Territory `1122` `'z3oz'`，`BNpcName 12256`「阿尔法欧米茄」，Primary OID `0x3D5C`，已在 `src/Scripting/ScriptManager.cs` 默认启用）。
   - 原生实现：`Presets/Raids/EndwalkerUltimate/EndwalkerUltimateCatalog.cs`、`Presets/Raids/EndwalkerUltimate/BozjaDelubrumTimeline.EndwalkerUltimate.cs`、`Presets/Raids/EndwalkerUltimate/BozjaEncounter.TOP.cs` 以及 `Presets/Raids/StormbloodUltimate/BozjaEncounter.UWU.cs` / `BozjaEncounter.UCOB.cs` / `Presets/Foray/Bozja/` 共享事件、时间轴与输出桥接。
   - 关键对齐：
     - Lumina 客户端核表确认 CFC `908` / Territory `1122`、`BNpcName 12256`、`AID` 全量行存在性、`ExtraCastTime100ms`（仅 `31599u=1.0f`、`31654u=2.4f`、`31648u=14.4f` 非零）以及 64 边形 `R20` 圆形场地与网格一致。
     - 6 阶段（`0..5`：P1 甲虫欧米茄 `ProgramLoop`/`Pantokrator`/`BallisticImpact`/`FlameThrower`/`Diffuse`/`WaveCannon`；P2 欧米茄 M/F `Firewall`/`Invincibility`/`PacketFilter`/`SolarRayM`/`SolarRayF`/`PartySynergy`（`Mid/Remote Glitch`、双 AOE、分散/激光/剑舞、`Spotlight`/`EfficientBladework`）/ `OptimizedPassageOfArms`/`OptimizedBladedance`/`SagittariusArrow`/`BeyondDefense`/`CosmoMemory`；P3 究极欧米茄 `Intermission`、`HelloWorld` 四轮传毒与红蓝塔、`OversampledWaveCannon` 显示器与 `ForbiddenDirections`；P4 蓝屏 `WaveCannon` 扇形+分摊与 `BlueScreen`；P5 一运 `Delta` 拳头/激光/远近线、`SwivelCannon`、`HyperPulse`、二运 `Sigma` 塔/激光与旋转激光、三运 `Omega` 双重 AOE/散射/近远线/线爆、`BlindFaith` 转场；P6 阿尔法 `CosmoMemory`/`FlashGale`/`CosmoArrow`/`CosmoDive`/`WaveCannonExaflare`/`Proteans`/`WildCharge`/`CosmoMeteor`）状态机与时间轴全量对齐。
     - 修复 `UpdateTOP` 中 `StormbloodUltimateTimeline?.Update()` 在组件更新前执行以对齐 `BossModule.Update()`；移除 `BozjaEncounter.Total` 中重复累加的 `EndwalkerUltimateCatalog.ExtraCastTime`；对齐 `P1Pantokrator` 条件提示、`SolarRayM`/`SolarRayF`/`P2OptimizedBladedance`/`P5SigmaHyperPulse`/`P5OmegaBlaster` `TopBaitDamage`、`P3WaveRepeater` 单环显示、`P3IntermissionVoidzone` 非量化坐标与 `Obstacle: true`、`P3HelloWorld` 塔 `default` 激活、`P3OversampledWaveCannon` Boss `Source`（`isMon && pOrder == 0`）、`P5SolarRay`/`P5SigmaWaveCannon` 初始 `default` 激活、`P5SigmaRearLasers` `maxShownAOEs = 9` 与逐次浮点叠加、`31638u`/`31639u` 左右监视器符号及 `50x50` 矩形后向长度 `0f` 判定。

## 验证摘要

- **生产 CI 构建**（`.tmp/halatali-verify`，日志 `.tmp/endwalker-ultimate-top-20261206/build03.log`）：
  - `dotnet build "../../MasterPlayer.csproj" -p:CI=true` → exit `0`，0 错误，14 既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `C3E98C4C0BFFBFFFC4ACD7113C1C1EFE820BF756ABB3D8C27176502E32D98857`。
- **模型差分回归**（`.tmp/halatali-verify`，设 `FFXIV_SQPACK` / `PALACE_GAME_DATA = "C:/Games/最终幻想XIV/game/sqpack"`）：
  - `dotnet run --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=EndwalkerUltimateTOP`（`.tmp/endwalker-ultimate-top-20261206/reg27.log`）→ exit `0`，`PASS: 4 regression scenarios`（Lumina CFC/BNpcName/Action/ExtraCastTime/R20 网格差分、P1 甲虫→P2 欧米茄 M/F 全量差分、P3→P4→P5 一二三运→P6 阿尔法全量差分、冷激活重开与 `OpticalUnit` 销毁完成收尾）。
  - 受影响共享消费者 `dotnet run --no-build --project "../../tests/MasterPlayer.RegressionTests.csproj" -p:CI=true -- --filter=StormbloodUltimateUCOB`（`.tmp/endwalker-ultimate-top-20261206/reg-ucob.log`）→ exit `0`，`PASS: 4 regression scenarios`。
- **实际 DLL 专项（`MasterPlayer.ScriptSmoke.csproj`）**：
  - `dotnet run --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --native-replay=Top,UcOb`（`.tmp/endwalker-ultimate-top-20261206/replay02.log`）→ exit `0`（`PASS production UcOb`、`PASS production Top` 等全部通过）。
  - `dotnet run --no-build --project "../../tests/ScriptCompilation/MasterPlayer.ScriptSmoke.csproj" -p:CI=true -- "../.." "../../bin/Debug/MasterPlayer.dll" --scripts-only`（`.tmp/endwalker-ultimate-top-20261206/scripts01.log`）→ 独立编译通过 `575` 个内置脚本（含 `Presets\Raids\Entries\OmegaProtocolUltimate.cs`）与目录/设置校验（共 `1033` 条 `^PASS ` 后在既有无关 `NativeDungeonReplayRegression.cs:1067` `RunFaded` `Sequence contains more than one element` 中止，exit `-532462766`）。
- **全目录回归**：`0` 次（按 `AGENTS.md §4.3` 执行增量定向验证）。
- **实机验证**：未执行（`not verified in-game`）。
