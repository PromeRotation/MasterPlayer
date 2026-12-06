# 24人本收尾家族：利姆莱茵 / 奥修翁 / 欧萝吉亚 / 红衣少女

原生入口：`Presets/Alliance/Entries/Llymlaen.cs`（`masterplayer.alliance.llymlaen`，T1178/CFC962）、`Oschon.cs`（`masterplayer.alliance.oschon`，T1178/CFC962）、`Eulogia.cs`（`masterplayer.alliance.eulogia`，T1178/CFC962）、`RedGirl.cs`（`masterplayer.alliance.redgirl`，T966/CFC779）。模型分别位于 `Presets/Alliance/Thaleia/` 与 `Presets/Alliance/RedGirl/`，均在 MP 生产侧原生持有状态，经 `MasterPlayerScript` 与公共几何/导航门面输出。BMR 仅作源码与测试 oracle。

证据目录 `.tmp/alliance-finish-20261204/`。模型定向差分、受影响消费者检查与生产实际 DLL 专项均已通过，四项源类型登记为 `mp_native_offline_verified`。既有阻塞项 `A12Rhalgr` 与 `A32HanselGretel` 不在本批范围内，继续保持 `bmr_pending`。

## 模型合同与关键对齐

- **A32Llymlaen（航母神利姆莱茵，CFC 962 / T1178）**：
  - `SurgingWaveFrothingSea` 复用 `ThaleiaBackRectTemplate(20f, 6f, 80f)`，保持零前偏移后端长度与 `2f * line.Advance` 量化原点。
  - `SurgingWaveSeaFoam` 使用 `BozjaCapsuleTemplate(1.5f, 3f)` 与 `Activation = default`，输出 4 档 `Voidzone` 胶囊导航域与临时障碍；`Stormwinds` 保留无 `PredictedDamage` 源行为；`SurgingWaveShockwave` 忽略防击退免疫、不贴墙截断并在击退前发出危险提示；`ClearLlymlaen` 内 `ExitLlymlaenCorridor()` 仅在 `IsLlymlaen` 时执行。
  - `TryKnockbackAway` 按 `inv = 1f / len; dx * inv` 对齐 `WDir.Normalized()` 单精度 ULP 舍入。
- **A33Oschon（流浪神奥修翁，CFC 962 / T1178）**：
  - `P1FlintedFoehn` 与 `P2FlintedFoehn` 分别复用 `UniformStackSpreadHints`（`minStackSize: 8`，5.1 秒精度），`RebuildOschonExaAoes` 先输出 Future AOE（夹紧时间）再输出 Imminent Danger。
  - `AllianceFinishCast` / `AllianceFinishCastStart` / `AllianceFinishCastEnd` 对齐主对象非销毁且读条非空判定；P2 完成（P1 已销毁且 P2 销毁或 HP <= 1）后清出输出并置 `Completed = true`。
- **A34Eulogia（星天极神欧萝吉亚，CFC 962 / T1178）**：
  - `RebuildEulogiaExaAoes` 先输出 Future AOE 再输出 Imminent Danger；`ArenaChanges` 记录并发射每激活周期 `eulogiaArenaChange` 时钟。
- **A33RedGirl（红衣少女，CFC 779 / T966）**：
  - `ArenaTransitionOuterPoly` 按 `(BigSquare \ DefaultSquare) ∪ InnerSquare` 合成并跳过空多边形（`JeunoClipperPolygonTemplate.Resolve` 空多边形返回 `EmptyGeometry`）。
  - `ThaleiaPolygonHelpers.BuildCustomBounds` 在非零 `poly.Offset(offset)` 后重算中心、半宽、半高与半径；`WipeBlackWhite` 分离待定与当前激活时间且设置 `Risky: true`；`Shock*` / `ManipulateEnergy` 保留未量化引导坐标；P0→P1/P1→P2 保 1 tick `redGirlCachedRedSphere` / `redGirlCachedBossP2` 缓存同步；`WaveWhite` / `WaveBlack` / `BigExplosion` 转至全局提示；`RedGirlMovements` 按 `6.6f` 移速、`viewer.Actor.Rotation` 与 `StopAfterWall`（含 `0.5f - 0.499f` 容差）跨矩形及多边形射线求交；`DiffuseEnergy` 按序列记录 `Stamp` 并在更新前保持未来扇形激活时间戳冻结；`WipeBlackWhite`/`Shock*`/`ManipulateEnergy` 抑制通用 `"GTFO from aoe!"`。

## 验证与限制

- 模型差分：`--filter="AllianceFinish"`（`model35.log`）退出 0，8 场景全 PASS（四作各自全机制差分 + 冷启动/重置差分）。
- 公共修改受影响消费者：
  - `BozjaEncounter.Ad01Pari.cs`（`minStackSize = 2` 可选参数）与 `JeunoGeometry.cs`（空多边形保护）对应复验 `--filter="Ad01"`（`ad01.log` 3/3 PASS）、`--filter="Prishe"`（`jeuno_prishe.log` 2/2 PASS）、`--filter="ArkAngels"`（`jeuno_ark.log` 2/2 PASS）、`--filter="ShadowLord"`（`jeuno_shadow.log` 2/2 PASS），全部退出 0。
- 生产构建与实际 DLL 专项（SDK 10.0.303）：
  - `build01.log` 退出 0（0 错误、14 警告：11 既有警告 + `BozjaEncounter.Thaleia.cs:251-253` 3 条无害空性警告，相关方法均不解引用 `viewer`），产物 `bin/Debug/MasterPlayer.dll` SHA256 `2A50E9A98437C1D3A4F185F7EDA10CA8787C4137E331CD30E4F71DFEC625BF58`。
  - `replay04.log`（`--native-replay=Llymlaen,Oschon,Eulogia,RedGirl`）退出 0，`PASS production Llymlaen / Oschon / Eulogia / RedGirl`。
  - `scripts-only.log`（`--scripts-only`）验证 516 个内置入口独立 Roslyn 编译及 458 项 Catalog/Settings/区域检查全 PASS（末尾在既有无关 Territory 932 `RunFaded` `Single()` 冲突中止）。
- 全目录回归 0 次（按 `AGENTS.md §4.3`）；根 `SDK 11` 及实机游戏像素未验；移动、PvP、owner、宿主让位及回放禁执行沿用公共门控。
