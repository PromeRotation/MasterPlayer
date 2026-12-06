# 新月岛 FATE 原生机制

本批源为 `MechanicRuntime/Upstream/Modules/Dawntrail/Foray/FATE/`。生产位于 `Presets/Fates/Crescent/`，继承 `MasterPlayerScript`，不消费 BossModule 或旧桥输出。源类型按原清单计入 Foray；下列五个入口和十三个组件不能换算成十三个源模块。

| 源类型／入口 | Territory / CFC | FATE / Primary OID | 实际激活组件 |
|---|---|---|---|
| TheWingedTerror | 1252 / 1018 | 1965 / 46C1 | GaleCannon：前40、宽10矩形；SphereShatter：R7 |
| CrescentGremlin | 1346 / 1093 | 2072 / 4D8A | CrudeTaunt：前25、宽6；NonsenseTaunt：R5 |
| CrescentFan | 1346 / 1093 | 2073 / **4D8C保护罐** | HighPressureTornado：50221、50222共用前15、宽4列表 |
| EyeToEye | 1346 / 1093 | 2075 / 4BA7 | AllEyes动态全队预测；SeeNoEvil R30凝视；Jettatura R8；ColdStare R40／总90°；SinisterSight R50凝视 |
| DemiMedusa（源 ScaleModel.cs） | 1346 / 1093 | 2083 / 4C6A | CursedSight：48252／48253共用R60／总60°；LamianLesion R25／总180°；Dark R6 |

本机匹配客户端表实际双向核对两组 CFC/Territory，读取五个 FATE 的正式名称；OID来自源元数据。入口 GUID 为 `masterplayer.fate.` 加表中类型名小写，默认启用，显式关闭优先且刷新保留。50223仅在枚举中，无激活组件；注释提及的共享罐47CB不获得4D8C的生命周期。

## 输入和源生命周期

- `ReplayActiveFate` 保存原始当前FATE身份、中心、半径；与等级资格 `AllowedFateId` 分开。API按实际DLL对应 FFCS commit `c306aa6c980c38db9ad5155a9f219e2931f4f1c2` 的 `FateManager.CurrentFate` / `FateContext.FateId,Location,Radius` 核对。新录像完整和增量均写入，旧文件null保持未知。原始状态槽、其他录制字段及v2版本不变。
- 普通四场沿用 `OpenWorldFate`：主怪可选中且战斗、源槽零玩家进入圆才拉战；主怪非零FateID优先于元数据NameID匹配当前圆。尚未匹配时跟随主怪位置、R30；匹配后缓存中心和半径，变化阈值为X/Z各0.01以及半径0.01。源 UpdateModule 先更新场地，再 CheckReset；脱战、已缓存ID改变、源玩家缺失或离开R+10均重建。死亡、HP0、销毁完成当前原引用；同帧同ID/OID重新创建的Loaded主怪按源Manager直接重绑，新Actor shell不继承旧状态，其他组件保存的原引用保持。
- 保护罐不要求战斗或可选中，只接受当前FATE2073有效圆以及真实4D8C存在；记住BigFan4D8E曾出现，之后不存在则重置。死亡但仍存在不算消失；第一批小怪消失不完成保护罐。当前2073仍有效时以当前圆R+10判断离场，否则回源基类检查。
- 拉战位置取已记录 `SourcePlayerId`，旧文件回退其记录的LocalPlayerId；显示和个人面向取当前观看角色。切换观看角色不改变源拉战角色。ARR/MP仍禁止实际执行。
- 冷激活按组件顺序，再按世界插入顺序补播所有原生NPC的当前Spell；玩家、Pet、Chocobo、Buddy和非Spell排除。真实raw总长、落点或方向变化触发旧Finish→新Start；单纯actor移动和时钟推进不重启。销毁先Finish，旧引用标记Destroyed，新同ID不得继承。
- 主怪Loaded/Pending保留源默认500码三维加载门槛：初始世界先建Actor后交Party，候选逆插入序晋升；已有源槽位时新建主怪可立即按创建序加载。观察者销毁立即失效，同ID重建后按输入序恢复槽位。旧主怪本帧死亡/消失先退休，候选下一同步晋升；重置或未激活且超距者退回Pending，不永久挡住近处候选。500是本批固定默认值，不消费BMR可配置的MaxLoadDistance。源观察者缺失时MP保守清个人输出，不声称完全复制源Manager暂停Update的行为。

旧录像 `ActiveFate=null` 是明确的输入缺口：脚本给出诊断，不猜R30或实时场地，不输出场地依赖AOE/导航/控制。此保守适配区别于已知 `Id=0` 的源分支，不声称可以完整还原未采集场地的历史录像。

## 组件消费与输出

- 普通SimpleAOEs只接受watched Finish；两种SimpleAOEGroups对该caster的任意Spell Finish删除首项。每个组件拥有独立列表；未满99保持插入序，达到99才在本组件Start时按源右枢轴排序，包含相同时钟的非稳定顺序。复用现有 `DungeonAoeOrder`，不重构旧消费者。
- 位置/方向/判定钟在Start锁定。钟为float `TotalTime + .3f - ElapsedTime` 仅一次转换DateTime；Elapsed封顶Total+客户端ExtraCastTime：47147为0.5秒，另外14动作均为零，真实ActorState.Tick对照饱和3.5秒后的NPCRemainingTime。普通区域从原判定开始持续到真实Finish撤销，不统一按预计结束或0.6秒尾窗删除。包Cancel/Effect不合成raw Finish。
- 凝视锁定原位置与判定钟，R30和R50独立。眼睛及危险颜色按源显示，圆内才提示、画视角弧并加入联合面向；既有MP执行适配在判定前0.75秒启动联合安全方向，PR请求通过统一门面续期，移动总开关/回放/owner门控不变。
- AllEyes保存原caster引用，预测使用其当前raw时钟；按已记录旧Party槽提交存活且有Actor的成员。不生成全屏危险区，不新增治疗策略，预测和机制文字接入机制库诊断。
- 普通AOE以AddExactDangerSnapshot注册navigation-only区域，同时独立发布世界/雷达原尺寸预览；用户DodgeDangerMargin只在owner求解层应用一次。圆场边界按own-reference释放，外部替换边界不会被本脚本停止清掉。规划器复用现有SafeZoneSolver，无寻路重构、自动道具或区域推进。
- 通用躲避仅在当前原生FATE活跃、对应机制开启、实际原生施法者存在及动作被接管时压制。宿主按Territory+PrimaryOID精确禁桥；五脚本不压制整个岛的其他BMR模块。用户关闭原生脚本也不让已迁模块重新输出旧桥。

## 生成与验证

`tools/generate_crescent_fates.py` 是五个已审查模块的固定manifest生成器，生成Catalog和入口；叶源字节SHA256变化立即失败，必须重新核对继承、override和状态机。它不分析任意C#，不按类名猜语义，不包装运行库；未知模式不在支持集合内。模型与实际DLL专项注册及验证仍显式编写。

源差分使用真实运行库组件，同一输入逐事件比较列表、原身份、位置、方向、精确形状参数、DateTime、风险/颜色及有限凝视范围；五源十三组件、75个事件边界、49,572个独立形状点。另将分组推进到98/99/100项，包含相同时钟、另组件Start和非watched Finish；原生NPC类型、raw变化、代际、冷激活、圆缓存和保护罐均有反例。

2026-11-25本机最终证据（均位于`.tmp/halatali-verify/`）：

- `native-hydatos-crescent-20261125-model-03.log`：退出0，33模型场景/0FAIL，其中新月岛10、公共选敌9、脚本控制7、下一批Hydatos模型7；Hydatos模型通过不代表七源已迁。新增真BossModuleManager对照首帧远近候选和观察者同ID重建，不用复制算法作为预期。
- `native-crescent-20261125-build-review-04.log`：退出0，0错4既有Crucible警告，隔离SDK10.0.303，未部署；根SDK11仍未验。
- `native-crescent-20261125-catalog-review-02.log`：同DLL无筛选全目录退出0，1337条PASS/0FAIL，包含278入口逐文件独立编译、五脚本客户端元数据/真实回放及新月岛15条专项。真SafeZoneSolver检查raw R7、owner硬余量1、逃离距离大于8且小于9、无fallback；全目录同时覆盖其他公共消费者、PvP与回放执行门控。
- DLL SHA256：`e68e78ecff1612897e38c97a5d8bfe8636b61b4176b6c0bca378ff228440f15e`。前一轮review-03构建及review-01专项属于中间版本，不代替此指纹。
- 保留失败日志：catalog-final-01/02分别暴露旧新人训练内部常量和Arkveld混合入口独立编译缺口；新人训练改为相同territory字面量，Arkveld类型体精确拆到同目录独立类型、入口薄继承，未改GUID/设置/机制行为。build-review-02暴露Hydatos草稿数组Count错误，修为Length后重建。

所有实际宿主执行、原生采集时序、最终游戏内像素仍需实机验收。

## 十一源变体扩展（2026-11-25）

本次沿用上述五源生命周期与固定manifest，新增十一源、56个实际激活组件（44个普通组件、12个变体组件）。合计为16个源类型、16个入口、69个激活组件；这些计数不互相换算。入口仍位于`Presets/Fates/Crescent/Entries/`，GUID为类型名小写前缀；MadMudarch、GaleForceEncounter和RelicIcewolf分别映射源文件SwornToSoil、GaleForceEncounter和NH110RelicIcewolf。生成器固定叶源哈希与审查过的动作、形状、激活顺序，不把未知C#类自动转换成普通规则。

| 源类型 | Territory / CFC | FATE / Primary OID | 激活数／变体 |
|---|---|---|---|
| ARottenAffair | 1346 / 1093 | 2081 / 4D61 | 6／无 |
| ADelicateBalance | 1252 / 1018 | 1968 / 46B8 | 6／模块导航和选敌override |
| KingOfTheCrescent | 1252 / 1018 | 1964 / 46D7 | 5／Airburst |
| MadMudarch | 1252 / 1018 | 1969 / 46BD | 6／Rupture |
| AllureOfTheOccult | 1346 / 1093 | 2078 / 4D56 | 3／Burst |
| AnUnendingDuty | 1252 / 1018 | 1966 / 4735 | 7／ThriceComeThunder |
| GaleForceEncounter | 1346 / 1093 | 2082 / 4BEC | 4／FreefallSequence、FocusedTremor |
| RelicIcewolf | 1346 / 1093 | 2080 / 4D5E | 5／StormWithinWithout、AgeOfEndlessFrost |
| Thunderregnum | 1346 / 1093 | 2084 / 4D63 | 4／ThunderboltPuddle |
| APryingEye | 1252 / 1018 | 1970 / 47DC | 4／SearchMarkOfDeath |
| ServingDarkness | 1252 / 1018 | 1972 / 4772 | 6／SweepingMenacingCharge、MenaceCharge |

客户端证据在`.tmp/crescent-table-review/query-03.log`、`report.json`和`review.txt`：新增规则95个动作及完整源AID142个动作均存在，95个规则动作的ExtraCastTime100ms均为零。未激活视觉动作41973/41975/41977/41979/41983/41987/41991为700ms，不据枚举补机制。CFC1018/1093与T1252/1346双向核对；FATE正式中文名称来自本机Fate表。Fate行没有TerritoryType字段，未将地点行误当成FATE至Territory的直接外键；`query-02.log`的错误关联尝试保留且不计通过。

变体生产语义：

- Airburst只在原生NPC OID46D8创建时追加量化R11、当前钟+9.8秒。销毁保留旧预测与原Actor引用；同ID新代追加，41386真实Finish按ID只删首项，无统一超时。
- Rupture读取60个真实状态槽，4221且Param=2的Gain追加量化R16、当前钟+7.1秒，不去重，不因Lose或时间删除，29808真实Finish按来源ID删首项。冷激活逐组件、逐Actor执行Created→Cast→各状态槽，状态包含Pet；热状态仅排原创建类型Pet，Player/Chocobo/Buddy允许。原生E000来源归零、零剩余时长、负值绝对值和100000秒封顶，延长严格大于1秒才Gain，其余仍更新比较基线；同代类型快照不改原ActorType。
- Burst每次查询恢复基础风险/默认颜色；只比较WildWildBreath原列表第一项，cross严格早于circle时将圆改为非危险且显式AOE色，等时不抑制。不是取最早cross。源默认显式AOE黄褐色、Danger黄色和默认主题三态分别传入实际预览，不读取旧桥颜色配置。
- 两种Concentric保存独立序列、顺序及原锁点。真实Finish可来自其他实体，以order、X/Z每轴1码、方向0.05弧度匹配首条，晋升用消费时钟+2秒；三段R10、R10–20、R20–30。只有Update后刷新显示缓存，普通事件查询不提前刷新。
- Freefall仅47598且当前cast尚未生效时建立R12三项，精确额外延迟0.23/3.06/5.84秒；首项可见、全部Risky=false、默认颜色。47584真实Effect消耗首项，组件独立非零GlobalSequence去重，零序号逐包消费；Start重置序号集，严格超过activation+1秒才晋升超时项，普通Finish不消费。
- Storm以caster当前位置锁R10或R10–40、float NPC钟加1秒，任意新对应Start替换单项。真实Effect或后续同cast原生响应快照保留EventHappened；正常Finish保留，取消清理，正确49766/49767 helper Effect清理，错误helper不清，严格超过activation+1秒清。后续快照补历史不重启cast及判定钟；已发生Freefall的冷激活也不补造队列。
- Frost与九动作Puddle在查询时原地排序，最早activation+0.2秒包含边界内为Risky/Danger，后项保持可见且AOE色。Puddle按来源ID避免重复、使用NPC钟减1，Finish/超时不清；组件独立非零序号去重、零序号逐包按source清除，消费后尾项晋升。精确DateTime边界和+1tick另测，不将`3.2f+.3f`误作`(3f+.3f)+.2d`。
- Observer按47DD组后4818组、各自世界插入序输出，死亡隐藏；实时位置/方向、R9总120°、now+1.1秒持续更新。源额外即时R6总90°导航独立注册，不替换R9。Oogle默认10000范围凝视按源保留。
- Charge用真实delta长度、量化caster起点和锁定方向、宽8；自身分组到99项时才排序。Menace圆在42179 Start锁落点、NPC钟+5.2秒，只有42180 Finish清全，无超时；与Charge本身的Finish独立。
- SweepingCharge仅主怪当前42178提供闭R5、内5外0的精确弱goal与“Follow the charge!”全局提示。既有`MechanicHintsConvert.ConvertGoalZones`要求总峰值至少100，本模块单独weight5不会产生导航；原生保留`ChargeGoal/ChargeGoalScore`和提示，**不借迁移新增SafeArea、自动跟冲或治疗策略**。普通Charge危险导航照常输出。
- ADelicateBalance保留真实FATE显示圆，但导航使用当前观看玩家中心R30；主怪priority1、其余战斗目标0、其余-3，PendingDead不可被setter抬升；CryOfHavoc4770额外标记。共享选敌对1252/1346沿用Hydatos已验证的源List.Sort顺序、当前合法最高优先级及X/Z最近规则。

实时LogEvent/HandlesCast允许更新原始对象和组件事件，但不运行模块退休/晋升；Framework同步才执行该步骤，避免同帧重复事件提前拉起Pending。回放相同World.Version的事件扫描只推进时钟，不重复生命周期。稳定AOE使用原句柄；移动、朝向和选敌均经公共门控，ARR/MP回放仍禁执行，停用与owner释放不清其他owner替换的边界。

新增差分使用真实构造的十一BossModule，按实际激活顺序注册全部组件，以真实ActorState的CastInfo/CastEvent对照MP模型。44普通组件覆盖2247个组件事件边界和150984个独立几何点；变体逐项比较精确形状、顺序、原Actor、DateTime、Risky和三态颜色。Growth另用真实`MechanicWorldFeed`覆盖60槽、零/负剩余、100000秒、严格刷新和冷热类型；Charge对照源闭R5得分及既有桥不生成goal。模型对照不代替实际门面与求解器验收。

本次最终本机证据（`.tmp/halatali-verify/`，均退出0）：

- `native-crescent-variants-20261125-model-05.log`：56场景PASS/0FAIL（新月岛24、Hydatos及共享选敌/控制32），包含后续同cast响应快照与重复事件不晋升反例。
- `native-crescent-variants-20261125-build-02.log`：最终生产0错误、4个既有Crucible警告，隔离SDK10.0.303，未部署。
- `native-crescent-variants-20261125-replay-01.log`：首次构建DLL的72条PASS/0FAIL，包括元数据、完整Effect、四组Concentric真实Finish、稳定句柄、全部十二变体、R9/R6双导航真实SafeZoneSolver无fallback、Seek和owner；随后修正Danger为源默认黄色并重建。
- `native-crescent-variants-20261125-catalog-02.log`：最终DLL无筛选全目录1396条PASS/0FAIL，含290入口逐文件独立编译、上述专项及所有旧公共消费者、PvP/移动/回放执行隔离；比首次专项额外覆盖Freefall/Storm后续同cast原生响应快照和实际黄色预览。
- 最终DLL SHA256：`a5dc7747036cc8026ab5a598965e10ae68703ec61479e72d48b71814f250321d`。`build-01/catalog-01`及其`faa03b7c...`指纹为配色修正前中间版本。`tools/generate_crescent_fates.py --check`验证16源/69组件声明一致。

失败证据继续保留：`model-02`是新增oracle Enemy构造参数缺失的编译错误；`model-03`为19PASS/3FAIL，分别是直接ActorState夹具绕过Feed的负时长归一化、跨组Concentric测试残留，以及float钟与精确0.2秒DateTime边界混淆。修夹具后`model-04`22PASS；随后补真实Feed与接入修复得到`model-05`，没有放宽容差、删除断言或降低旧十三组件覆盖。

耗时采用日志创建至最后写入的本机文件时间，仅作命令墙钟证据：集中模型29.506秒、首次生产构建21.548秒、共享DLL专项18.134秒、首次全目录92.568秒，合计161.756秒；此合计不含最终配色修正重建及第二次全目录，亦非整批编码耗时。前半批跨上下文审查、编码和返工没有独立连续计时，不能倒推或声称已证明总体提速。本次增加十一真实源，集中初构建后有一次显示修正重建；后续批次继续分别记录审查/编码/验证/返工，而不按生成代码行数评价速度。真实采集时序、仇恨内存、游戏像素及宿主执行仍待实机；缺失原生历史的旧录像不从实时补造。


## BrainDrain：进化的毒鸟

以FATE1967的真实活动场地为准，Primary4737。组件顺序ZombieScales/AeroII/ZombieBreath/QuarryLake/BreathWing/TripleFlightCyclone，QuarryLake消费42003而非视觉42002。ZombieScales组42000/42001为半径40半角22.5°，最多显示6，完整队列数量大于2时前2项危险色；隐藏项继续持有并按源Finish晋升。新增限额参数默认保留既有消费者行为；生成器原16项声明逐字节不变。

TripleFlight起于42012或42009：分别Donut10–20→Circle10或Circle10→Donut10–20，第三段为前后各40、全宽10矩形。三项锁同一Spell位置/朝向，两个后段均为原finish+2.1f，不能把第三段写为+4.2。查询最多显示前两项，只将队首Risky置true；完整队列仍大于1时把该原项Danger置true，之后不清颜色。多次Start追加独立三段，不排序不覆盖。42012/42011/42009/42013/42014的Effect跨caster删除一个队首；普通/无关Finish、销毁导致的Finish和逾期不清队列。

源差分包含两种起序的冷热激活、重叠六段、隐藏Risky/颜色写回、两后段精确时钟及跨casterFIFO。实际DLL覆盖8读条/6显示/2危险色、普通/凝视/伤害诊断、Finish与无超时、Seek重建和owner释放。沿用已验FATE真实圆形边界、生命周期及执行门控。

最新增量20261202-CrescentBrainDrain：一源类型定向验收，正式922 verified /291 pending /1 review，另45 excluded、1214目标不变；420入口含Ttur未完成候选，Crescent FATE原生声明增至17。南岛FATE1967 BrainDrain六实际组件，CFC1018/T1252客户端正反核表、源22唯一AID/11消费AID核表；ZombieScales两AID组队列保隐藏项，最多显示/规划6、总数大于2时前2 Danger；AeroII R4、ZombieBreath R40半角90、QuarryLake42003 Gaze40、BreathWing诊断；TripleFlight 42012/42009两种起序，固定Spell位置朝向，Donut10-20/Circle10/前后40宽10Rect；两个后段均finish+2.1f，最多显示2、只晋升队首Risky、Danger粘性写回，五种跨caster Effect只删除FIFO首项，Finish/时间不清、重叠队列隐藏状态逐项源差分；model02三场景、build01、replay01实际DLL入口exit0；八读条隐藏晋升、6/2显示、冷队列/Seek/owner/回放禁执行；generator --check通过，旧16声明逐字节不变；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `ca185796127455af6a63f335e3b69de9a1216a5f2d7b8197c04758877d390a5b`，证据`.tmp/crescent-brain-drain-20261202/source-manifest.json`。model01因测试漏引入嵌套AOEInstance类型编译失败，补using static后model02通过。未提交、推送或部署。


## GoldenGuardian / RoughWaters：FIFO与两段同心

GoldenGuardian：FATE1963「古代怪石——金色石面」、Primary471A，按FlamingEpigraph/FlaringEpigraph/Epigraph/EpigraphicFireII/ErosiveEye/TongueLickOfFlameInOut/TongueLickOfFlameOutIn激活。FlamingEpigraph R60半角30，显示上限4，完整队列大于2时前2危险色。ErosiveEye锁Spell位置及时钟，41792/41793普通、41794/41795反凝视，范围50，只消费FIFO首眼；任意匹配Finish跨caster删首，Effect和超时不删。普通禁面向半角45、反凝视禁背向半角135；眼睛危险色与正/反视线弧分开，规划面向复用执行层门控。

RoughWaters：FATE1962「涌潮海魔——纳木」、Primary4718，按TwinTentacle/EncroachingTwinTides/RecedingTwinTides/VoidWaterIII/VoidWaterIV/Tideline激活。触手41779/41781追加两个R60半角90锥，锁Spell位置及朝向，第二段转180°、+2.1d；四AID Effect跨caster删首，查询只把队首Risky置真，Finish不清。队列恰为2项才额外产生原SDInvertedRect(Primary.Position, first.rotation,2,2,40)；保持现有host补集转换为优先级1的全宽80、长4中心站位目标，Primary动态移动、朝向锁首段，不作显示AOE。

Tideline仅41771 Start追加9项：Spell位置前50全宽10矩形，之后(169.5+5i,701)朝向π和(154.5−5i,651)原Spell朝向，前50全宽5，四对激活+2/4/6/8秒，位置量化。41771/41772 Finish跨caster删一首项，Effect/时间不清。count=9显示3、count>3显示4、其余全显；显示4时前2、显示3时第0置Danger/Risky，显示2时两项置Risky，原字段只置真不反清。

两模块四种同心序列均Circle10↔Donut10–40。只有第一动作Start创建，第二动作Start不创建；Finish按order、每轴1码和零旋转0.05匹配第一序列，下一段now+2秒。显示缓存在Update才刷新，不因查询或时间推进擅自推进。源码差分核实冷热、相同原点多序列、错序/epsilon边界、隐藏状态、跨casterFIFO与动态导航转换；实际DLL核实双入口、显示/规划、反凝视面向、两种同心、Seek及owner释放。既有凝视保持全局Cast插入顺序，旧17条生成声明逐字节不变。

最新增量20261202-CrescentTwinFates：GoldenGuardian/RoughWaters两源类型定向验收，正式924 verified /289 pending /1 review，另45 excluded、1214目标不变；422入口含Ttur未完成候选，Crescent FATE原生声明19。客户端CFC1018/T1252/FATE1963及1962核表，24消费AID ExtraCastTime均0；四种TwoConcentric保Spell位置、零旋转、Finish按order/每轴1码/旋转0.05匹配首序列、下一段now+2、Update显示缓存；model02五项源码差分含冷热/重叠/无TTL/隐藏字段，既有11模块44标准组件及旧三段同心专项均exit0；build02及replay02实际DLL双入口exit0，显示/规划/Seek/接管/owner与回放执行门控；旧17生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `1a252406a25f4bffbc5c574a35e26d1cde84f07fef3c92f28c58c7823dd7b29d`，证据`.tmp/crescent-twin-fates-20261202/source-manifest.json`。未提交、推送或部署。


## RegnantChimera / Machetaur：方向预告与生命周期

RegnantChimera为北征FATE2076「水边暴君——统领奇美拉」，Primary4C7D，七组件顺序DragonsBreathSequence/IceBreathSequence/Duobreath/IceRoar/ChaoticChorus/RamsVoice/DragonsVoice。两种三段吐息分别首动作48629负120°、后段+2.709/+5.446秒，以及48631正120°、+2.72/+5.49秒，Start替本组件全队列；Duo50111→50116、50112→50115，第二段反向/+3.175，仅替同ID旧队列。全锁Actor当前位置与Spell朝向，不用Spell落点。已发生Effect的冷读条不建；只显示前2（Duo显示全队列），每次输出副本仅队首Danger/Risky、后项AOE色，隐藏原项不写回。Effect按Action+casterID移除，非零sequence按组件跨Start持久去重，0不去重；Finish不删。死亡/销毁按ID删除；严格now>activation+0.75过期，Update和查询均处理。

冷组件激活补齐每组件、每Actor先Start再Death的关系；已死亡非Primary仍有未来有效读条时，必须先建立再按该组件清掉，不能只依赖热死亡转换。本批三种breath没有状态回调；新增Death调用仅清当前rule，不改变其他消费者。该缺口由独立复核指出，四种动作先在源差分复现0/2，再修复并单专项复验，实际DLL另补四种cold dead输入。

IceRoar不等待48635读条，而是动态显示当前存活4C80球R12、Danger、默认激活与零朝向；销毁即去。RamsVoice R9普通Start，但任何Finish不删，只有Update严格晚于激活+2.25秒清；查询不提前清。DragonsVoice两AID为Donut8–30同队列，ChaoticChorus R6。

Machetaur为北征FATE2074「暴力牛魔——好战弥诺陶洛斯」，Primary4C26，五组件顺序OctupleSwipe/FocusedTremor/FocusedTremorCircle/BruntOfTheBattlefield/Uplift。Octuple视觉47600且未EventHappened时清队列，缓存finish+0.55；短预告47601未Effect且队列未满8时，锁Actor位置/Spell朝向，首项优先未来视觉时刻、否则预告finish+7.6，其余原队首+count×2.1。最多显示2，初始只队首Risky/Danger；三AID Effect跨casterFIFO且非零sequence跨视觉重开不清；严格晚于队首activation+1秒连续过期并晋升新首原项Risky/Danger。Finish不清。

FocusedTremorCircle三AID分别Circle10/Donut10–20/Donut20–30，锁Actor位置与Actor朝向（并非Spell朝向）；显示用稳定OrderBy副本取2、仅副本第一项危险；Effect先用原List.Sort按激活排序再删首，任何sequence均消费，不去重、不按caster，普通Finish/超时不清。Raidwide仅伤害诊断，另两个普通Circle10/R6沿用真实Finish。

最新增量20261202-CrescentDirectionCombos：RegnantChimera/Machetaur两源类型定向验收，正式926 verified /287 pending /1 review，另45 excluded、1214目标不变；424入口含Ttur未完成候选，Crescent FATE原生声明21。北岛CFC1093/T1346/FATE2076及2074客户端双向核表，26消费AID ExtraCastTime均0；十二组件按源激活顺序原生持有；model01五组源差分exit0，独立复核发现cold dead非Primary缺死亡回灌，新增四动作案例先复现源0/native2，补每rule先Start再Death清理后cold-death-fix01单专项exit0；build02及replay02实际DLL双入口exit0，四种cold dead、显示Risky、去重/TTL/Seek/owner/回放执行门控；旧19生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `b24068fc7f4ed8c7881f4600bcb8361b167c7fad82cb50a1debc1cc6caf0433f`，证据`.tmp/crescent-direction-combos-20261202/source-manifest.json`。FatalAllure待生效状态、InconstantGardener强制移动及WavedAway波列仍保留原桥。未提交、推送或部署。


## WavedAway：配对波列与强目标评分

北征FATE2077「历战水马——凯尔派总领」，Primary4B1F，组件WaveWhistle/WaterIV/BloodyPuddle/StormWaveStart/StormWave。普通矩形前25全宽50、伤害诊断、R8圆和起始矩形前50全宽10；后二者固定危险色。StormWave形状前后各25、全宽5。47387 Start为每个原Actor创建右/左两条独立线：用Actor.Rotation的方向正交R/L×5，不用Spell朝向或落点；初始Actor.Position+step+step/2，每线4次、最多显示2次，激活原castfinish。future先按线顺序发布，再发布imminent；位置逐项量化。

47387真实Finish只Find第一个同caster WaveSet并标记Started；显示缓存到下一次Update才变化。Future始终AOE色且Risky=false，imminent只有其所属set.Started才Danger/Risky，未开始也仅显示。缓存只在新增线、Finish或命中Effect时刷新，单纯时间推进不重算future的max(now,nextclock)+2时钟，不设置TTL；销毁与死亡也不主动清预测。

47387/47388 Effect不用sequence去重、不要求所属caster；按该Effect Actor当前位置+每条线Advance/2，逐轴1码Find首线。命中后Next=该位置+Advance，下一激活now+2，次数减1；耗尽移线，只有一对都不在线表中才清set。重复同ID产生多个set时，Finish仍只标首set，不能全部标记。

StormWaveStart另有GoalZones：对每个锁定AOE，两侧各移1码，只要位于任一原矩形即加100分。原生保存相同逐点评分，再按既有host合同转换：FATE真实中心、半径夹5–60、0.5网格，最大分至少100；取正分格中不小于max/2者，超过正分格65%时整体跳过；最多取2个连通组件、最少2格，角点偏移−0.5cell。0.5秒缓存与旧host一致，移除源cast后到下一评估前保留旧多边形。输出仅导航目标priority1，不混入显示或伤害区；单个二元100目标通常被原覆盖率规则拒绝，不能改为直接发布矩形目标。

源差分覆盖冷热、Actor朝向0/.7/4.2且区别于Spell朝向、左右各4次推进、跨caster/同sequence、未匹配事件、重复原caster首set、销毁保留与无TTL、逐点Goal评分和转换多边形逐顶点相等、半秒缓存保留/释放。实际DLL覆盖初始仅起始矩形规划、Finish后双当前波规划、8次Effect退休、puddle/raidwide、三个重叠强Goal与波列显示分离、Seek/owner及回放执行门控。

最新增量20261202-CrescentWavedAway：一源类型定向验收，正式927 verified /286 pending /1 review，另45 excluded、1214目标不变；425入口含Ttur未完成候选，Crescent FATE原生声明22。北岛FATE2077历战水马/Primary4B1F、CFC1093/T1346客户端双向核表，5消费AID ExtraCastTime均0；五组件完整激活；配对Exaflare锁原Actor位置及旋转、左右步5/起点7.5/每线4爆/最多2显示，Effect以actorPos+Advance/2逐轴1码匹配首线，不按caster或sequence去重，下一段now+2；真实Finish仅标记首个同caster WaveSet，Future只显示、imminent按Started参与导航，输出按Update count/version缓存，不随时间刷新，death/destroy不清预测；StormStart Goal100原始评分逐点与旧host采样多边形差分，0.5秒缓存/65%正分格过滤/2组件保留；model01四组源差分、rotation01三Actor朝向冷热边界、build01/replay01实际DLL入口exit0，重复ID首set/隐藏风险/八次同sequence坐标推进/强Goal与显示分离/Seek/owner/回放执行门控；旧21生成声明逐字节不变，generator --check通过，独立复核无剩余确定差异；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `0e0f502463c21ef67506756569f4c42d530933e635f55c84c8465599cdbf0016`，证据`.tmp/crescent-waved-away-20261202/source-manifest.json`。FatalAllure待生效状态、InconstantGardener强制移动仍保留原桥。未提交、推送或部署。


## 超魔之塔极限版 Boss2–4 原生接入

最新增量20261202-ForkedMagicExtreme：三源类型按家族集中验收，正式940 verified /273 pending /1 review，另45 excluded，1214目标不变；438入口含Ttur未完成候选。T1346/o6b2本机核表；CFC1114/Content47为超魔之塔入口，CFC1093/Content46同区域，源码无CFC门控，生产亦不加；源WIP，按实际五组件迁移，注释中的其他进阶机制不列已实现；三个ReplayValidatedCastAOEs仅override参数，复用已验CrescentValidatedAoes公共合同；18实际消费AID，Start锁原caster位置/施法朝向，原NPCRemainingTime时钟，保extra非零47492/48384/48386的raw合同而不额外叠加；SwordDancer主AOE保96宽48长中心矩形，Index保Donut0-15；DancingSwordTelegraph五OID/Timeline9710、pose0/4/5月环10/15/20-40，pose6/7/31圈10/15/20；未知pose保旧项，已知pose按ActorID删旧再追加原位置与Now+9，严格Now>Activation+1过期，无Death/Destroyed/Finish额外清理；DarkSurgeTreads从Start/cold组件激活的Now+4/+6生成+10/-10/+20/-20四条，前两Risky，后两永不晋升，无TTL，任意caster47500 Finish清全部，新Start替换全部；三源主怪允许Dead/Untargetable显示，普通Pull与TrivialPhase结束，中心与Square25按源；model01初始化前查表夹具失败，修正后model02三组源差分exit0；build01零错四既有警告，replay01实际DLL三入口专项exit0；真实默认发现/18动作接管及未激活枚举不接管/untargetable主怪显示/Timeline与Risky导航/Finish与完成/逆Seek/owner/回放禁执行；独立静态复核无确定差异，全目录0次，SDK10.0.303；不声称OID→NameID关联已核，SDK11与实机未验。DLL SHA256 `24327bbd9ee41b0b31c76306c11228a0f8c03c9860e7a48d76c25fbcace957c6`；证据`.tmp/forked-magic-20261202/source-manifest.json`。未提交、推送或部署。


## 超魔之塔极限版 Boss1 原生接入

最新增量20261202-ForkedAevis：一源类型定向验收，正式941 verified /272 pending /1 review，另45 excluded，1214目标不变；439入口含Ttur未完成候选。T1346、CFC1114核表沿同塔合同，源WIP且无CFC门控，12枚举OID与16实际消费AID存在，16项extra均0；三实际组件TwoHeadedAevisAOEs/IceFlameCross/MahjongMechanics；16组Validated参数及9个LocationTargeted按源，复用CrescentValidatedAoes，余7项锁caster原位置；中心-900/700、Square20；Primary默认Pull或任一绿蓝头targetable且InCombat即可激活，无额外Dead判断；只显示绿头列表再蓝头列表，保原Actor缓存与创建/销毁顺序，允许Dead/Untargetable，不画Primary；仍由Primary普通TrivialPhase结束，不以头部存活延长；47685保Validated一条加custom四条重复方向，锁caster原位置/spell旋转/原Finish时钟，任意caster Finish清全部custom，无TTL；Mahjong Tether19B按大绿/大蓝头给目标ID缓存雷/冰bool，冷热回灌，不因Untether/死亡/换代清色；Icon2D2-2D5消费事件actor，忽略targetID，不去重，复制原位置及当时同色15码内存活球位置/朝向；Mark全部Danger色，激活分别Now+0/12.5/12/11.5，仅1号Risky；球扇普通色且始终Risky，立即显示、严格Now>Activation+1删除，不采注释17秒；颜色Count>32清空且不清已发布AOE；model01三组源差分exit0，build01零错四既有警告，replay01实际DLL专项exit0；真实默认入口/16动作接管与未消费枚举不接管/双头显示和Pull/五冰焰/冷热连线与Icon actor/独立颜色风险/Finish/逆Seek/owner/回放禁执行；共享FTME2-4路径语义不变，独立静态复核无确定差异；全目录0次，SDK10.0.303，SDK11、OID→NameID关联及实机像素未验。DLL SHA256 `c2f666ae9abc2633a2c8c1a3965b85ebc932596df745abfb2a26684921289e11`；证据`.tmp/forked-aevis-20261202/source-manifest.json`。未提交、推送或部署。


## 普通魔之塔 Boss3 原生接入

最新增量20261202-ForkedNormalNecrophobia：一源类型定向验收，正式942 verified /271 pending /1 review，另45 excluded，1214目标不变；440入口含Ttur未完成候选。T1346/CFC1093沿本机同塔核表，源Contributed；源GroupID1017对应另一内容，不增加错误CFC门控；三实际组件NecrophobiaAOEs/DarkCurrentTreadPreview/ElectricBoundary；10个Validated参数复用已验CrescentValidatedAoes，12消费AID存在且extra均0；中心100/800、Circle23.9；主怪允许Dead/Untargetable显示，普通Pull及TrivialPhase结束；47477锁Primary原位置与spell旋转，忽略helper位置/LocXZ，中心及正负10/20共五条中心对称60x10矩形；按CastFinishAt及+2.1/+4.2排序，严格Now>Activation+1过期，Prune后队首+.5内Risky且Danger色，后波普通AOE色；47477/47478 Effect删除Activation<=Now+1.25整波，不核caster/位置/sequence，Effect不先Prune；Finish/取消/死亡/销毁不额外清custom，新Start替换全部；Validated按公共合同清理；ElectricBoundary仅Active时红色3px圆描边，没有危险区；model01第一组通过后显式AOE色oracle映射失败，精确补该组件后model02后两组PASS（交接未保留退出码）；build02零错四既有警告；replay07实际DLL专项exit0，发现并修复未Active描边提前显示；replay03/04夹具误用LogSystem而非NativeActionEffectEvent，replay05/06过期断言早于末波Activation+1，修正事件及时间帧后通过；默认入口/12动作接管及visual不接管/开战前显示/五条预览一条导航/整波晋升/Finish/TTL/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303；SDK11、OID→NameID关联及实机像素未验。DLL SHA256 `f07756fd05d4baa0ebc171eb1475ab1ea1ec5a77b163e07239765691408e613b`；证据`.tmp/forked-normal-necrophobia-20261202/source-manifest.json`。未提交、推送或部署。


## 普通魔之塔 Boss1 原生接入

最新增量20261202-ForkedNormalAevis：一源类型定向验收，正式943 verified /270 pending /1 review，另45 excluded，1214目标不变；441入口含Ttur未完成候选。T1346/CFC1093本机双向核表，主怪/双头/双球OID与状态5403/5404存在；13消费AID存在且extra均0，48243名空但行存在；源Contributed、GroupID1017错误不新增该门控；四实际组件TwoHeadedAevisAOEs/OrbExplosions/StormsBreathKnockback/TimedCurseKnockback；11Validated参数复用已验合同，7项LocationTargeted，其余锁caster；ArcaneBeacon为中心60x5；双头任一targetable且combat可Pull，只画绿头再蓝头并允许Dead/Untargetable，Primary普通phase结束；球按Created时OID/原位置缓存，死亡/销毁仅删未选球；50697/50698按Loc15码内属性选取，47735选全部剩余；锁Finish+2，Start先删严格过Activation旧预告，Finish删>=Activation，Update严格>Activation+1；冷激活保逐组件逐actor Created→Start→Death→真实status槽，未预建全球；48243仅一条中心14码击退，Start替换、Finish按caster删，无Effect/TTL额外清理；47616视觉不接管；Storm按真实64队伍槽免疫，source布尔投影Square20已验合同复用，R5安全填充仅显示且不受免疫；5403/5404按actor最后真实槽锁±X20，ExpireAt>Now才采用否则Now+13，Lose按ID删，严格>Activation+1过期；源TimedCurse重写status不转发基类，原生亦不应用免疫；提示边界20、导航19.5分开；落点危险仅取Validated+Orb中activation差<=3的全部形状，不过滤Risky，原始平移后布尔判定；月环内边界线段按source严格内洞，用解析切点分类，不使用普通闭内边界DonutGeometry；落点标记沿from→to射线夹场地，真实终点用于判断，前景顺序为Storm落点/线→安全填充→Curse落点/线→双头；七组定向覆盖形状/冷热球/状态槽/免疫差异/混合落点/TTL/几何ULP线段/slot63/射线边界；model01夹具tuple类型编译失败，model02前三组PASS后第四组额外断言误用普通零时长快照；model03按显式ZeroRemainingTime连续帧验证fallback及strictTTL exit0；model05几何PASS后旧source夹具未恢复高槽失败，补既有64槽oracle恢复条件后model06 exit0；model07射线exit0；独立复核发现高槽截断、月环线段、越界标记与绘制顺序差异，均定向修复；build03零错四既有警告，实际DLL replay03专项exit0；replay01在Pull同帧读条触发冷球枚举而非热选球，夹具拆分Pull；replay02稀疏录像未移除过期状态导致重新观察Gain，补真实StatusLose后通过，strictTTL由model03连续帧覆盖；全目录0次，SDK10.0.303；SDK11、OID→NameID关联及实机像素未验。DLL SHA256 `9f6c4b5745f23bf7259fa4393a4e544804742b41745fbd8e62c98eb5ef38c6eb`；证据`.tmp/forked-normal-aevis-20261202/source-manifest.json`。未提交、推送或部署。


## 普通魔之塔 Boss2 原生迁移

批次20261202-ForkedNormalSword：一源类型完成离线验收，正式944 verified /269 pending /1 review，另45 excluded，1214目标不变；442入口含Ttur未完成候选。T1346/CFC1093、OID4D76/Name14820、31项引用AID经客户端表核对；源Contributed。MP原生持有全部实际激活组件；两构造Keep与11普通组件分离，按原Actor引用保存pending历史，Created、超距卸载重建、Load绑定及取消/死亡/销毁保留原生命周期。状态机遵循phase先于state、CastEnd进入激活及逐组件冷灌；源实际ID最高0x111，>0x260转换不可达，未按注释擅改。Thrown显示实际长度、导航24；Cyclos取ModelState快照且初始Risky为真。SwordDance保不完整markers、四标记出三刀、Finish晋升隐藏第四、fallback及首刀Goal，显示与AI Risky分开。Turn八形状保同caster替换、原actor活剑到点<=1码、严格>CastEnd+3过期，Effect匹配含重复计数，Finish不计数。Swordspear只由49596/49597 Effect TargetPosition记录顺序，49599 Finish推进；R6全角30度Guide与加权Goal，R6圆外禁区和显示互不替代；箭头独立于免疫和墙体仍保24码，marker用射线投影到Circle23.7。只绘制可选中且存活Primary，查询池不扩绘。SpinRing>=99排序及任意Finish按caster删首；Forbidden单独排序、Goal后置。修复pending重建漏构造和圆外禁区旧网格采样丢失，后者复用既有直接几何转换并补host点位核验。模型分组source差分覆盖队列、锁点、8形状/TTL/Effect计数、状态ID、冷热构造、pending/repending、SpinRing100项、加权Goal网格及投影边界；实际DLL专项覆盖入口默认发现/区域/接管、构造预览、phase保留重建、EAnim/FIFO、Effect Guide、免疫下独立显示和导航、24码线段、死亡、反向Seek及owner回放门控。全目录0次；SDK10.0.303，SDK11与实机像素未验。 DLL SHA256 `af1c1960d91db48ab0f5de6e7a44383ee4b26bf1264549f694ed68b09e28aa81`；证据`.tmp/forked-normal-sword-20261202/source-manifest.json`。未提交、部署或推送。
