# Criterion 杂兵原生迁移

本规格覆盖 C010N/STrash1、C010N/STrash2、C020N/STrash2 六个完整源类型，以及下述阿罗阿罗四类型。生产由 MP 的 BozjaEncounter 原生状态与脚本门面输出；BMR 仅作为源码和测试 oracle。

## 生命周期与显示

保留源包 OID 的顺序，任一包成员 InCombat 即拉怪，不要求 primary 可选中或入战。结束仅看整个包 Dead/Destroyed，HP0不代替死亡；C010STrash2 的源异常包为 NArmor 3AD8/SArmor 3AE1，不含 primary SDullahan 3AE0，故其单独入战不拉怪，包死时活 primary 不阻止结束。

加载后、拉怪前显示包内活且可选中的敌人与场地，导航仍需 Active。敌人显示按源边界夹取，复杂场地复用 AllianceArenaGeometry.MarkerPoint，六根山矩形使用源逐轴夹取。C010复杂多边形含孔洞，生成完整 resolved contours/triangles，不用外接矩形取代。grid和每个原顶点相邻float验证保持源边界包含语义；不修改公共几何实现。

## 标准组件与天狗

每难度 C010Trash1 按源激活14组件，C010Trash2激活6组件，C020Trash2激活8组件。普通/零式逐AID、形状、角度计算次序、hint与预测按目录源差分。HellsNebula/KingsWill仅CastHint，全局hint仅输出一次，不产生伤害预测；Huton仍是SingleTargetCast，自目标时取caster当前TargetId，不因“加速buff”文案删掉源预测。Instant/Finish及取消使用现有标准合同。

BladeOfTheTengu接受两难度共六visual，第二刀180/+90/-90度；每次追加两项，锁原spell落点/朝向，激活Finish+.1d/1.9d。全部项同时显示、全部Risky并参与导航，不按时间排序、截断或新增TTL。visual Finish、原Actor死亡与销毁均不消费；任一合法NPC的34399/34417 Effect消费全队列首项，不按施法者、不去重sequence。冷激活从现存cast恢复两刀；逆Seek重建由宿主负责。源Cone50半角45度仍带TODO，离线按源验证，未宣称实机确认。

## 验证与边界

模型14个场景按最终通过项组合复用证据：model03标准分支、model04双Blade和余下分支、model06六场地/生命周期/标记夹取分支。客户端核65唯一AID，无非零ExtraCastTime。六个实际DLL入口检查默认启用、区域发现、通用接管、普通AOE显示/导航/边界、CastHint和Huton提示预测、Blade跨caster重复sequence及逆Seek、拉怪前显示无导航、停止owner清理和回放执行隔离。

本批未运行全目录；SDK10.0.303构建成功，SDK11、实机和独立外部源码入口编译未验。既有共享合同证据复用，不以清单审计代替机制验证。

续作批次20261202-CriterionTrash：六源类型完整定向离线验收，正式904 verified /309 pending /1 review，另45 excluded，1214目标不变，402独立入口含Ttur未完成候选。Criterion杂兵六源类型完整14/6/8组件，65唯一AID与CFC878/879/946/947、T1075/1076/1155/1156客户端核表；逐事件源差分覆盖形状原始SDF/锁点/提示/伤害、真实包pull与AllDeadOrDestroyed、零式异常包排除主怪；复杂场地grid及顶点相邻float与敌人边界夹取、Blade冷激活/混难度六visual/Finish死亡销毁保队列/无TTL/跨caster重复sequence FIFO；实际DLL六入口默认启用/发现/接管、显示导航/拉怪前仅显示、CastHint与Huton预测、逆Seek-owner回放隔离通过；全目录0次，SDK10.0.303；源Blade45度仍TODO实机确认，SDK11及实机未验。DLL SHA256 `a74b957444caa6d761d8a6cf77cb4dcf3844b8191bddfd610cc51d4cf4e1b8a3`；证据`.tmp/criterion-trash-20261202/source-manifest.json`。model01角点ULP失败，场地改复用AllianceArenaGeometry后model02首manifest通过；model02标准扇形SDF次序失败，按源半角乘法顺序修参数后model03九项通过、Blade导航缺线失败；补本批导航后model04五项exit0。独立复核补敌人边界夹取，model06六manifest exit0，其余通过项复用。model05误选全批已中止，未作验收。build01/02 exit0，第二次用于新增标记夹取生产改动；replay01因runner未列入csproj而未知筛选，补测试接线后replay02 exit0。既有缺口保持，未提交、推送、部署。


## C030 阿罗阿罗：石巨人与树人

普通/零式中心(200,128)，半宽30正方形，分别Primary40D1/40DB石巨人与40D0/40DA树人。生命周期沿用默认原primary Targetable+InCombat拉怪、Dead/Destroyed/HP0结束；按源仅画primary，拉怪前画敌人与场地但不导航。四源类型各激活两个组件，未把时间线文本虚构成Raidwide组件。

复用BozjaDelubrumTimeline的Start/RawCast/Cast与按当前Actor回放的组件列表，不新建时间线框架。delay与duration是预期时间，普通Start见任意primary cast即推进，错误AID记诊断；普通End仅看实际cast消失，不加预计钟超时。每次转换重新以当前Now计状态时间，不携带上一状态超时。

石巨人链为Quaga(11.9/5)、GravityForce(6.3/5)、IsleDrop(2.1/5)、Quaga(8.5/5)、Enrage(4.1/10)。Quaga只有时间线Raidwide标记，Enrage只有状态文本。GravityForce是R6严格4–4分摊，IsleDrop为R6落点圆；两组件仅对应CastEnd期间启用，激活回放当前全部合法NPC读条，退出撤规则与输出。

树人链为AncientAero(11.5/5)、Tornado(2/5)、Ovation(2.7/4)、永久末状态???(预期10)。Aero结束谓词必须同时满足进入该状态>=5秒和primary.Cast为空，提前打断仍等满五秒，延迟结束继续等实际消失；该手写SimpleState不添加BossCastEnd/Raidwide hint。Tornado为R4目标分散，Ovation为前向长12/全宽4矩形，按源状态启停。没有把标称10秒变成末状态退出/循环。

本家族禁区复用源一致SortActivations，保同钟源Normalize次序。分摊补集复用BozjaVirtueTowerGeometry，有限外框取sqrt(2)*SampleRadius+1覆盖整个正方形，保留圈外危险约束，逐点检查转换前后含角落membership。完整八个参数化源场景核当前状态、phase、状态钟、全部剩余时间线元数据、早结束/延迟结束、异常冷读条、目标移动/锁点/导航SDF/伤害与个人全局提示及HP0清理。实际DLL覆盖四入口和真实门面，含timeline-only技能接管，未恢复移动/朝向/ACR执行。独立复核为静态证据；同ID primary重建等既有基类合同未为本批重复整套回归。

续作批次20261202-CriterionAloalo：四完整源类型定向离线验收，正式908 verified /305 pending /1 review，另45 excluded，1214目标不变，406独立入口含Ttur未完成候选。Aloalo C030 Islekeeper/WoodGolem普通零式四完整源类型；CFC979/980、T1179/1180、15唯一AID核表；复用原生顺序时间线，Quaga仅timeline raidwide hint/不增预测，Aero进入状态后至少5s且实际cast消失才推进；GravityForceR6严格4–4/IsleDropR6、TornadoR4/Ovation12x4按CastEnd启停并回放当前cast；八场景源差分核全部timeline元数据/冷热异常AID/实际状态钟/锁点与目标/导航SDF/预测/phaseHP0；实际DLL四入口发现默认启用/接管含timeline action/显示导航/逆Seek/HP0与owner回放隔离通过；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `74c7663fed2653c6bc0017732b7172b1170148ed02677b618fee35a451a9a0aa`；证据`.tmp/criterion-aloalo-20261202/source-manifest.json`。model01因MechanicTimeline命名空间缺using编译失败；model02/03定位同钟多禁区源Normalize排序差异，本家族接入既有SortActivations后model04八场景exit0。build01四既有警告零错exit0；replay01/02定位夹具未在五秒门槛后空读条期间提供更新，实际保持state1；补5.2s空更新后replay03两树人通过，石巨人实际几何转换丢分摊补集失败。为本家族接既有精确几何且有限外框覆盖正方形角落，model05四链逐点转换membership通过，build02 exit0后replay04仅两石巨人exit0，复用树人通过证据。只修改本家族条件接线，未改共享排序/时间线算法；未跑全目录，未提交、推送、部署。


## C030 阿罗阿罗前半：奇洼金、利螯陆蟹、斑鳐

普通/零式各三个入口，场地中心(0,100)、矩形半宽20半长30。Primary分别40C8/40D2、40C9/40D3、40CC/40D6。前三个普通标准AOE和Water严格4–4分摊复用既有合同；Kiwakin同时启用Water和Bubble、Snipper同时启用TailScrew，保留混拉。加载未拉怪只画场地和敌人，活动阶段才发布组件输出。敌人按源Primary后Crab/PaddleBiter顺序和逐轴边界夹取。

BubbleShower仅35769/35786 Start清整队列并生成锁点锁向两段：前扇R9半45°，后扇R6半60°并反向180°、钟为首Finish+3.6f。35770/35787 Start不造队列。只显示/导航首项；四AID任意合法NPC Finish消费当前首项，不校验caster/序列，Effect不消费。原caster Destroy会先派发Finish消费首项，剩余尾项没有TTL或额外销毁清理。

LeadHook仅在对应CastEnd进入时激活，六个N/S AID Effect逐次计数，不按caster/sequence去重。三个条件>0/>1/>2，预期.1/1.1/1.1、默认maxOverdue1，第三状态退出清组件，再次激活归零。SharpStrike仅timeline Tankbuster hint。Ray时间线“Out/In”均期待Expulsion，实际ElectricWhorl仍正常AOE并产生源unexpected诊断，未修正源映射。末状态不会按标称10秒循环。

Twister OID40CE保留原Actor列表中的死亡和不可选对象，Destroyed移除；仅背景R6圆，无前景和危险导航，不把Helper注释35776/35791物化为AOE。候选集合用真实AIHintsBuilder作oracle：Adds明确赋0，其他候选保留默认，Pointless=-1不被覆盖；使用普通SetTarget适配而非ForcedTarget，没有禁DoT执行。含front定义的Region对连续存在ID保留创建索引，实际缺失后重建接受新索引；此适配作用于该Region所有输入，未声称仅选择投影可见。生产脚本以具体encounterKey创建Region。

增量批次20261202-CriterionAloaloFront：六源类型定向离线验收；正式914 verified /299 pending /1 review，另45 excluded，1214目标不变，412独立入口含Ttur未完成候选。Aloalo前半Kiwakin/Snipper/Ray普通零式六源类型；CFC979/980、T1179/1180和30唯一AID客户端核表；完整原生时间链/实际状态槽/phaseHP0/跨包标准组件与分摊源逐帧差分；Bubble重置双队列、仅首项Risky可见和导航、四AID任意NPC Finish消费、Effect不消费、Destroy先Finish后保留尾项、无TTL；LeadHook六AID跨caster重复sequence逐次计数及默认overdue、重复激活归零；Ray保留重复Expulsion期望的源诊断；Twister原Actor缓存含死亡不可选，只有背景R6圆，无危险导航；真实AIHintsBuilder候选oracle确认Adds0覆盖、Pointless保护、其他候选保留默认、创建索引及实际销毁重建；实际DLL六入口默认启用/发现/接管/队首晋升/导航/HP0/owner/逆Seek通过；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `288b46bf88022c62cb2d9c0ff665e4c8b4a331cb2825a261078879b49b9f42cb`；证据`.tmp/criterion-aloalo-front-20261202/source-manifest.json`。model01定位后续ObjectIndex变化被MP判为换代；model02诊断代码键类型编译失败；model03确认创建索引201；含front定义的Region级输入适配保留连续ID的创建索引，实际缺失后重建接受新索引，不改变OID/GameObjectId换代判据。model04候选通过，随后发现测试错误预期Destroy保留两项；源ActorState销毁派发Finish且源差分已确认消费首项，据此修正为保留晋升尾项，model05全部16场景exit0。build01 exit0，replay01六入口exit0；共享基础owner/回放执行门控合同复用，未把候选评分扩大为ForcedTarget或禁DoT执行。未提交、推送或部署。


## C030 阿罗阿罗鬼鱼

普通/零式Primary40CB/40D5，沿用前半场地和Twister。活动组件仅Hydroshot/Twister；Hydroshot接受两难度35941/35793，最新Start保存原Actor，读取原Actor当前位置与当前Spell的目标/真实结算钟，对当前视角目标给10码向外击退。正常Feed替换先派发旧Spell Finish，再安装新Cast，再派发新合法Spell Start；同原Actor任意Spell Finish清引用，不把Ability派发成合法Start。不同caster的Finish不清。死亡无自定义清理，正常销毁先Finish；不按预计时间TTL清除。与原点同位时无方向，无位移。

复用已验位移端点、三类免疫状态槽和严格Expire>Activation合同；新增鬼鱼的状态采集及免疫消费白名单，冷激活在Hydroshot规则中按已有Actor/状态槽顺序重放Gain。真实Feed DTO状态剩余时间为float，前后1ms用例验证本模块集成；精确相等和同类Gain/Lose的基础语义复用现有公共合同。

GenericKnockback没有AddAIHints覆盖，故本实现只有前景投影和越界提示，无危险导航、站位、动作请求或伤害预测。三次Hydroshot首延迟9.1、后两次1.5、各5秒，CrossAttack3.4/5只给timeline Tankbuster hint；末状态永久，不按标称10秒循环。六源差分场景覆盖自然时间链、跨caster/难度、动态目标和移动、冷热免疫、原Actor销毁重建、超期/同点/Ability替换。实际DLL两个入口检查投影/个人目标切换/免疫/清理及回放Seek，无执行扩展。

增量批次20261202-CriterionAloaloMonk：两源类型定向离线验收；正式916 verified /297 pending /1 review，另45 excluded，1214目标不变，414独立入口含Ttur未完成候选。Aloalo鬼鱼普通零式两源类型；CFC979/980、T1179/1180及客户端Name12631；三次Hydroshot和CrossAttack完整时间链/实际状态/HP0差分；Hydroshot仅显示提示，原Actor最新Start覆盖、动态位置/目标/结束钟、任意同原Actor合法Spell Finish清除，其他caster Finish不清、Effect不清、死亡不清、销毁先Finish、超期无TTL、同点无位移、Spell-to-Ability真实Feed替换、冷激活多caster顺序和slot59免疫、热Gain/Lose恢复、精确端点；三类状态槽和严格相等基础合同复用，真实Frame集成按float时间精度用结算前后1ms；实际DLL双入口默认启用/接管/目标投影/免疫/HP0/逆Seek/owner通过，无导航危险区、伤害预测或新增执行；Twister合同复用，全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `be04561536ed0d3928124dbdb2242ea2eddef94af11cfc3c2efdd61c28cfcd1c`；证据`.tmp/criterion-aloalo-monk-20261202/source-manifest.json`。model01发现击退缓存未接RawCast观察，改用真实Feed已门控的当前Spell Cast与Elapsed；model02的1tick状态测试被float DTO吞精度，model03/04以1ms确认免疫状态采集及消费白名单缺失并补齐；model05发现测试使用不存在AID导致源Action表查询异常，改用真实CrossAttack；model06/07的精确状态到期测试受同身份Gain条件和float序列化影响，先Lose后Gain并用前后1ms集成，严格相等语义复用既有公共合同，未修改源/MP算法；独立核验同时发现冷激活免疫未重放，补仅Hydroshot规则重放。model08六场景exit0。build01缺目录命名空间前缀失败，修正后build02 exit0；replay01双入口exit0。未运行全目录，未提交、推送或部署。


## C020 六根山第一组杂兵

Primary为紫州幽鬼NYuki/SYuki（3FA0/3FA2），五类Trash数组的顺序保持Yuki、Fuko、Furutsubaki、Raiko、Penghou。任意包内对象InCombat且Raid.Player存活时拉怪；primary是否可选或在战不作额外条件。phase0在原Raiko为空、Dead/Destroyed或Primary Dead/Destroyed时进入phase1；phase1只在当前五类对象全Dead/Destroyed时结束，HP0本身不足结束。

源模块在StateMachine.Update后才UpdateModule，Raiko/Fuko字段以??=保留首个原Actor。新实例首次拉怪通常直接进入phase1，不提前填缓存修正源行为；phase1 Crosswind时间轴仍读取Raiko，正确Fuko技能不会推进该状态。任意当前Raiko CastInfo可推进Start，错误AID仅记诊断；End等真实CastInfo消失。两阶段末???均永久保留，预期10秒不构成Timeout。所有ActorCast均isBoss:false，没有额外BossCast提示。保留module字段的phase0链通过显式oracle字段夹具覆盖，不称该链是新实例自然可达。

11组件全KeepOnPhaseChange：切phase只换时间轴，不清机制容器、不重新Start。BarrelingSmash复用原引用Rush，全宽7，动态target方向和长度、匹配Finish按sourceID删除首项。Crosswind固定Spell.LocXZ，距离25，不贴墙，仅显示/越界提示，冷热免疫沿共享状态合同。凹场地使用实际resolved轮廓的源相对坐标，保持中心(0,-5)、半径24.5与北侧窄通道；整图采样、每顶点相邻float和marker clamp均与源比较。

增量批次20261202-CriterionRokkonFirst：两源类型定向离线验收；正式918 verified /295 pending /1 review，另45 excluded，1214目标不变，416独立入口含Ttur未完成候选。六根山第一组杂兵普通/零式两源类型；CFC946/947、T1155/1156、Name12425及23唯一AID客户端核表；五类整包拉怪/全DeadOrDestroyed结束/HP0不足结束/死亡玩家不拉怪；11组件参数、事件、原始几何、提示和预测源差分；真实resolved凹场地全范围及每顶点相邻float/显示marker clamp核验；首次null Raiko缓存直接phase1、两阶段完整状态ID/时钟/16项metadata、phase1 Crosswind异常Raiko accessor/错误AID诊断均保源；显式种入源保留字段覆盖phase0链及KeepOnPhaseChange原Rush实例；原Raiko/Fuko引用含销毁同ID重建不换代；Crosswind固定Spell位置/25码/冷热slot59免疫，仅显示和越界提示无AI导航；BarrelingSmash全宽7/动态原引用与长度/目标预测复用已验Rush合同；model02十二场景、build01及replay02双入口exit0；全目录0次；SDK10.0.303，SDK11及实机未验。DLL SHA256 `7488936b7bdc8e83eb6cf6c4f49a536e1c0639f674e2cd808d24d18d6f768d95`；证据`.tmp/criterion-rokkon-first-20261202/source-manifest.json`。model01八场景exit0；补保留module字段的phase0及冷热免疫后model02十二场景exit0。build01 exit0；replay01因新runner未列入显式csproj编译失败，补接后replay02双入口exit0。未运行全目录；未提交、推送或部署。
