# Native Dawntrail Savage P6 Batch（20261206-DawntrailSavageP6）

- 状态：已完成原生状态机 / 几何 / 导航 / 伤害类型 / 提示迁移与离线差分验证（`not verified in-game`）
- 入口：`Presets/Raids/Entries/LindwurmSavage.cs`（`masterplayer.raid.lindwurmsavage`，Territory `1327`）
- 实现目录：`Presets/Raids/DawntrailSavage/`
  - `DawntrailSavageCatalog.cs`（含 M12S1 `0x4AFB` / M12S2 `0x4B02` 规则表与 `(0,0)` 相对坐标对齐的 `M12SP2WestPlatformVerts` / `M12SP2EastPlatformVerts` / `M12SP2SplitAoePoly`）
  - `BozjaEncounter.DawntrailSavage.cs`、`BozjaDelubrumTimeline.DawntrailSavage.cs`、`BozjaEncounter.M12S2TheLindwurm.cs`
- 源模块范围（2 个）：
  - `BossMod.Dawntrail.Savage.M12SLindwurm.M12SLindwurm`
  - `BossMod.Dawntrail.Savage.M12S2Lindwurm.M12S2TheLindwurm`
- 验证证据：
  - 回归差分（`dotnet run --project ../../tests/MasterPlayer.RegressionTests.csproj -p:CI=true -- --filter=DawntrailSavageP6`，`.tmp/halatali-verify`）：3/3 PASS（`DawntrailSavageP6Client`、`M12SLindwurmFullTest`、`M12S2TheLindwurmFullTest`，退出 0）
  - 受影响共享消费者回归（`--no-build`，0 次全目录回归）：`DawntrailSavageP5` 3/3 PASS、`EndwalkerSavageP6` 3/3 PASS（均退出 0）
  - 生产构建（`dotnet build ../../MasterPlayer.csproj -p:CI=true`）：0 错误、14 个既有警告；`bin/Debug/MasterPlayer.dll` SHA256 `ace156b6a1d20ca58ffb30908ccfb2cc11bb8ff73a74e5d8874af2bb6137dc65`
  - 实际 DLL 专项（`tests/ScriptCompilation/NativeDungeonReplayDawntrailSavageP6.cs`）：`--native-replay=M12SLindwurm,M12S2TheLindwurm,M11STheTyrant` 退出 0；`--scripts-only` 通过 562 个内置入口独立编译与 1027 条 `^PASS ` 用例（在既有的无关 Territory 932 `RunFaded` `Single()` 处中止）
  - manifest：`.tmp/dawntrail-savage-p6-20261206/source-manifest.json`
- 运行时约束与保留项：
  - `m12s2DoomCleanseMask` 保持只读诊断，不自动执行 Esuna；遵守 `Svc.ClientState.IsPvP` 全门控与 `EnableSmartMovement` / `EnableMechanics` / 回放隔离约定。
