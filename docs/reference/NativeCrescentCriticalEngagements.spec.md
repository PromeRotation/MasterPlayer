# 新月岛 Critical Engagement 原生机制

## 边界与来源

首批为 CE101BlackRegiment、CE102FromTimesBygone、CE103WithExtremePrejudice、CE106TrialByClaw、CE108CalamityBound，分别7/7/2/7/9个实际激活组件，共五个完整源类型、32组件。生产状态由 `CrescentCECatalog`、`BozjaEncounter.CrescentCE` 及两个队列模型持有，不构造 BossModule 或 MechanicSession。源仅用于离线差分。

客户端核对文件为 `.tmp/crescent-ce-batch/client-report01.json`。共同 Territory1252 / CFC1018；DynamicEvent34/39/43/38/37依次对应上述五模块，不能将 DynamicEvent row 当 BNpcName。96个唯一源AID引用均存在；CE106五个视觉AID41762/41750/41751/41752/41753额外时间为900/800/1000/200/400ms，实际组件消费AID均为0。OID只据源。

DynamicEventId是元数据。当前实时/回放没有CE DynamicEvent输入，源按Actor、基础战斗条件和Party0位置拉起，因此不增加动态事件开启门槛，不借用FATE退休合同。每个入口独立owner、原Actor和加载生命周期；未完成CE、混合Zone仍保桥。

场地由五个实际源Bounds导出，保Center、Radius与多边形。CE101为(450,357)方形半边20；其余四者依次为(-800,245)/R24.5、(-352,-608)/R19.5、(-413.9,75)/R24.5、(-340,800)/R29.5的实际32边多边形。源场地谓词与生产逐点对照。CE101为Party0方形20拉起，其余圆25，均保基础Primary Targetable与InCombat。

## 共用合同与实例映射

普通SimpleAOEs、SimpleAOEGroups、RaidwideCast、Spread、BaitAwayCast及TimedCastHint复用已验原生输入/输出。每个实际消费AID经共享模型差分和实际DLL批次驱动验证，覆盖实际激活顺序、锁点锁向、判定钟、风险显示、普通Finish及伤害诊断。源基类、输入和输出依赖不变时复用既有原Actor/代际、Party64/60状态槽、owner、PvP、总移动门控及回放执行隔离证据；不为每个普通实例重复展开基础合同。

Spell Start/Finish/Effect与Created沿源NPC过滤；Tether/Timeline/EAnim不额外加NativeNpc门槛。冷激活按组件→Actor顺序补当前Created、读条、连线，瞬时Timeline/EAnim历史不从当前读条猜造。

敌人绘图保源lazy列表首次查询与Created追加/Destroyed删除顺序，不能每帧用Dictionary枚举替代。显示适配沿现有MP约定：场地clamp后的红R.5敌人点，CE102玩家Danger红/Interesting精确192/255灰R.5点，源普通玩家由MP基础层显示；不声称源Actor箭头像素一致。导航、显示和执行分别验收。

## CE101 Black Regiment

ChocoSlaughter41151 Start取caster当前位置与方向，R5、步5、间隔1.1d、left5/shown3；41151/41152真实Effect按caster当前位置逐轴1码首匹配推进，普通Finish不推进。发布仅在线数或真实推进版本改变时重建，漏Effect后不得随每帧Now漂移未来圈时刻或generation。

ChocoBeak只消费OID46A8的Timeline0x11D1，锁量化位置/当前方向、长50/全宽4、Now+9.1d。41163普通Finish按casterID首删，不以读条冷回补Timeline。

ChocoDoublades双AID/前4/expected8；ChocoWindstorm提前显示R16，剩4秒才Risky与发布导航。其余按Catalog实际配置。

完成先检查46A8 lazy列表全部Destroyed（Dead不足），再取缓存原BlackStar46A5的Dead/Destroyed或null。StateMachine完成检查先于UpdateModule缓存：预战不缓存BlackStar，首个活跃帧缓存仍null可直接完成。保留该源分支，不用当前存活同OID对象替代原引用。绘图组46A7→46A6→46A9→缓存BlackStar。

## CE102 From Times Bygone

MythicMirror四AID追加锁定AOE，不排序；只显示首项钟+5d严格连续前缀，普通Finish四AID跨动作按casterID首删。

ArcaneDesign41134清原表和计数；41135追加R6、Now+8.2d。41136空表也增计数，恰48才清表复零。显示为Skip(NumCasts).Take(32)，即使切片为空，原表Count非0仍另发中心R6.6、Now+8d导航。

LotsCastSpread与LotsCastTB每Update按目标ID重绑当前Actor，查不到保留旧引用；该override不推广给其他模块。TB R6、Tankbuster伤害类型和全局cleave提示。ArcaneLight41141设置raw结束+.9d，只有41142真实Effect清钟，普通Finish保留。

## CE103 With Extreme Prejudice

Tether303锁target圆16；304锁target十字长40/半宽5；306锁source圆16/default方向。303/304缺target不加。位置量化、Now+6.1d；Untether不删。四普通Finish AID按casterID首删。

仅显示首项+4.8d严格连续前缀；末可见项晚于首项1秒时将首项Danger原地置true并保持粘性。VassalVessel46E2绘于Primary前；所有PotentialTargets赋46E2优先1、其他0。

## CE106 Trial By Claw

六组SimpleAOEGroups保Expected99和GroupedFinish按caster首删、无需Finish AID匹配的合同。圆22剩4秒才Risky；Donut5–31、圆7、Donut7–13/13–19/19–25剩5秒才Risky。提前显示，不能推迟到风险窗才创建AOE。PrimalRoar只消费实际41763，不借视觉技能extra造时间。

## CE108 Calamity Bound

SundersealRoar41336→41337与Gigaflare41361→41362为两个独立结束+.9d的延迟钟，各自真实Effect清除，普通Finish不清。KarmicDrain实际长度60/半角30/Max3，不能取枚举注释40。SealAsunder是有剩余时钟的Enrage提示，不替换为Interrupt。

塔OID1EBCFC Created锁原位置、R3/min4/max8、DateTime.MaxValue；EAnim00040008按该Actor当前位置精确相等首删。Destroyed不删，冷激活不补历史动画。GenericTowersOpenWorld第一次查询缓存全部OID0原Actor，包括死亡和非Party，不补后来对象，也不因换槽重建；与本项目动态Party塔合同分开。

CloisterTorch46CB绘于Primary前；所有PotentialTargets赋46CB优先1、其他0。其他三个无选敌override的模块返回null保基础归一化，不能统一赋0。

## 第二批候选：CE104 / CE105 / CE107

三完整模块分别5/5/6实际组件，共16；客户端核对 `.tmp/crescent-ce-overrides-batch/client-report01.json`，T1252↔CFC1018，DynamicEvent44/36/35，63个唯一源AID全部存在。OID只据源。本批候选在模型、同DLL专项和批次集成检查点全部稳定前保持pending与桥。

CE104场地为固定(461,-363)经源Quantized后的中心、真实R23圆。Lightning三形状为R12/R30/70半22.5扇形；严格首项+3.5秒连续前缀，每次Start后Count>4才用源RefSort合同排序，Finish三AID跨动作按caster ID首删。Heave双AID复用SimpleAOEGroups；Squash精确复用DelayedTankbuster，普通Finish保留原目标/slot/锁钟，只由真实MainTarget Effect首消费；AgitatedGroan41188→41190为结束+.9d延迟Raidwide。

RushingRumbleRampage保Status2193/Extra350为正交，其余Extra为斜向，Lose清方向；Icon578取事件Actor原引用，忽略TargetID。列表空时Icon先清birds，NumCasts==1进入showBait，其余尝试初始化。初始化须AOE空、鸟非空、方向非null；目的点以鸟位置向**未量化固定ArenaCenter**退6码后量化，起点锁Primary量化位置；冲锋6.3d、R30圈9.4d、四扇10.5d。41179普通Finish FIFO；41178真实Effect清bait/增计数/恰5回1/删首AOE和鸟；42984真实Effect删首AOE后再次Init。showBait绘当前首鸟到当前量化Arena.Center的动态矩形、保原激活钟；同时显示“Follow the charge!”。源R12/weight5目标保为可审查WeakGoal意图，沿已有宿主强目标阈值不物化强SafeArea，不新增自动跟冲；与既有Dahu低权目标适配一致。

CE105场地(681,534)方形半21。Clawmarks三OID创建按OID变化推进wave，0/1/2分别Now+6.7d/8.7d/10.8d，后续wave不追加；Start41309/10/11只重置wave和lastOID，不清AOE。R60全宽7，严格首项+1秒前缀，普通Finish41315/16/17跨动作按caster ID首删。ClawingShadow仅OID1EBCF0的EAnim00100020，锁量化位置/当前方向、50半45；Count<3为8.1d否则10.6d，只显示前三，41327真实Effect FIFO，无超时消费。

Crosshatch锁本模块Clawmarks原表非空即隐藏全部AOE；四Start41324/31/23/30按[-90.004°,89.999°,-.003°,180°]，Vertical反序，前两危险色且Risky，后两结束+2秒且Risky=false。41325真实Effect FIFO，删除前Count==3才把剩余两项Risky置true，颜色不改。原Crosshatch Count>2时另发首项原点R5危险补集，隐藏期间仍保该导航。TheGripOfPoison41333→41334 delay为**0.9f提升double**，提示Raidwide+bleed；DirtyNails普通单体Cast。

CE107初始场地从真实startingArena静态对象导出，32边R29.5、中心(620,800)，文件记录原数据哈希。30788 Start且Bounds.Radius>25预览Donut25–30、结束+1d；仅OID1EBD5C Created替换R25圆、中心再量化、清预览，普通Finish不换场。三个实际Raidwide、WhiteHotRage R6与ScathingSweep长60全宽60复用普通合同；HeatedOutburst R13用首项+1秒严格前缀，剩4秒才Risky，HoppingMad查询的是其**raw Casters非空**，不是可见Risky列表。

HoppingMad四Start保静态shape身份：37323圆8+Donut8–60延迟2.1f；30872圆24+Donut24–60延迟2.1d；30873圆16、37041圆8，仅非37323分支Count==4排序。查询首项Risky原地晋升；raw Outburst非空只显示首项，否则Count>1首项Danger粘性。七Effect统一FIFO首删，37805/37806随后按静态shape身份找圆16/8，在index1插对应Donut、该圆钟+2.1d。原Count>=2另发首圆R+2危险补集或首Donut内R-2危险，保持独立于普通AOE显示。

三个模块复用同一Crescent批次source oracle和实际DLL驱动。模型逐事件比较形状/锁点/方向/时刻/顺序/风险/提示/伤害与逐点raw SDF；三实际场地谓词另逐点对照。原Actor、状态槽、owner、回放基础合同沿首批依赖复用，新增status59冷回补、图标Actor/TargetID差异、退休鸟原引用、第五排序同钟、隐藏独立导航与动态变场各有针对性事件流。实时Party仍0..23。新增模块不得借普通实例PASS关闭历史缺口。

## 验证与未验范围

首批模型在 `BozjaRegression.CrescentCEBatch`，实际DLL共享驱动为 `CrescentCEBatchReplay`。逐事件对照几何、时钟、顺序、风险、提示与伤害；自定义队列另有严格前缀/空表Effect/精确48计数、原引用与missed Effect反例。首批实际DLL遍历36个普通AID实例和五套定制事件流，并验证公开预览、真实求解器、反向Seek及停止释放。

RoleDefense切触修复并入本批：源float Contains在负double圆判别式处仍可为危险，圆最近点加入候选后用原float谓词检查，不放宽半径或epsilon。保留C#失败反例，并在同DLL通过真实生产Contains/IntersectsSegment复验。

实时Party输入仍0..23，高槽仅显式离线合同。本机隔离SDK10.0.303；SDK11、实时采样、游戏内雷达/世界显示和实际执行仍待相应环境验证。AnAntidote自动Esuna、Ttur、Rhalgr默认余量、Hansel、CE22、DRN5、Quantum冷方向、DD190与混合Zone缺口不由本批关闭。不新增治疗、禁DoT或深宫流程。

续作批次20261202-CE5：CE101BlackRegiment/CE102FromTimesBygone/CE103WithExtremePrejudice/CE106TrialByClaw/CE108CalamityBound五完整源类型32实际组件完成原生离线验收。正式874 verified /339 pending /1 review，另45 excluded，1214目标不变。实际DLL发现372独立入口，含仍未完成Ttur候选；不能称372项均已迁移。96唯一源AID核表，36普通消费AID实例共享模型差分/实际DLL批次事件流；model08/09各34联合PASS（11本批/8RoleDefense/15QuestControl）。build01为0错4既有Crucible警告/11.12秒；replay02联合16行首PASS，catalog01无筛选2906行首PASS含汇总/五本批模块汇总，全部exit0。DLL SHA256 `69eed9a0b63c6d0f39c6bf8b87c19ae0288e306fe5fabcb80c222a9b4413a342`。生产构建1次/全目录1次；replay01反射ctor缺可选null失败保留，修测试后未重建生产。严格前缀、Effect推进与发布缓存、Timeline锁点、原目标重绑、风险窗、两个延迟钟、OpenWorld懒缓存塔、lazy敌人列表和源完成先于Update顺序已验；五真实场地谓词逐点对照，真实solver默认.5余量验证Orb中心/Trial圆/Calamity塔，逆Seek/owner/回放隔离已验。RoleDefense float圆切触真实反例已修并用同DLL生产Contains/IntersectsSegment复验，未放宽epsilon。红灰R.5点为明确MP显示适配；实时Party仍0..23，高槽仅离线合同；SDK10.0.303已验，SDK11及实机未验。下一批CE104NoiseComplaint/CE105CrawlingDeath/CE107Unbridled三完整模块16组件，客户端63唯一源AID已核，连续实现后集中验证。AnAntidote自动Esuna/Ttur/Rhalgr默认余量/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口保留。未提交、推送、部署。

续作批次20261202-CE3：CE104NoiseComplaint/CE105CrawlingDeath/CE107Unbridled三完整源类型16实际组件完成原生离线验收。正式877 verified /336 pending /1 review，另45 excluded，1214目标不变。实际DLL发现375独立入口，包含Ttur未完成候选。63唯一源AID客户端核表；model03联合21PASS；replay03八CE/46普通消费AID实例与各自定制事件流/真实solver/回放隔离通过。catalog01本批首次无筛选全目录2912行首PASS含汇总/exit0。build02为0错4既有Crucible警告/11.83秒；DLL SHA256 `ebdd87ca58bcb3fb83089aa168ebd5f969bebb9581aa4d83e2d07021131e15ac`。本批生产构建2次/全目录1次。C#真实源反例证明逐轴除法与倒数乘法可落入不同量化格，已精确修复Noise Normalized顺序及Circle二次Quantized，counter01失败保留；replay01旧Seek对象缓存与replay02浮点事件边界均属测试夹具错误，修复后未降低断言。Noise弱目标weight5仅保意图/提示，不扩自动跟冲；红灰标记仍为MP显示适配。SDK10.0.303已验，SDK11和实机未验。下一批CE109CompanyOfStone/CE110FlameOfDusk/CE111SharkAttack/CE112EternalWatch四完整模块24组件，连续实现后集中验证。AnAntidote自动Esuna/Ttur/Rhalgr默认余量/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口保留。未提交、推送、部署。

## 第三批：CE109 / CE110 / CE111 / CE112

四完整模块8/4/5/7实际组件，共24。核表见 `.tmp/crescent-ce-projections-batch/client-report01.json`：T1252↔CFC1018，DynamicEvent40/47/41/46，87源AID引用/86唯一行全部存在；视觉extra不重复附加到消费钟。CE109/110实际量化中心与R20圆，CE111保64边R19.5减矩形与自动Center(-117,-850.3371)，OpenWater计算中心独立固定(-117,-850)；CE112保(870.1,180)/32边R24.5。源场地静态导出、逐点谓词对照。

Company的四Rect AID为60×8，>=99每次排序、首钟+1d严格连续前缀，任意NPC普通Finish按caster首删。Crusher最多显示3、Count>1仅首Danger，第三Start计算R2显示/R3导航安全点；实际41819 Effect两次后停发特殊安全点。SpinningSiege CW/CCW±9°、1.7d六次，第四Start排序并取相邻中点，普通Finish位置/角度匹配推进；计数为4倍数时未匹配Finish也移动中点。Blast41826锁15码/结束+1d，只有41891 Effect清；AI使用R20及raw前5Rect，提示使用场地与可见Rect，零方向不显示移动线但保AI谓词。Dualfist首Effect用真实TargetPosition、后续用caster当前pos，复用已验exaflare发布；普通Finish不推进。完成先检查全部原骑士Destroyed及cached Mega Dead/Destroyed/null，再缓存Mega；源Manager同ID重绑Primary的公共合同复用。

Molt保第一/后续波float延迟、源位置逐轴匹配后搬动全部近邻、首机制与lazy husk原引用当前方向、恰两项钟交换及FIFO Finish。KB20/AI安全R18/Hint场地R20分开；41397普通Finish清。异常未匹配位置且目标有husk时，源加入Shape=null并在AI求值抛NullReference；MP保null原记录与消费顺序，发布明确诊断并暂停该形状输出，Finish可恢复，不猜形状、不吞成普通成功。

Shark的Tidal首/后目标位置预测8.7d/9.9d、普通Finish FIFO；OpenWater内外35/59项独立预建/计数，float间隔乘index再提升double、固定中心严格225平方分组、旋向按OrthoR与caster方向。仅显示cursor起前5、颜色粘性，Effect不删raw、恰35/59全清；41686清两表和计数。

Watch的中立/石/风球保原Actor、重复Status追加、无OID校验/去重/死亡清表。冷Created过滤NPC，单Actor按Created→Start→Status；Holy恰4中立用CastFinishAt(2.4d)，状态fallback用原Holy首钟+2.6d。Cone命中保源float长度/倒数乘法/点积，原点不命中；倒序消费与排序、首ID Finish、严格2.4d前缀及Danger粘性。Fast隐藏比较允许负差，不能加非负条件。

两击退以源布尔投影谓词直接适配几何；有限轮廓仅显示，Contains与Segment保原分类，避免采样丢补集。源约八万点、400线段密采样交叉反例及实际默认.5余量solver已验。普通实例共享参数化源差分及同DLL批次驱动；实际目标坐标事件、公共预览/线条、逆Seek/owner/回放隔离覆盖本批。安全点R2/R4绿色outline厚2及movement line为显示提示，未扩动作执行。实时Party仍0..23，高槽只离线合同。

续作批次20261202-CE4：CE109CompanyOfStone/CE110FlameOfDusk/CE111SharkAttack/CE112EternalWatch四完整源类型24组件完成原生离线验收。正式881 verified /332 pending /1 review，另45 excluded，1214目标不变。实际DLL发现379独立入口，包含Ttur未完成候选。客户端87引用/86唯一源AID已核；model06联合34PASS；replay03十二CE/58普通实例与各自定制事件流、真实solver和回放隔离通过。catalog01本批首次无筛选全目录2920行首PASS含汇总/exit0。build01为0错4既有Crucible警告/11.33秒；DLL SHA256 `db37964f8354f4b9e12d3dfc8fdc598aa5d8c352b46fa9b863d1b88042210296`；生产构建1次/全目录1次。修复Company默认完成冲突、冷免疫回补、球体冷NPC过滤/Created→Start→Status顺序、零向量Cone与99后排序/跨AID Finish。八万点投影谓词和400条线段采样反例、源实际场地、Molt映射/空形状诊断恢复、球原引用重复状态/2.6d路径/负差隐藏均已验。Molt异常源NullReference输入采用保原队列/诊断/不造几何的明确MP适配；安全点和KB线仅显示提示，不新增位移执行。model01–05与replay01/02失败证据保留；实际DLL夹具修复Vector3目标坐标空对象序列化及GetLines读取，未降低断言。下一批CE113/114/201/204/209五完整模块25组件已审源并核85唯一AID，CFC1093↔T1346，不借T1252。AnAntidote自动Esuna/Ttur/Rhalgr默认余量/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口保留；SDK11及实机未验；未提交、推送、部署。


## CE113 / CE114 / CE201 / CE204 / CE209 联合批次

五完整源类型分别8/6/5/4/2实际组件。CE113/114沿T1252-CFC1018，CE201/204/209沿T1346-CFC1093；85唯一源AID本机核表。CE113实际32边形从源arena导出；其余保各源圆或39.4方形。DynamicEvent仅为元数据，不造缺失输入门槛。

FireIce保三套个人列表、首轮状态生成、真实59状态槽与独立元素mask；普通41250/51 Finish清列表/计数并进入第二轮，保mask/activation；第二轮从第五次成功匹配charge Start才补陷阱。Hunt的固定(636,-54)与当前Arena.Center分开，严格225平方分类、原乘加/旋转顺序，41402/41403各清独立列表；Shockwave普通Finish不清延迟Raidwide钟。

Familiar的移动刃使用原Actor引用的本帧位置差；无输入tick归零。真实七种blade Effect退休，helper仅47531/47539保严格2秒寿命；死亡和复活均沿源OnActorDeath清retired/pending/墓碑，Destroyed换代另清。BladePatterns按actor/action无条件替换；非零GlobalSequence永久跨actor/action去重，与Validated的2秒三元组合同独立。Impact最多4可见、8秒窗且前2Risky；SpinningSweep显示用读条钟、AI用Now。

204/209独立过滤各自Effect AID，不能把共享Shape配置并集作为消费集合。Validated保.75匹配、1秒墓碑、2秒tuple去重、首到点Effect消费与strict activation+2过期；204危险窗.25d，209无限窗。204两段半圆间隔2.2d，普通Finish不消费；小怪4BBF priority1，其余0，保lazy敌人列表和Primary→adds绘图顺序。

三个Familiar Goal和209外环Goal逐点比较源布尔谓词及权重；宿主max-priority通过至多7个互斥组合保源权重相加。Goal轮廓采样只供轮廓，Contains保原谓词，不能采样替代求解。移动胶囊保原Normalized向量与raw SDF；有限轮廓为MP适配。实际manager单输入帧及默认.5余量solver验证胶囊脱险；Current分别验证早期外环偏好与临近判定先出危险线，弱目标不强制抢占紧急脱险。导航、显示和执行隔离分别沿批次驱动验证。

续作批次20261202-CE-next5：CE113/CE114/CE201/CE204/CE209五完整源类型25组件完成原生离线验收。正式886 verified /327 pending /1 review，另45 excluded，1214目标不变。实际DLL发现384独立入口，包含Ttur未完成候选。客户端85引用/85唯一AID已核；model06联合58场景；replay04十七CE/75普通实例与各自定制流通过，consumers01三公共反射消费者125行首PASS；catalog02最终无筛选2939行首PASS含汇总/exit0。build01为0错4既有Crucible警告/11.67秒，生产构建1次/全目录2次；DLL SHA256 `896e5b73a0e03c257599d5c3846bac46d0bc083d3ddbda2d9567562332b0279d`。catalog01在2088行首PASS后暴露旧Halone/Menphina/Thaliak反射少GlobalSequence参数，统一修测试后定向复验和最终全目录通过，未重建生产。独立审查修复死亡/复活双向清队列与模块Effect AID过滤，新增尸体事件后复活反例。FireIce三个人列表/真实slot59、Hunt双预测、原Actor移动向量/退休与helper严格2秒、永久GlobalSequence和短期tuple去重、Validated/Opposite时窗、源Goal权重和转宿主互斥组合均已差分。实际manager单输入帧验证移动胶囊；Seek尾无输入tick应归零。十字为单显示/双导航句柄；Current早期求解进入外环、紧急时先离开线危险，保默认.5余量。model01–05、replay01–03、catalog01失败证据保留，未放宽断言。下一批CE205/206/207三完整模块19组件已亲读与独立审查，74唯一AID客户端核表，须传递真实Effect Rotation并保Ruby历史/两段侧推与live emitter原引用合同，仍pending。AnAntidote自动Esuna/Ttur/Rhalgr默认余量/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口保留；实时Party仍0..23，高槽仅离线合同；SDK11及实机未验；未提交、推送、部署。


## CE205 / CE206 / CE207 位移与事件历史

三完整模块4/8/7实际组件，74唯一源AID已核，T1346/CFC1093、DynamicEvent54/56/61。Algol/Topaz/Kidnapper沿已验Validated合同，源未覆盖风险窗，全部未决波均Risky。原Actor位置、NPC冷输入、60状态槽和旧Party公共合同复用；本批补免疫区域筛选，slot59冷免疫与丢失/恢复已差分。

Algol用Effect RotationInt精确解码方向，保初始向/有效步长/三步危险及反向三步安全吸引偏好。严格超时与结束回到初向分别处理，旧录像缺方向撤销旋转预测并显示诊断，不猜Actor朝向。当前填充/下一轮廓/安全扇形及普通吸引线只提示，不扩原生位移执行。

Ruby保最多8批token历史、两次独立回扫（年轻空批能回扫旧非空批且不重验年龄）、PAT选格及EAnim双墙输入；严格15秒只删显示而不删历史。Lethal四边显示宽1/导航宽2，Algol与Wind专用边界显示与ActiveAOE分开。

Gemstone保BCA1先侧推15、BCA0再远离原点30，两钟分别+5.1d/+6d。低16位动作、高字节Effect独立清除、轴线上归右侧、原零向量、Destroyed只清aside均保源；组合AI半宽19.5，单aside半宽19。Circular专用前景仅首circle且不受免疫/形状过滤，连画两段；普通提示仍独立源投影并受免疫。MP线段代替源箭头为显示适配。六套Gemstone投影约14万点、600条密采样线段和三套Gust投影约6万点对照真实源类；有限外框只裁剪显示/几何域，源布尔谓词直接用于导航分类，不以轮廓采样代替求解。

Kidnapper保lazy原Actor列表、移动当前位置、死亡/复活以及BloomClocks跨ID重用；Gust24码，AI落点R22/提示R23/目标反向20.5码R2 weight5各自分开，MT中心提示保源。默认.5余量真实solver及三项实际DLL流覆盖生产显示、导航、反向Seek重建、owner释放和回放执行隔离；不执行源仅显示位移，不新增治疗或停手策略。

续作批次20261202-CE205–207：三完整源类型19实际组件完成原生离线验收，正式889 verified /324 pending /1 review，另45 excluded，1214目标不变。387独立脚本入口含Ttur未完成候选，类型数与入口数分开。CE205–207三完整模块19组件；74唯一源AID核表/T1346-CFC1093；model10五事件/历史/免疫场景通过，model11高字节回调及投影几何独立源谓词对照通过；build02为0错4既有警告，实际DLL三项专项与入口发现/区域接管/Seek/owner/执行隔离通过；Effect原方向、Ruby双回扫/8batch/严格15s、两段侧推与首圆显示、live emitter原引用及ID时钟已验；默认.5余量Gust真实solver；源显示位移仅画线，缺Effect方向撤销预测并诊断；生产构建2次/全目录0次；SDK10.0.303已验，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md。DLL SHA256 `8ac3bb82096ea1ee22ec642d1df60817221e32f5849ba208b87fb02004469fff`。日志与依赖指纹见`.tmp/ce205-207-20261202/source-manifest.json`。model01–10失败及实际DLL失败日志保留，replay01已通过CE206/207，replay02仅复验CE205并exit0；修复免疫区域筛选漏接、轴线平局方向、Validated无限风险窗、边界旋转与Ruby提示重复；测试时间倒退和原生Actor.Cast初始化错误已修。现有AnAntidote/Ttur/Rhalgr/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口不由本批关闭；未提交、推送、部署。


## CE208 / CE210 吐息、成长圈与位移路线

Hydra 5组件、Mage 6组件按真实源激活完整接入。Hydra普通Validated风险窗1.25d、CrimsonRay前向4×70；演示最多6步，visual Effect按原Primary当前朝向分类，不去重并重锚首钟+1.03d/间隔2.06d；真实短读条修正首同AID或首项并排序，Effect按同AID及到点+.75d否则首删。helper销毁/Finish不删预测，严格activation+1d超时。池保永久非零全局sequence、caster原点、≤.75匹配、spill重置CreatedAt且只延后expiry，tick恢复仅场内helper、已有池不限该门槛且tick可缩短expiry；初10.5d、tick1.25d、严格超时。显示半径min(7.5,2.5+age*.55)，不加下限。Gaze锁施法者位置且源钟finish-.75f，和执行门面自身lead分开。

Mage普通Validated风险窗.5d，DarkDealing复用可延迟单体伤害提示。MadeMagic逐真实60槽输入，Gain限helper/R30/extra1..7；Update按首SID槽冷恢复且不限制R30，invalid Extra不删仍存在的SID。锁点/同extra不刷新；显示当前extra×2.5且Risky=false，导航独立最终R17.5。任一新extra7重设共享钟，严格>2d全波清空并finished锁住；任意1909 Loss重开，death/destroy只删原ID。BCEC永久非零sequence先记再查pending，pulse仅更新+.58d。

Hellward只接受原Primary、Action低16位BCD7（含EventSeen），按p/OrthoL(p)/-OrthoL(p)/-p三段前向宽10矩形，首finish+2.2d/间隔2.2d；只显示首个[activation-2,activation+.5]，严格phase超时清表。BCD8按本轮sequence弹首lane，空后仍可续phase+.9d。Finish/death不删lane。边界Active24.5–30与显示24–25红带/R25粗3轮廓独立。

模块中心目标是精确`5*(1-Clamp(distance/20,0,1))`连续软评分。新增不可变IGoalPriorityGeometry合同并在RasterizedMap逐格保留真实正分数（含<1）；与固定目标max仲裁，禁止豁免危险余量，普通目标原行为保留。逐格与独立真实AIHints.GoalProximity精确比较，覆盖余量、fraction、max；定向普通目标margin/axis回归通过。影响界定为评分合同与Mage消费者，按AGENTS§4.3未触发全目录。实际DLL断言距中心10码=2.5分，并从18码位置真实求解回中心2码内；成长圈真实求解避开最终覆盖。显示/规划和执行隔离分别检验，不扩大原生执行。

续作批次20261202-CE208/210：两完整源类型11实际组件完成定向原生离线验收；正式891 verified /322 pending /1 review，另45 excluded，1214目标不变；389独立入口含Ttur未完成候选，类型数与入口数分开。CE208/210两完整模块11组件，T1346-CFC1093/DynamicEvent62/63客户端核表；Hydra六步演示/真实修正/重复visual、永久sequence池/严格expiry、Gaze提前钟，Mage60槽成长圈/共享hold/冷恢复、原Primary低16位路线/命中FIFO/连续中心评分逐事件源差分通过；连续评分逐格真实源float/小于1分/max仲裁/危险余量及既有普通目标合同通过；实际DLL两专项含全部31Validated AID、成长最终R17.5真实solver/连续目标真实落点、入口发现/区域接管/反向Seek/owner/回放执行隔离；build01零错4既有警告，生产构建1次/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md。DLL SHA256 `be949c3daad4bfd8d834ab252349a4778f8c2019b9a1f5ac50b4e1900ccc4f96`。证据见`.tmp/ce208-210-20261202/source-manifest.json`。model03/04/05/07通过项复用，model09四项exit0；失败日志保留，replay02末项十字按两矩形发布而夹具误计单区域，修夹具后replay03仅复验Mage，exit0。既有未验缺口不由本批关闭，未提交、推送、部署。


## CE215 四颚斧花——提蔛

六个实际激活组件完整迁移。8普通AID沿Validated无限风险窗，CentralWhip为前后各26/宽10。SideLashes两AID按caster.Rotation±90°侧移5并锁点锁向，忽略cast.Rotation；同Action/Actor替换且不排序，不因Finish、死亡或销毁清理，匹配Effect删同键、严格activation+2d超时。

VenomSpread首钟用CastFinishAt(spell,(float)2.45d)，后续钟用Now+1.07d；Start重锁原点并重置Pulse0。B871无sequence去重，重复包照推进；缺记录冷建Pulse1/R7.5，Pulse8删除，之后新包可再恢复；不因Finish/death/destroy清除，严格activation+2d超时。显示当前R5+2.5×Pulse，导航额外R22.5且activation按剩余步数×1.07d，Pulse7不重复补最终圈。真实solver从毒圈内规划至最终覆盖之外并留在24.5内沿以内。

VenomPuddles按原Actor懒列表发布实时R2，忽略出生(0,0)、死亡/销毁及R30外对象；源AI为TemporaryObstacles，生产也登记本地Obstacle，不伪装成危险窗。匹配源“GTFO from voidzone!”提示。VenomBoundary永久24.5–30，arena仍R30；PoisonRain仅visual B87F，克隆4BCC独立绘制。源差分覆盖原形状/窗口/提示/伤害，实际DLL覆盖全部8Validated、侧鞭真实Effect、未来最终覆盖求解、池移入/移出和反向Seek。模型首编译元组缺Pulse已修；通过项复用，按§4.3未跑全目录。

续作批次20261202-CE215：完整源类型6组件完成定向原生离线验收；正式892 verified /321 pending /1 review，另45 excluded，1214目标不变，390独立入口含Ttur未完成候选。CE215完整6组件，T1346/CFC1093/DE49客户端核表；8Validated AID/无限风险窗/前后26矩形、SideLashes施法者实时向锁点/替换/Finish死亡保留/严格超时、Venom无sequence去重/冷Pulse1/首float延迟/未来最终R22.5、实时池R30筛选与TemporaryObstacle源差分通过；实际DLL入口/显示/导航/最终毒圈真实solver/脉冲事件/池移动/Seek/owner/执行隔离通过；build01零错4既有警告，生产构建1次/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md。DLL SHA256 `508d9881db1f0fb2102d37c266ca03808f54d2289bfc5b4a0c387093541b04b9`。证据见`.tmp/ce215-20261202/source-manifest.json`。model02普通/侧鞭通过项复用，池误接普通危险由model02差分捕获后改为临时障碍，model03仅复验毒液及池并exit0；replay01 exit0。未提交、推送、部署；已有缺口保留。


## CE211 魔女复制体——卡洛菲斯提莉二重身

完整7组件接入。CalofisteriAOEs六AID沿Validated无限风险窗；DualCuts两AID仅首未决波Risky，其他波保AOE色，至少两波时添加相对首刀原点/方向的投影带[-3,-1]，精确0.75分。连续目标中心heuristic也使用真实评分，不抬成整数1，危险余量不让步。源逐点目标评分及实际DLL从首刀危险侧求解到带内均通过；本次公共改动仅scored目标启发值，Mage逐格评分/危险余量合同定向复验通过。

DashingCuts保真实起终点长度，不使用packet rotation；长读条跨>.75d开启新路线、两标记分别+7d/+14d，标记队列Actor0，真实短读条按位置/方向/时钟接替；同Action/Actor匹配Finish、.5d事件提前容差、1d墓碑、2d非零(sequence/action/actor)去重和严格activation+2d超时。标记合法性、Prune前后顺序、16d路线钟及销毁后的匿名预测保原语义。独立真实源私有队列Action/Actor逐项比较，加实际DLL标记→真实短读条→Effect全流。

Garrote按ID集合；weave Effect用真实Targets.Count判断（即使MainTarget=0仍可急攻，Targets空且MainTarget非零也要撤销），不按sequence去重；Garrote Start非EffectSeen兜底，Finish/Cancel/death/destroy清除。Hair低优先级-1，binding急攻3/平时-1。捕获层已有数组，只为本组件将Count追加到Bozja现有Effect通道；其他消费者默认0且不读新字段。三个既有实际DLL反射调用同步补第七参数0，未改其机制行为。

MaliciousWeave原点cast.Location、60码TowardsOrigin/R6，重复Start追加，无EffectSeen过滤、无TTL；任意Action的Finish只删首同Actor项。HairShears锁caster原点/cast朝向/cross60半宽2、finish+1.1d，重复Start替换且排序，Death/Finish不删、Destroyed删、严格activation+1d超时；B9EF永久非零sequence去重，按origin≤.5/方向≤2°匹配，效果方向沿原ushort精确解码，缺字段保预测并诊断，超时撤诊断。两类吸引仅绘制投影与越界提示，无导航禁区/执行。60槽冷免疫准入已加CE211，共用原事件缓存及严格过期合同。

续作批次20261202-CE211：完整源类型7组件完成定向原生离线验收；正式893 verified /320 pending /1 review，另45 excluded，1214目标不变，391独立入口含Ttur未完成候选。CE211完整7组件，T1346/CFC1093/DE50客户端核表；6Validated/2双斩AID、首刀Risky与.75精确软目标、Dashing动态长度/2标记预测/真实短读条晋升/墓碑/严格超时独立源差分通过；真实Targets.Count（非MainTarget）急攻列表、吸引重复/任意Finish/免疫缓存/Death与Destroyed/Effect方向差分通过；实际DLL全普通AID、真实双斩solver预站位/目标数/动态预测晋升/缺方向诊断/Seek/owner/回放执行隔离通过；补齐两类pull源NumCasts：Weave重复效果计数、Shears永久sequence去重及未匹配效果计数；生产构建2次零错4既有警告/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md。DLL SHA256 `4ab1e754f13039a4dc88217f23f78b2ac449f112b4b9e9090c8b1a62e86ac087`。证据见`.tmp/ce211-20261202/source-manifest.json`。model01/02/04均exit0；model03新增断言误用BossComponent.NumCasts编译失败，转为真实GenericKnockback后model04 exit0；replay01夹具Contains常量未写UL导致编译失败，修正后replay02 exit0，补计数后replay03 exit0。旧录像无B9EF效果方向时保留锁点预测至超时并诊断，不猜caster当前向。已有缺口保留；未提交、推送、部署。


## CE212 暗红尸骸——赤龙

完整8组件原生持有。6个普通AID复用已验Validated合同，所有风险窗无限；场地为中心(-688,150)半宽20的方形，四条永久边界长40、半宽0.75，中心沿法线19.25。MortalStorm/HowlingDarkness仅稳定Boss visual两AID预告团伤。

CauterizedNecrohaze锁定BC89的caster原点与cast方向、CastFinishAt(extra=1d)，以live气体位置检查40长/11全宽lane，显示live gas原点/朝向的30长/10全宽矩形；BC8B把原Actor ID记入resolved且重复也计数，严格activation+1d才整体释放，无Finish/death额外清理。ZombieGas按真实存活Actor提供R5临时障碍，预览保Actor朝向。MovingNecrohaze对BC8C/BC8D以真实Actor当前位置输出R5.5、当前钟，0.9d严格超时，非零(sequence,action,actor)永久去重、零不去重；BC94只清活动集合，death/destroy删活动项，不清去重历史。

MagicBarrierDirectionalParry生产独立持有1125/680状态及证据；1125只作用OID4C48，gain先四面未知并重置证据，lose/death/destroy清理，保680零值字典合同。完整Native包专用通道在既有NativeNpc门控之外，仍受Active与模块限定，精确仅Spell及Player0x104/Pet0x202/Chocobo0x203/Buddy0x209；按Targets逐项读取对应八槽RawEffects，同钟忽略、按每屏障(source,sequence)非零去重。Damage/Blocked/Parried正值且非AtSource/非0x10 immunity判安全面，扩展值含Param3；否则以Invulnerable/PartialInvulnerable累计三面推剩余。源当前位置、屏障当前位置/朝向确定侧向，使用原阈值，不用MainTarget、packet朝向或数量猜测。

未知四面仅保priority-2和显示弧线，不向AI生成四cone；已知面发三个R100半角45°禁区及安全侧8码处R4权重20目标，priority按当前视角侧向逐帧评估。存活屏障令Boss priority-2，未扩大为全停手。原目标排序、物理执行门控与回放隔离仍由既有门面控制。CE212的Goal和Obstacle不参与ForbiddenZones排序，避免同钟不稳定排序被目标条目扰动。

录制只对区域1346、当前OID4C48实际Targets命中的完整原生Spell包保留玩家/召唤物来源，保整包与原目标下标；其余原过滤保留。实时优先查当前对象表，注入录制测试无对象表时用其完整捕获帧。实际Recorder/Reader验证玩家和宠物完整证据保留、MainTarget伪匹配及旧无raw包仍过滤。旧录像中过滤掉的包不可恢复，缺ActionType/RawEffects不推安全面；ARR/实机包可见性与SDK11未验。

续作批次20261202-CE212：完整源类型8组件完成定向原生离线验收；正式894 verified /319 pending /1 review，另45 excluded，1214目标不变，392独立入口含Ttur未完成候选。CE212完整8组件，T1346/CFC1093/DE53客户端核表；6Validated AID/四边界/两团伤、Cauterize锁lane与live气体/重复计数、ZombieGas障碍、Moving0.9d严格寿命/永久sequence源差分；屏障1125/680真实60槽、同钟/正扩展伤害/AtSource与免疫/三面推余/四类来源/死亡销毁源差分；实际DLL完整玩家效果路由/未知不封场/已知三cone+R4权20目标/真实solver/Seek-owner-执行隔离及限定屏障录制读回通过；生产构建1次零错4既有警告，全目录0次，SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md。DLL SHA256 `eb6a35d69499759783baa0a3711d22f54e55d0af0da18c992fed028709c1bb22`。证据见`.tmp/ce212-20261202/source-manifest.json`。定向失败与修复完整保留：model01 lane夹具原点、model02 ZombieGas朝向实差、model03 source.Enemies夹具索引、model04 goal参与禁区排序实差、model05销毁后夹具空目标；分别修复后model03保毒气PASS、model06两项exit0，普通项复用model01已通过分支。既有缺口保持；未提交、推送、部署。


## CE213 残暴的母蜘蛛——新月阿剌克涅

8组件由原生脚本持有。中心(170,-136)、R25场地；LethalBoundary始终输出19.5–30禁区，背景独立绘制同环与R25厚3围栏，不重复预览。Conformity两AID为R50全角45°、无限风险窗；Bedrock三形状R10/10–20/20–30，最多显示6，按完整Pending首项activation+0.25d分风险。两团伤只保源施法预告，女儿OID4DFB优先级1。

ArachnidWeb保原Actor引用；1A4/198连线按无向端点先删后追加，Untether不按ID筛选，Destroy删端点及seen源，Death只隐藏绘制。Funnel有序链只由C4C1/C4C2真实MainTarget维护，与tether无关；链ID跨轮保留，Start筛live，空链fallback按ID。锁Boss起点/首段时钟；0.5s采样、位移平方4/25/100/225离散重估，候选固定8点、占点与角度防抖，R25近环或0.3s停稳接管，实际落点不再随Actor移动。源Start未清nextCheckSq的前轮前缀按原样保留。

2s显示延迟且至少一段非Snapshot；从settled最多迭代3项，零长段仍消耗窗口额度；首段Danger、后段AOE，全部Risky。Finish仅实际接管首段，C4C3/C4C4/C5F8分别按源更新started/settled，不sequence去重、不按激活过去或虚构TTL删段。Death不取消路径，Destroy命中order取消。稳定几何复用显示对象，避免无新输入时每帧生成新句柄。

模型复用实际源组件及真实导航SDF比较，覆盖普通/风险分组、两轮链/fallback、采样/停稳/实际、重复效果与无脉冲兜底、长时间无输入、零长占位、EffectSeen、priority、连线原Actor。旧Feed不携带EventHappened的分支直接对两侧组件提供同一完整输入。实际DLL覆盖5个Validated AID、独立背景与禁区、真实MainTarget三段、tether持久快照、女儿优先级、真实solver、逆Seek与owner清理和回放执行隔离。未跑全目录，未验证SDK11、实机及ARR现场。

续作批次20261202-CE213：完整源类型8组件完成定向原生离线验收；正式895 verified /318 pending /1 review，另45 excluded，1214目标不变，393独立入口含Ttur未完成候选。CE213完整8组件，T1346/CFC1093/DE55客户端核表；Conformity及六显示Bedrock0.25d风险窗、永久19.5-30边界/独立R25围栏、两团伤和女儿priority1源差分；原Actor连线/反向替换/任意Untether/死亡隐藏销毁删除；真实MainTarget效果链、fallback排序、离散吸附/停稳/实际接管、跨轮保留阈值、三段滚窗/重复事件/零长占位/无TTL源差分；实际DLL五AID与三矩形/连线/目标/真实solver/Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `75f9d07122c5128e75da08544968dace9eb6255e7b0c18ee876d28a880bcdde5`。证据`.tmp/ce213-20261202/source-manifest.json`。model01三项exit0；model02识别旧Feed丢EffectSeen的夹具不等输入，改双侧直接喂该字段后model03单项exit0；稳定显示对象缓存补齐后model04只复验路径两项exit0，model05补发布身份和尾部cap源差分单项exit0。build01/02均exit0零错4既有警告；replay01发现夹具后续快照清空tether，补完整持久输入后replay02通过。既有缺口保持；未提交、推送、部署。


## CE214 禁书化形——古术魔典

中心(659,659)、R24圆；8组件全部由原生状态持有。Basic的Blot R15/QuadRule十字25×半宽5为location，SummonPages R4与FireII R60全角45为actor锁点；显示按首activation+2.25d分风险。自定义AI必须读取原始pending风险：源ActiveAOEs修改的是值类型副本，并未回写pending。Blot以1s分组阈值、曾满三组标记、首组activation前隐藏第三组；到期行不发，第二行activation提前到Now。无Finish/Effect而首行仍在pending时恢复第三行；非Blot远期项仍发禁区。Thunder矩形50×5风险截止为自身/Basic最早activation+.25d。

Cover第一面Start锁点锁cast朝向；早Finish也清首面并以当前caster位置、旧cast方向+π、Now+4.2d预测第二面；death不删、destroy删，严格activation+1d后过期。Horizontal依据location方向按π/2四舍五入，activation差>.5d整批替换、同波helper全部保留；Finish/Effect仅删到窗口项，全局sequence永久去重，death/destroy清caster，严格activation+2d过期。

Knowledge保18个AID到7种kind映射，包括Level5宽窄共kind、首shape保留；同kind/activation差<=.25d/方向差<=1°聚合caster集合。Finish、效果、death/destroy按caster移除，最后caster清sector；效果全局sequence永久去重。几何固定场地中心、R25及cast方向。知见等级来自当前角色ReplayActorState.ForayLevel，状态1396–139A按真实60槽读取并按1–5优先级加算。缺等级、<=0或缺加算时全危险并给unavailable提示；不可整除3/4/5或非质数才对对应扇区安全，以源代码为准。

逐Actor采集经有效Character.GetForayInfo()->Level，返回null时保持nullable未知，0仍由消费者判未知；不使用职业等级。匹配编译引用FFCS DLL 7.57.0.9681相关签名及字段元数据已核，源码API与BMR WorldStateGameSync用法复核；不据此声称远端角色/ARR实机非零读取已验。ReplayActorState的record相等性原已包含标量，新增字段自动参与SameAs/Delta；实际Recorder/Writer/Reader验证null→20→22→null各次增量，缺字段旧录像保持unknown，不改录像版本。

UnboundInk是R9避圈；BookDrop每Start均进入全显示/未满波列表，满5随机固定选1加入真正塔，R3/min1/max2。所有书safe前景，只有selected参与塔hint/AI/伤害及背景；Finish按caster清三列表，严格activation+2d过期，不增加death清塔行为。Marginalia只用Boss B8E0稳定团伤，保Boss/Pages8/16/64/512敌人顺序。

模型差分覆盖普通几何、三行分组/缺结算窗口、远期非Blot、Thunder竞争、早Finish与换批/旧效果、全部知见AID及60槽状态/unknown/caster别名、同seed五书选择与1/2/3人占塔。实际DLL验证入口发现、独占原生区域、显示/禁区、Cover接续、知见增量与unknown、全书轮廓/单选塔真实solver、逆Seek/owner/执行隔离；无全目录运行。实机、ARR等级、SDK11以及独立外部入口源编译未验。

续作批次20261202-CE214：完整源类型8组件定向原生离线验收；正式896 verified /317 pending /1 review，另45 excluded，1214目标不变，394独立入口含Ttur未完成候选。CE214完整8组件，T1346/CFC1093/DE52客户端核表；Basic显示2.25d风险与原始pending自定义AI分离、三行Blot恢复/第二行提前，Thunder竞争首时钟；Cover早Finish锁向接续/严格过期，Horizontal批次替换/永久sequence；18知见AID、真实等级/60槽加算/未知全危险/别名caster聚合源差分；五书一选随机塔、全书safe轮廓/选塔AI独立；逐角色GetForayInfo.Level采集/nullable增量录制与读取、实际DLL显示导航/真实solver/Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303；SDK11、实机与ARR等级有效性未验。DLL SHA256 `4ef38cceeb520034f39239df634c47c2d4670c281aa7146a87a38549349b773a`。证据`.tmp/ce214-20261202/source-manifest.json`。model01四项exit0；独立核验发现原始pending与显示Risky混用，model02在t5.5复现source2/native1，修复后model03只复验Basic与新增缺事件窗口两项exit0。build01/02均exit0；replay01/02十字导航拆两区的夹具预期错误，按真实几何修正后replay03通过。既有缺口保持，未提交、推送、部署。


## CE203 诅咒的继承者——惨白魔人

中心(807,-562)、R20圆，Boss4D8F/Pallkeeper4D90。ElectricBoundary、ChainSchedule、ChainSafeGuide、AppallingAOEs、DeathRouletteGrid、GreatWhirlwind六组件按源顺序独立持有原生状态。永久电边donut19.5–25；GreatWhirlwind只取C286团伤，不以C512辅助体虚构预告。

Schedule的0xE更新keeper位置与Order但不去重order；Appalling自己的instructionSources去重且最多4项。EObj1EC02A按guideID+4寻找keeper，低16位20/40为circle、02/08为cone。CF在Schedule筛keeper并交换位置，即使不能交换也置SwapDone；Guide对任意source CF退出Preparing。forward任一kind已知即可Ready，reverse需SwapDone。

普通AOE保持self当前Actor位置/朝向跟随及location锁点；显示风险与自定义AI分离，未来Hammer/Breath/LargeCircle依然进入禁区。指令C26D/E分别finish+6.3d/+12.7d，slot相隔4.5d；首次实际cast校准全部slot并替换最早predicted slot，保Key/Slot代际。reverse换位前隐藏，换位后冻结follow，cone朝中心。仅current且resolved>=3才危险，前三次指令不发AI。C278/279/27A按真实packet方向更新caster预测位置；效果永久sequence去重，精确action/caster优先，无匹配指令消耗最早slot，第四次保底。Finish须EffectSeen且非instruction才清，Destroy清、Death保留，严格activation+2d过期。

Guide严格采用源实现的prepR4/weight20、guideR1/weight30、距离18、circle±115°/cone±45°。两候选检查当前与下一danger：唯一安全可返回；双安全按下一cardinal择近，下一未知不猜。前三次effect可产生旧spot R1.5、Now+.5d kick，新轮不清旧kick；读条中断或离点>2立即撤销，时钟严格小于截止才发。circle目标额外发R30禁区，保持目标与禁止区域独立。

Roulette中心R5.5、内扇4.5–12.5/全角124、外扇11.5–20.5/全角139；保源半角浮点计算顺序。Arm记录boss+37..40且OID233C四helper初始方向，缺helper仅中心；双guide存在时用方向，否则需baseline恰4且四helper方向全部变化>1°才发全grid。C27C..C27E非零sequence去重，5次整体清理；strict activation+1d后清，Clear保seen而新Arm清seen。

冷激活按每个组件逐Actor重放cast与现有tether，避免热Start一次性重置先前组件历史；完整4E及3E+CF两类冷输入与源差分通过。模型另覆盖普通/未来Hammer、顺逆链/EAnim/换位/四结算/guide与kick、轮盘baseline/freshness/五sequence/过期。实际DLL覆盖入口发现/原生接管、7种custom普通AOE与location/self差异、prep前景、换位后guide真实solver、五格轮盘真实solver、逆Seek/owner/执行隔离。仅定向运行，全目录0次；实机、SDK11、独立外部入口源编译未验。

续作批次20261202-CE203：完整源类型6组件定向原生离线验收；正式897 verified /316 pending /1 review，另45 excluded，1214目标不变，395独立入口含Ttur未完成候选。CE203完整6组件，T1346/CFC1093/DE59客户端核表；Schedule重复E/CF换位、Appalling锁代际跟随/四次指令/原始AI、Guide双候选择与读条kick、Roulette朝向baseline/freshness/五sequence、逐组件冷cast+tether重放源差分；实际DLL显示/导航分离、prep前景/guide真实solver、轮盘真实solver、Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303；SDK11及实机未验。DLL SHA256 `a21bcc4bae6b1e9df2b44391539081533c43831a78bd77899b6ef23c09db7797`。证据`.tmp/ce203-20261202/source-manifest.json`。model01复现指令activation差1tick，合并Activation后修复；model02普通通过，chain目标误纳禁区的比较夹具已修并独立比较Goal；model03链通过而roulette半角运算顺序造成SDF差，按源顺序修正后model04单项exit0；独立核验发现冷激活tether遗漏，逐组件重放修复后model05链与cold两项exit0，含读条kick提前撤销。普通复用model02、轮盘复用model04通过证据。build01与replay01均exit0。既有缺口保持，未提交、推送、部署。


## CE202 魔法军团——小小法师

中心(152,716)、R20圆，Primary4C6D，11组件顺序ElectricBoundary/TinyThunderIII/TinyQuake/DiminutiveDualcast/TinyMeteor/Comet/HolyGrowable/FlareGrowable/OrbPairTimeline/FlareCombo/HolyCombo。电边导航原始donut18–25；显示单独19–20 band与R20/3px fence，保持显示与导航独立。团伤只取48329；不从未知彗星/大球倒计时虚构危险预测。

Quake三形状复用Validated，底层不截pending，仅显示2、风险1；Dualcast保7个预览、首钟+2.5d风险，risky Fire R14从Now发禁区，全部可见形状参与圈外weight5目标。Meteor locationR6、.8d窗。已验Validated的匹配/墓碑/短去重合同复用，具体参数、Finish/Effect和缺事件过期由本批源差分覆盖。

两种Growable各持原Actor引用、独立mages/方向/direct/predicted/时钟。构造先预载全部活学徒，再逐Actor重放Created/Cast/Death/Tether，保超过四人时清表的源fallback；Reset清后Update可按源恢复现有活Actor。orb出生锁start，15.5d钟；角累计严格超过±.05后锁方向，四学徒按north顺时针排序和ID打破平局，以逐轴.5位置匹配起点，选择相邻学徒。新orb不清旧direct，预测条件暂失不清旧predicted。权威helper48311/48312的cast即使无重建历史也给锁点/锁钟；Flare效果每次续0.9d残留，Holy效果立即清；起始Actor死亡/销毁也设0.9d，Update先Recover再检查到期。

Comet仅4C74登记，422无向link去重，优先source是comet再查target，Untether重新查归属；死亡/销毁移除link并减少另一端comet计数。最大计数>0时全部并列绿R2/红R60前景与攻击提示；实际PotentialTargets内候选才强制选最近并列目标，不沿用当前目标粘性。保创建时对象索引和当前enemy/targetable/dead过滤；旧录像缺这些候选证据时不凭空强制选敌。热首次Actor输入按Created→Tether→Death→Cast；冷激活按Created→Cast→Death→Tether，已以真实反例区分两者。

Pair只接受相同4C70/4C72两端的415，锁中点/距离，无向去重。本次Update内pending按distance/key.First排，以entries.Count起算Now+10+3*i；跨Update不重排已发布项，即使事件钟相同。最近匹配cast仅校准一项，逐轴1.5；效果按actorID或位置可消费全部匹配项，非零sequence永久去重，Flare保.9d且死亡不清已retained，Holy立即删。死亡不删尚未Build的pending；AllForOne清整波及seen；strict activation+10d或>=ClearAt过期。

FlareCombo显示全部retained及混合Upcoming(2)中的flare，风险截止最早混合activation+1d。HolyCombo扫描混合Upcoming(4)，首个严格晚于Now-.5d的holy，否则回退首个stale；AI仅<=4s时发15y击退的R19落点约束，同时排除严格晚于该holy的未来flare R18。HolyGrowable同4s门控，连续评分精确dist<19 ? 10-dist*.5 : 0；沿用IGoalPriorityGeometry，无整数抬分。新增投影圆约束复用现有击退几何及求根合同，原消费者空圆分支语义不变；本批逐点源谓词/生产Contains及安全端点间危险段均验。

八个针对性模型场景的最终通过项按依赖复用，无整库重跑。实际DLL覆盖普通六AID、边界显示/导航、权威holy的真实solver与连续目标、Flare残留、独立事件更新与同帧连线两种混合输入、comet实际选敌/前景、入口发现/接管、逆Seek/owner/回放执行隔离。SDK11、实机及独立外部入口源编译未验，生产入口已编译发现。

续作批次20261202-CE202：完整源类型11组件定向原生离线验收；正式898 verified /315 pending /1 review，另45 excluded，1214目标不变，396独立入口含Ttur未完成候选。CE202完整11组件，T1346/CFC1093/DE60客户端核表；Quake2/1、Dualcast7/2.5d全预览目标与Fire即时禁区、Meteor.8d复用Validated合同；grow双向累计/原Actor/direct回退/0.9d残留、Comet无向连线/原索引候选/最近强制目标；混合pair批次按长度排序/跨更新保已发布序列、Holy四项freshness与4s门控/后续Flare投影/连续真实评分；冷Created-Cast-Death-Tether与热Created-Tether-Death-Cast源差分、投影圆精确membership与安全端点间危险段；实际DLL显示导航/holy真实solver/混合两帧边界/Comet选敌/Seek-owner-执行隔离通过；全目录0次，SDK10.0.303；SDK11及实机未验。DLL SHA256 `487ca5a44ff35ec7a52cd6fc81ca76045ef2ac9a8c69d1ecaef8c9359ad952ef`。证据`.tmp/ce202-20261202/source-manifest.json`。model01编译定位不可访问AlmostEqual，改为源逐轴比较；model02普通通过、grow重复hint失败，撤重复输出后model03三项exit0。独立核验补冷死亡/五学徒预载与候选过滤，model04双方向grow/cold/投影三项exit0，model05对候选oracle恢复真实index/enemy后comet/cold两项exit0。model06真实复现hot-dead连线错误提示，修正CE202热创建顺序后model07混合/cold/hot三项exit0。model08独立源证明同钟四个独立更新保8,6,4,2序列，exit0。八个场景复用各最终通过证据。build01零错四既有警告/exit0；replay01/02夹具误把独立事件更新当同帧，诊断8,6,4,2，按源独立帧证据修夹具并新增真正同帧2,4,6,8流，replay03/04定位comet夹具在下一快照清掉连线；改为一致的422快照并补真实Untether清理检查，replay05 exit0，生产未因此重建。既有缺口保持，未提交、推送、部署。
