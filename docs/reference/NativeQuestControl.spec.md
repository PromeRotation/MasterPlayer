# Quest Control 四模块原生机制

本批为 AHunterTrue、Andromalius、WhereEverythingBegins/P2（斯卡米留尼复生）及 TerminusVanquisher，分别13、11、16、12个实际激活组件，共52个。生产状态由 `Presets/Quests/Control/` 的 MP 模型持有，入口在 `Presets/Quests/Entries/`，不在生产构造源 BossModule 或 MechanicSession。源模块仅用于离线对照。

## 批次与复用边界

普通 AOE、Stack、Spread、Raidwide、Tower、Knockback 按规则和每个消费 AID 参数化核验；每模块一条实际 DLL 事件流覆盖普通实例，共37个 AID 实例。共享源世界、真实 Party/状态槽、NPC raw 时钟、原 Actor 引用及 owner/回放隔离沿 Father、上一批 Dawntrail 任务已证合同复用。新增行为集中验证两个 raw 队列、盾的独立事件消费、双阶段、条件镣铐、目标优先级及绘制顺序，不逐机制复制基础夹具。

客户端记录为 `.tmp/quest-control-batch/client-report01.json`：108条源 AID 引用、106个唯一 AID均存在，54个唯一 AID被实际组件消费。AHunterTrue 为 Quest70371/T1216/CFC997/NameID12846；Andromalius 为 Quest70209/T1120/CFC910/NameID12071；斯卡米留尼复生为 Quest70130/T1091/CFC874/NameID11407；Terminus 为 CFC804/T1012/NameID10935。OID41FE/3D76/39B7/35EE和35EF来自源代码，不称 BNpcBase 或 QuestBattle 表查证。

五个场地从实际源 ArenaBoundsCustom 导出，保留真实 Center、Radius、组成多边形及浮点计算结果，包括斯卡米留尼初始及缩小场地。`QuestControlArenas.cs` 记录导出文件哈希；不用圆形近似替代源多边形。

## AHunterTrue

NinefoldCurse 的37081设置 raw NPC 判定钟加2d，只有真实37082 Effect清钟，普通 Finish不清。DawnlitBolt 的37051追加 raw Loc/R6/判定钟；37052按真实 TargetPosition各轴差不超过1删除首个匹配项，普通 Finish不消费。

Rush 复用 RawSteel 原引用/延迟合同，以参数表达 halfWidth4、delay8.3d、minimumDistance30、good17/bad57，且原 source必须属于 Dzo4200 的 lazy列表。颜色变化不重置原 target计时；延迟到期只删除计时，不删除 bait。37056/37057真实 Effect即使空表也累加计数，按 MainTarget首删。六个既有 RawSteel 源场景及实际 Cavalry 消费者用于验证参数提取未改变旧行为。

RushLineStack 由37054真实 Effect建立原 caster/target引用及 Now+4.9d；37088即使空表也累加计数，非空 FIFO只减一次。Start/Finish不消费。LineStack target沿源 GenericBaitAway 的 Interesting 优先级显示，Spread 的 Danger优先级覆盖 Interesting。

FallingDusk始终显示，AI与 Fetters提示只看 lazy列表首个4204是否活着，不改为任意存活对象。DancingWind只用首 caster产生 R18.5 AI圈，向心投影8；不向其自定义 AI补加免疫过滤。

## Andromalius

StraightSpindle 三个 AID31808/31809/33174共同持列表，数量恰6才排序，前3可见；普通 Finish按 caster ID删首个匹配项。不能改为任意数量全局排序或按超时删除。

NativeNpc Created1EB87A分别设置 Now+5.1d伤害钟和锁点 R5安全色圈。真实31823 Effect只清伤害钟；普通31823 Finish清圈；Destroy不清圈。这两个消费者不能合并。AOEShapeCircle 的 invertForbiddenZone只反转 Distance，Check仍普通圈；MP保普通 Circle显示和“Go under shield!”判定，以 R5危险补集发布导航，真实 solver默认.5余量进入圈内。

Decay32857保原 caster引用首项，使用动态 NPCRemainingTime输出 `Kill the Voidskipper! {remaining:f1}s left`并设置目标 priority5。ProtectZero只取真实2056状态的首个3D80，不增加 dead/targetable过滤；敌人 TargetID指向它时 priority5，否则保默认。敌人绘图保3D77和3D7D重复列表项，以独立序号键避免覆盖。

Explosion塔使用当前 Party64重新计算存活成员，包含友方 NPC，排除离队和死亡对象。源空 ForbiddenSoakers不限制 viewer；空塔是危险补集，不是 Goal。高槽、死亡、换队及真实 solver均有对应证据。

## 斯卡米留尼复生

30026设置延迟.1d的 CursedNoise；独立 ArenaChange警告为 raw NPC钟加.7d。Map index1/state20001只首次改变到源18/36边形、真实 Center和 Radius，并清警告。VoidSlash全项保持 Danger、前3 Risky。BlightedSwathe恒显示，仅任意39BB dead时启用 AI。

VacuumWave径向投影5，AI使用首 caster的 R13补集，不因免疫删除该自定义 AI。盾1EB762由 NativeNpc Created锁点，只有真实 typed EObjSetState state4清除；EventState快照或 EAnim不能代替瞬时事件，冷激活不补造历史。目标优先级对全部 PotentialTargets生效：镣铐1，其他0。

## TerminusVanquisher

P1三个、P2九个实际组件。P1 dead/destroyed/HP0触发新建 P2组件，并在同一 Update检查 P2。P2只按 lazy首个35EF dead/destroyed结束，不以 HP0结束；源 accessor直接索引首项，MP不虚构替代对象或空表完成。

进入 P2清除旧免疫表，再按当前 Party和60个真实物理状态槽冷补，避免换槽后的旧免疫残留。第一阶段及第二阶段的持续 cleave遵循 activeWhileCasting=false，任何 RawCast都关闭；保原 source/target，朝向用 raw位置差。绘图/AI原点量化，Hint的 viewer量化而 source原点仍 raw；本人为 target时，对其他当前活队员生成的 AI方向仍用 raw source位置。

27030只取首 caster发布伤害预测及径向10/stopwall投影，不补造额外 AI危险区或自动执行。

## 显示、导航与验证

盾、镣铐、普通实例、自定义队列分别验证显示与导航。敌人 Object为橙色，重复敌人项保留；玩家 priority红或192/255灰色 R.5点是明确的 MP显示适配，非源 Actor箭头像素一致。发布顺序为背景、玩家 priority、组件前景、敌人；实际 DLL用“他人 Spread + 本人 Rush”检验前景顺序，且先断言相应预览确实存在。

Party64和高状态槽为离线源合同，实时采集仍只0..23；雷达与世界共享 preview样式，实机像素、实时采集与执行仍待游戏内确认。ARR/MP回放仅规划绘制，不提交 PR facing/target/actions或 GreenMove。未新增治疗策略或自动动作。

本批最终日志、DLL哈希、全目录结果与正式登记状态由主规格和 `.tmp/quest-control-batch/source-manifest.json`记录。失败日志保留；旧 DLL结果不得证明后续生产改动。Ttur、Rhalgr默认余量、Hansel、CE22、DRN5、Quantum冷方向、DD190宿主及混合 Zone完整性缺口不由本批关闭。


## Quest Actor Cache：节德与算盘

古代大再生魔法的Sophrosyne只持有Charge组件：Start锁源位置、Spell目标位置及方向，矩形全宽4，Finish按原合同清理。场地圆半径20，中心(632,64.15)。敌方显示按源!IsAlly，通过Kind2与IsEnemy（旧输入回退Hostile）分类；最终绘制仍过滤Destroyed/Dead/不可选，并按圆形边界裁切。

算盘组件顺序为Eddy、ShieldHint、WaterDrop、ExplosiveTataru、SpiritBurst、Whitewater、Upwell。场地中心(62,-372)、Square19；Eddy/SpiritBurst为R6、WaterDrop为R6分散、Whitewater长度40.5全宽7、Upwell半径41半角15度。

ExplosiveTataru保存原Actor列表与首个非空原Tataru引用。ID3真实Tether每次追加，包括重复；目标不存在时后续事件重试。SpiritBurst的Start仅删除首个原caster引用，列表空才清Tataru；Effect、Finish、Untether、死亡和销毁不清。原引用继续保存销毁位置，同ID重建不接管。热创建快照先Tether后Start，已有Actor快照及组件冷激活先Start后Tether，分别验证。Tataru当前位置R6只作危险轮廓、禁区和圈内提示。

ShieldHint仅接收OID1EA9C7的typed EState2，缓存原Actor；其他state、死亡、销毁和Finish不清，11513 Effect清。冷激活不得把当前EventState误当typed EState重放。当前原位置R7安全填充与反圆禁区独立输出，激活取原Primary当前RawCast的NPC剩余时间，Ability同样读取；无Cast返回default。回放只规划绘制，不新增角色动作、治疗、交互或执行。

最新增量20261202-QuestActorCache：两源类型定向验收后正式920 verified /293 pending /1 review，另45 excluded，1214目标不变；418入口包含Ttur未完成候选。Quest原Actor缓存两源类型：68806→CFC679/T874/Name8395；68552→CFC551/T781/Name7240，7唯一AID客户端核表；Sophrosyne全宽4锁定Charge、Circle20、!IsAlly敌方显示及边界裁切；Soroban七组件顺序、五普通技能参数、重复Tether追加/首引用Start删除/空列表清Tataru、原Actor销毁同ID重建不替换、热创建Tether先于Start/热更新及冷激活Start先于Tether；Shield仅typed EState2/OID1EA9C7、动态原位置R7/原Primary任意RawCast时钟及null default、GreatFlood Effect独立清理；冷激活不伪造EState；塔塔露R6危险轮廓与护盾R7安全填充、显示/规划独立；model01五场景、model02热创建专项、build03与replay04双入口exit0；默认启用/发现/区域/普通Finish/Seek重建/owner释放/回放不执行；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `68a35d1244a37338feeed92fd43b65dd51ba884fe6a0a8f75377557cdb01a6dd`。证据`.tmp/quest-actor-cache-20261202/source-manifest.json`。replay01暴露分散测试仅本人及标记类型不匹配；replay02暴露分散队友标记强转旧多边形场地，改用Quest场地裁切并重编验证；replay03确认护盾按源反圆禁区而非Goal输出后，replay04检查两个禁区及精确填充/轮廓样式通过。未提交、推送或部署。


## ZenosP2：英雄挽歌第二阶段

Primary268C，中心(233,-93.25)、Circle20。14组件顺序与源一致，普通AOE沿用SimpleAOEs合同。StormUnbound复用已验地火发布：Start14815锁原caster当前位置与朝向、前进5码、4次、显示2次、间隔1秒。14815/14816 Effect都按当前caster位置匹配第一条Next（X/Z分别1码容差），只推进首线、无匹配静默；Finish和逾期不清线，显式对照两个重叠原队列及隐藏状态。

DarkAether只过滤死亡，保留不可选/当前位置朝向，显示半径1.5长3胶囊。规划为长1.5/3/6/9胶囊，分别Now+1.1/3/10/MaxValue，另有R1.5临时障碍。复用Pheromones合同，仅本模块额外应用源!IsDead筛选；不改变已有消费者筛选。

Swell沿用8码击退显示与移动预测、真实slot59免疫；其AI override只要Casters非空就发场中R8反圆禁区，激活default，不依赖个人免疫或caster位置，不叠通用击退导航。AddsMulti按2760/275F/2692显示，加默认Primary显示；默认priority0在源不写目标优先级，MP同样不写。

本批只迁P2机制；P1包含AutoHien角色动作/治疗轮转，保持pending及原桥。未新增角色动作或治疗执行。

最新增量20261202-QuestZenosP2：一源类型定向验收，正式921 verified /292 pending /1 review，另45 excluded、1214目标不变，419入口含Ttur未完成候选。英雄挽歌ZenosP2独立源类型，Quest68721→CFC648/T830/Content5028/Name6039，13唯一AID客户端核表；14实际组件顺序、十普通AOE参数与冷热/Finish及Circle20逐点源差分；StormUnbound按原caster位置/朝向而非spell落点朝向起线，步5/4次/显示2/间隔1，两Effect按caster当前位置方形1码容差仅推进首线，未匹配静默，Finish/时间不清；DarkAether移动胶囊R1.5/长3，仅!Dead，四档胶囊预测与圆障碍、原OID缓存删除/同ID新代；Swell击退8保原移动预测/slot59免疫，AI独立覆盖为场中8码反圆/默认时钟且免疫仍保留；AddsMulti三OID显示，源priority0不改目标；model01四源码差分、build01、replay01及补接管断言的replay02实际DLL入口exit0，默认启用/区域发现/接管/Seek/owner/回放禁执行；全目录0次，SDK10.0.303；SDK11与实机未验。DLL SHA256 `b0866c9b149c48845bfe37d98a9d0de49c73a9ba5d8443c0c7f0e3d1bd12eb00`，证据`.tmp/quest-zenos-p2-20261202/source-manifest.json`。同任务ZenosP1含Hien角色轮转，继续保留pending及原桥，不因P2完成关闭。未提交、推送或部署。


## ImmaculateWarrior：不朽的搭档

Quest68814→CFC674/T871，Name8782为无罪战士；源Primary29E1。中心(-247,688.5)、Circle19.5。客户端11消费AID均extra0，任务同表中的T817为大世界，不作为机制入口。

12组件按源顺序：Overcome、SanctifiedFireII、FireVoidzone、MythrilCycloneDonut、MythrilCycloneKB、SanctifiedMeltdown、UncloudedAscension、ThePathOfLight、InquisitorsBlade、RainOfLight、ArrowOfFortitude、BodkinVolley。普通几何、分摊分散、真实免疫与止墙投影复用已验合同；BodkinVolley min1，因此不把“必须新增Danger”当分摊验收条件。MythrilCycloneKB仅发布真实位移Line及危险提示，不新增AI导航。

SanctifiedFireII使用icon23，优先解析targetID，缺失退回icon actor；保原Primary与目标Actor引用，允许Pet来源icon。激活Now+5.1d，每次icon追加并续全局Timeout至Now+10d，严格Now>Timeout且仍有bait才Reset。子类不调用base.Update，目标死亡不删；源死亡暂隐藏。第三个OID29E5创建清全部bait并归零，无论dead/EventState7或当前是否有bait，冷激活Created也计数，历史icon不补造。17188 Effect不清bait。原引用目标发布Interesting标记，分散Danger优先。

FireVoidzone直接复用SuperiorFlightVoidzone(17188,29E5,5,.25d)。Start保存原caster/判定钟；查询读该原caster当前CastInfo，目标位置按当前ID解析，缺失用当前Loc。原caster无CastInfo保留诊断失败，不猜旧锁点。Finish按caster ID删首预测。Effect冻结当前主目标位置或效果位置、Now+.25d；每有效ground每Update消费首个2码内event预测，无TTL。ground仅EventState!=7，不排死亡，位置量化、时钟default；原列表随Created/Destroyed更新，同ID新代不接管旧预测caster。

阶段结束只看Andreia29E0列表All(DeadOrDestroyed)，含空表true；Primary死亡/HP0不足结束。当前视角actor决定目标评分：enemy.TargetID==actor.ID为1，否则0。敌人显示沿现有Quest !IsAlly分类和场地裁切；红/灰R.5点属于MP显示适配，像素及实机仍待验。没有角色动作、治疗、交互或自动流程。

最新增量20261202-ImmaculateWarrior：一源类型定向验收，正式928 verified /285 pending /1 review，另45 excluded、1214目标不变；426入口含Ttur未完成候选。不朽的搭档Quest68814/CFC674/T871/Name8782，11消费AID客户端核表extra0；12实际组件完整激活；普通AOE锁点锁向、min1分摊/分散及止墙击退复用源合同；icon23按targetID优先/缺失回actor保原引用，5.1d激活/严格10d超时，死亡目标保留，第三个OID29E5 Created全清并计数归零（含cold/dead/EventState7），17188不清bait；FireVoidzone复用已验三路预测，原caster当前CastInfo/动态目标、Effect冻结now+.25、每ground每Update只消费首个2码内预测，无TTL，ground只按EventState7过滤并量化；Andreia全部DeadOrDestroyed或空列表结束，Primary死/HP0不结束；Interesting原引用标记、Pet来源icon及当前视角target评分已补差分；model04五组源差分/build03/replay04实际DLL专项exit0，入口/接管/显示导航分离/逆Seek/owner/回放禁执行通过；全目录0次；SDK10.0.303，SDK11及实机未验。DLL SHA256 `d5d6e3267276f2fd971d34d8d9637f71200f48743834ab2d1202f408ad4133ed`。证据`.tmp/immaculate-warrior-20261202/source-manifest.json`。model01发现重复导航并修复；model02为夹具玩家hitbox0触发源止墙异常，改为真实.5后通过；replay01发现遗漏默认启用接线并补齐；replay02误要求min1分摊必有Danger，replay03误向AOE列表查找Line，均按源合同改为检查分摊及真实Line输出，replay04通过。失败日志保留，未提交、推送或部署。


## Phronesis：终于又能见到你了

九组件按源顺序：SanctifiedFireIII、SanctifiedBlizzardIII、Hollow、HollowTether、SanctifiedFireIV、SanctifiedFlare、LightningGlobe、SanctifiedBlizzardII、SanctifiedBlizzardIV。Quest69164双向映射CFC675/T872（T815是大世界）、Name8931；六消费AID ExtraCastTime均0，客户端证据见本批client-report01.json。生产入口与MP模型持有全部状态，源只用于差分。

Hollow保原Actor列表，含死亡及EventState7；显示当前非量化位置和朝向R4，AI只发布TemporaryObstacle。LightningGlobe每次真实tether6追加原source（含重复），Untether及Destroyed不删；Update仅移除Dead，按实际Party0到hitbox距离稳定排序选最近，每Update用全部Hollow当前hitbox重建100码阴影。阴影从blocker距离+.2开始，不从阴影中扣hitbox，不主动并入hitbox圆；沿既有BozjaMeteor的sourceIndexedDistance保持源有限边索引SDF。缺球或缺Hollow不造安全区。100码内“Pull lightning orb into black hole!”使用源解析锥判定，独立于显示多边形；球前景保每个原引用的危险连线。

HollowTether复用64槽原partner缓存，只有本模块tether1进入；冷热回灌逐组件逐Actor，热创建先Tether后Cast。目标销毁/同ID重建不重绑原partner，source解除连线按当前真实槽清除。导航半径为当前双方距离+1、时钟Now+10，chainLength5不作固定半径。当前partner为Danger优先级并画线。旧Seeker tether128门控与两组链条源合同已定向复验。

SanctifiedFlare在base Stack导航之后追加世界Actor顺序首个Cerigg29C3的动态位置R6反圆，使用首ActiveStack时钟；缺Cerigg保源First失败语义。阶段按原Primary死亡/销毁/HP0结束，不增加主动治疗、动作、交互或流程。实际DLL覆盖六动作接管、dead Hollow障碍、LOS安全色及重复球线、slot63链条标记、Untether、反向Seek与owner清理，回放无PR请求。

最新增量20261202-Phronesis：一源类型定向验收，正式929 verified /284 pending /1 review，另45 excluded、1214目标不变；427入口含Ttur未完成候选。终于又能见到你了Quest69164/CFC675/T872/Name8931，六消费AID客户端核表extra0；九组件按源激活；普通AOE/分散复用已验合同，SanctifiedFlare在base导航后追加首Cerigg动态R6反圆及首stack钟；Hollow含dead/EventState7原位置朝向R4仅障碍；Lightning球tether6每事件追加原引用含重复，Untether/Destroyed不删，仅Update删dead，以实际Party0的hitbox距离稳定选最近并逐Update重建100码阴影；LOS不减hitbox且保sourceIndexedDistance，缺球/缺Hollow不造安全区，自定义解析锥提示独立；Chains tether1保64真实槽原partner及Now+10动态距离加1导航，原引用Danger标记/线及球重复危险线；model03四组源差分、seeker01两组既有链条、build01及replay04实际DLL专项exit0；默认启用/发现/六接管/障碍与显示分离/高槽/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303，SDK11与实机未验。DLL SHA256 `1190dfedc9f79e9aa9f8c8abf474fefe9adcc8732756231537aae8b188356048`。证据`.tmp/phronesis-20261202/source-manifest.json`。model01夹具误用Tether单数字段编译失败；model02移除观看者队伍槽触发源Chains负索引，改保高槽而仅缺Party0后model03通过；replay01误用snapshot.Obstacles字段，改查HardObstacles；replay02/03确认合成连线事件与后续空快照不一致，按录制合同补齐玩家Tethers后replay04通过，未改变生产状态合同。失败日志保留；未提交、推送或部署。

Phronesis冷激活补验20261202：源ActivateComponent按tether ID非零回灌，LightningGlobe对ID6不要求target非零；修正本实例冷回灌过滤，热事件零目标过滤保持原合同。coldzero-before01真实失败exit -532462766（源有球提示而MP缺失）；coldzero-after01五组Phronesis源差分exit0；build02为0错4既有警告；replay05实际DLL补cold ID6/target0快照且无热事件的球状态/危险线并通过原专项，exit0。全目录0次。DLL SHA256 `327a82f4f5652a1edcc68b38bdbd2f3e8ed319b8be955a672b1eff2e1c607127`。SDK11及实机未验；此前批次指纹保留作历史证据。


## MagitekVanguard：击破新型魔导兵器

Quest67989/T670/CFC463/Name5650；T612为大世界，不作为本入口。源Primary1A52、Grynewaht1A53和Helper233C不称客户端BNpcBase字段查证。七AID额外读条时间均0；CermetPile按实际组件长度42.1、半宽3，不采用枚举注释或Action表EffectRange40覆盖源值。场地由真实ArenaBoundsCustom导出为六顶点，Center(-463.465,-206.01999)、Radius24.770004，保持源浮点结果，未用圆近似。

DeathPhase内七状态：0等待HP<.9，进入激活五普通组件；2等待<.75；4等待<.65且进入激活MagitekTurret；6等待<.55；8等待<.4且进入激活MagitekSelfDetonate；A等待计数>0；C为Self-detonate CastEnd末态。前五预计300并在各自进入后>=301秒overdue，A预计18且>=19秒overdue。计数匹配9169的Start与继承CastCounter的Effect均递增，冷激活回放当前Cast仅一次。最后状态无后继，Finish及超过60秒不结束；死亡、销毁或HP0才结束DeathPhase并清组件。时间轴比较完整剩余状态ID、时钟、名称、原State注释及hint。

MagitekTurret在组件激活之后才消费tether54，按逐Actor冷回灌先Start后Tether；热创建先Tether后Cast，真实相同Tether事件仍追加。每Mine保存原source/target和tether时钟，允许重复。只给原target视角输出R6危险圈：剩余路程clamp(12-elapsed,0,8)*3，远距按方向投影，近距乘.9，激活固定tether+12。位置逐次读取原Actor，Untether、死亡及超期不删，8122 Effect和source Destroyed分别只删首个原引用匹配项；目标销毁及同ID重建不重绑。前景仅第一条个人Mine线，AOE及导航保留全部个人项。

目标评分保源Boss1、其他攻击当前viewer者2、其余0；按!IsAlly显示敌方，不新增自动攻击、角色轮转、治疗、交互或流程。实际DLL覆盖普通五技能接管、HP条件激活时的旧Tether、重复地雷和首条线、Effect/Destroyed删首项、Start计数、Finish末态保留、HP0结束、逆Seek和owner释放；ARR/MP回放仅规划绘制。

最新增量20261202-MagitekVanguard：一源类型定向验收，正式930 verified /283 pending /1 review，另45 excluded、1214目标不变；428入口含Ttur未完成候选。击破新型魔导兵器Quest67989/CFC463/T670/Name5650，七消费AID客户端核表extra0；实际源六顶点凹场地/Center/Radius精确导出并全范围差分；七状态按HP严格阈值.9/.75/.65/.55/.4与逐状态301秒overdue，Turret在等待.65进入时激活，SelfCounter在等待.4进入时激活；18秒计数条件19秒overdue，Start与继承Effect均加9169计数，末态无Next保留至DeathPhase死亡/Destroyed/HP0；七组件实际激活及原Cast冷热回灌、完整时间轴ID/钟/名称/注释/hints源差分；Mine tether54逐事件追加原source/target/时钟，12秒激活，clamp剩余路程与近距.9投影动态输出仅本人，重复保留，Untether/death无清理，Effect8122和source Destroyed各删首项，无TTL；只画首条个人危险线，源!IsAlly敌方显示及当前视角1/2/0目标评分；model03六场景/build01/replay01实际DLL专项exit0，五普通动作接管/血量激活/重复地雷/Finish末态保留/逆Seek/owner/回放禁执行；独立静态复核无确定差异；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `c5f49e4e1f381ac33dd943a5cd437979d26f5c99e36bf07fa4f6626e250056cd`。证据`.tmp/magitek-vanguard-20261202/source-manifest.json`。model01因漏Dungeons using及误读MechanicTimelineEntry.Comment编译失败，补命名空间并改查原State.Comment后model02通过；补远距投影和cold Self当前cast后model03通过，replay01首次通过。未提交、推送或部署。


## V10Drakes：希拉狄哈水道火蛟一家

独立原生实现位于`Presets/Variant/Sildihn/`，复用既有组件输出和目标优先级管线；不新增探索、交互、路线流程或动作执行。

最新增量20261202-VariantDrakes：一源类型定向验收，正式931 verified /282 pending /1 review，另45 excluded、1214目标不变；429入口含Ttur未完成候选。CFC868/T1069/Name11463本机双向核验，30678客户端extra0；唯一BurningCyclone普通AOE及持续全局提示按源；真实源场地导出Center272.09/55.15、Radius17.429993和97顶点并全范围比较；四个原Actor缓存按首项懒取，包含dead/untargetable，一旦缓存不重绑销毁或同ID新代际；状态先判全部原角色Dead/Destroyed再发现家属，缺缓存视为满足，HP0不替代Dead；原引用1/-3优先级仅依赖直接前驱，未知对象保留基础优先级，不扩大禁攻/全停手；五原角色显示按源过滤dead/untargetable/destroyed，替身不替换显示；model04四组源差分、model05-target默认分数专项、build02及replay03-target-after实际DLL专项exit0；1069仅在实例提供优先级委托时接入原生选敌，未知对象保留默认分数；生产PlannedTargetId按父亲→母亲→哥哥晋升，入口默认启用/接管/全局提示/HP0/原代际/逆Seek/owner/回放禁执行；独立静态复核已闭合本区域选敌接线缺口；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `def16a601cdae2d6ce375f55ef6c7a041fe7f2bcbe5251648997a0e29162408e`。证据`.tmp/variant-drakes-20261202/source-manifest.json`。model01抓到初版误用-2，按源PriorityUndesirable=-3修正；model02在最后结束后读取已卸载Source，夹具仅在Active时核缓存；model03夹具以未进入战斗的dead Primary构造不可达时序，改为已激活无家属后同帧死亡/家属出现，model04通过，未改变源阶段条件。独立复核发现1069未进入选敌分支且unknown未保默认分数，replay02-target-before以合法对象槽的父亲目标断言真实失败；精确补1069条件后model05-target和replay03-target-after通过，未扩大OwnsTerritory/ForbiddenTargets。wire初次因锚点多匹配中止，按精确GlobalHints方法锚点续接，未重跑非幂等脚本。失败日志保留；未提交、推送或部署。


## Ardbert：褪色的记忆

最新增量20261202-Ardbert：一源类型定向验收，正式932 verified /281 pending /1 review，另45 excluded、1214目标不变；430入口含Ttur未完成候选。褪色的记忆Quest69311/CFC743/T932/Name8258本机核验，全部36枚举AID客户端extra0；T918事件区域及T818大世界不作本入口；十五组件按源激活，十三普通读条/击退实例复用已证合同，Overcome显示上限2；SkyHighDrive任意actor Icon167/168和两Start按就绪次序共用触发者量化原点，Count严格2、末Start时钟，十发及float0.6间隔；每线最多三future加imminent，全部Risky且按源颜色/顺序，count/version缓存不随纯时间刷新；Effect按原始包朝向及当前caster位置首匹配推进，不按caster ID或sequence去重；旧录像缺朝向只诊断不猜方向；OvercomeAllOdds隐藏caster保留，21130 Effect独立计数，之后任意Finish晋升上限2，覆盖两种事件顺序；EtesianAxe按spell.Rotation前向15码，仅显示/提示不扩执行；地火R6、8爆、ShowMax3、间隔1，首匹配且按实际命中位置纠正，所有future在所有imminent前，含future均Risky，无TTL/Finish清线；model01五组源差分、model02-odds反向事件顺序、build01及replay01实际DLL专项exit0，独立复核无确定差异；入口默认启用/17消费AID接管/双旋转8预告/隐藏晋升/重叠地火/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `68a8dcf487f89b8f2926640f07497d971b594a7fa69e57c0ee460ef64d1d4185`。证据`.tmp/ardbert-20261202/source-manifest.json`。源差分、生产构建和实际DLL首轮均通过，补Effect→Finish场景仅重跑对应差分；SDK11、实机画面与旧录像缺原始效果包方向的分支仍未获得等价输入，不以对象当前朝向补猜。未提交、推送或部署。


## 希拉狄哈水道·索恩自走人偶

最新增量20261202-ThorneKnight：一源类型定向验收，正式935 verified /278 pending /1 review，另45 excluded、1214目标不变；433入口含Ttur未完成候选。CFC868/T1069/Content36001/Name11419本机核表，中文索恩自走人偶，12消费AID extra0；八实际组件按源顺序，中心289/-230、半边17.5旋转45度方形与源全范围比较；SpringToLife四组地图坐标与量化小数角按源，事件钟+3.7；Puppet取当前caster量化位置与包RotationInt，事件钟+2.9；缺包朝向诊断不猜方向；混合队列用0/1标签，两Effect共用计数，Cannon恰3删首标签0起连续三项不重置，Artillery恰6删首标签1起连续三项后归零；保跨标签连带删除、重复事件不去重、无TTL/Finish/死亡消费；未知map索引NullReferenceException与短批次ArgumentException及异常后计数按源；BlisteringBlow沿DelayedTankbuster保Start时原目标与slot/clock，Finish取消不删，实际Effect按目标首项消费；两组AOE共享Finish，SignalFlare前六显示且总数大于3时前三Danger、隐藏第七晋升，其余普通AOE/Cross/Raidwide复用现有合同；model04普通组件/场地子项通过后因测试事件字段错误在炮台项失败，该测试输入已修；model05三项及model07异常专项exit0，build02零错四既有警告、replay01实际DLL专项exit0；入口默认启用/12动作接管与fake不接管/地图及Effect六矩形/Delayable Finish保留/共享计数/逆Seek/owner/回放禁执行；独立静态复核未发现确定生产差异；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `05d0d66f90fa9ed7ba95cce41a35d3bbccd23d0b951ddae24ba397d4153e59e9`；证据`.tmp/thorne-knight-20261202/source-manifest.json`。清单generate/check仅证明登记一致；未提交、推送或部署。


## 六根山·烟烟罗

最新增量20261202-Enenra：一源类型定向验收，正式936 verified /277 pending /1 review，另45 excluded、1214目标不变；434入口含Ttur未完成候选。CFC945/T1137/Content36002/Name12393本机核表，中文烟烟罗，12核表AID extra0、11施法消费AID；十实际组件按源顺序，中心900/-900、初始半径20.5；Flagrant Start仅半径大于20时预告Donut20-21于Finish+2.9，Map28/20001收缩至20并清预告，Finish不删预告；PipeCleaner Tether17双向识别Player/Buddy与enemy，Rect60半宽5，缓存原Actor与首次共享时钟，空队列后重新连线仍保旧时钟，Untether仅删首个ID配对；Snuff R6显式Tankbuster预测与Tankbuster cleave提示，PipeCleaner同为Tankbuster预测；IntoTheFire三Smoke OID按原Actor.Rotation偏移15.556349/22、Round后Quantized、Now+16.6，Finish仅FIFO首项，无TTL；StringRock Circle6/Donut6-12/12-18/18-24，按位置及order首匹配，recognized未匹配Finish仍先计数，负order no-op，下段Now+2，count/version缓存仅发布当前段；ClearingSmoke保stopAfterWall落点+intersectionError及越界提示，仅与Smoldering同时有caster时加中心4反圆导航，未扩展源仅显示的吹飞执行；主怪与动态clone显示、Interesting玩家点与本人轮廓/连线按源前景顺序并交错发布；model02前四组通过后在零hitbox夹具及stopAfterWall差异处失败，已修真实玩家hitbox夹具与本实例位移/提示分支；model05-knockback定向exit0；build02零错四既有警告，replay03实际DLL专项exit0；replay01/02误以AOE集合查线失败，改真实GetLines及跨类型Order断言后通过；实际默认入口/动作接管/高63槽两个Tankbuster诊断/动画同心与地图/原向连线/前景顺序/逆Seek/owner/回放禁执行；独立复核的绘制顺序差异已修；全目录0次，SDK10.0.303，SDK11及实机未验。DLL SHA256 `f12257d253b9163c600304fd10e2d2123663959c027bc7298db28ca7651a95c0`；证据`.tmp/enenra-20261202/source-manifest.json`。清单generate/check仅证明登记一致；未提交、推送或部署。
