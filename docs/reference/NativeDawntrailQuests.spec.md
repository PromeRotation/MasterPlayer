# Dawntrail 任务战斗原生机制

本规格记录 Dawntrail 任务战斗的实际组件与原生消费合同。验收状态以 `BMRMigrationInventory.csv` 为准；存在候选源码、入口或模型 PASS 不等于模块完成。生产实现复用 MP 的 Bozja 原生事件与输出层，不实例化 BossModule 或 MechanicSession。源 BMR 只作为测试 oracle。

## AFatherFirst：一位国王，一位父亲

入口 `Presets/Quests/Entries/AFatherFirst.cs`，GUID `masterplayer.quest.afatherfirst`。客户端核表为 Quest70419、T1210/ec050/金凰大堂、CFC828、NameID12675“古鲁加加”；OID4176仅据源。场地中心(0,49)，Rect半宽14.55/半高19.5。客户端源47个唯一AID全部存在，其中6个视觉AID有extra；实际消费的普通读条使用原始NPC时钟，不借视觉extra推算结束。Quest脚本参数QUESTBATTLE0与CFC.Content同为5068，不能据此称已验QuestBattle表行；直接表查询失败证据保留在 `.tmp/dt-family-client/`。

实际激活顺序为 DualBlowsSteeledStrike、FancyBladeworkBattleBreaker、GloryBlaze、CoiledStrike、MorningStars、FireVoidzone、BurningSun、TheThrill1、TheThrill2、BrawlEnder，共十项。未激活的源枚举动作不额外造机制。

Dual35421/35422/35423/35424与Cross36390/36392保存raw LocXZ、Rotation和NPC判定钟。只有cone加入且总数恰为2时按activation交换两项；Cross及第三个之后的cone不排序。新项Risky=false，查询只将队首Risky置true，多项时将队首颜色原地置Danger；旧队首换到尾仍保留原风险与颜色。任一匹配普通Finish跨caster删首，Effect不消费。不按timeout删除或统一去重。十字显示为单一轮廓，现有导航适配发布两条矩形，机制数与宿主句柄数分别断言。

FancyBladework/BattleBreaker36413/36414为全局Raidwide提示及当前Party伤害诊断，无个人Raidwide提示。Glory36417为Rect前40/全宽6。Coiled36407为R30/半角75°；必须先算 `75f * (MathF.PI / 180f)` 再乘2转MP全角，不能改成150×π÷180导致半角差1 ULP。以上三类普通Finish必须先匹配AID；Morning39135/38819采用SimpleAOEGroups的不同合同，普通Finish不核AID，按原caster首删，R4。Effect均不能替代普通Finish。

BurningSun36409/36410锁raw LocXZ，R4/R6，NPC Finish钟+4d。Count>9时前9项原地染Danger，但仍返回全部列表；任一36411/36412 Effect先非空删首，不核caster，不按普通Finish或超时消费。隐藏/晋升与sticky颜色由独立源事件差分验证。

FireVoidzone来自lazy `module.Enemies(1E8D9B)` 原Actor列表，Created追加、Destroyed移除；仅排EventState7，保留dead及untargetable。位置和方向按当前原Actor更新。R6显示与个人“GTFO from voidzone!”提示独立；源AI是TemporaryObstacles，MP发布HardObstacle，不能改成普通Danger或Goal。障碍列表独立于ForbiddenZones排序，保留插入顺序。

TheThrill1/2分别38817/36420，两个独立CastTowers列表，R3/min=max1。普通Finish先匹配本组件AID再按caster首删。人数每次按当前Party0..63活着成员计算，包含友方NPC；不计非Party角色，入退队、死亡及同ID新代际即时生效。空ForbiddenSoakers不限制查询者身份。空塔用危险补集，非Goal；前景outline厚2，填充与前景按各自rule过滤，不能将两组件列表重复绘制。伤害仅保持现有诊断范围，不新增治疗策略。

Brawl36397 Start单值覆盖activation=NPC钟+.9d，只有36397 Effect清，36398与普通Finish均不清。每次输出取当前viewer的位置和朝向，20码DirForward，按当前Rect射线与源hitbox减量stopAtWall；严格按activation比较真实免疫状态。落点危险仅查当前Fire圈，不新增AI导航、面向或执行。绘图按源GenericKnockback：from!=to时先投影方向三角后完整线；场内终点实心，场外沿from→to射线与当前矩形边界交点轮廓。红R.5 Primary点和固定尺寸三角属于MP显示适配，非源用户ActorScale像素一致声明。

冷激活只恢复当前NPC Spell与60个真实物理状态槽，不补历史Effect。完成、Load、Director、重建和卸载释放自定义队列、Fire缓存及原Actor引用。独立owner保留隔离的模型与几何；ARR/MP回放只规划绘制，总移动开关与宿主控制权按公共执行层门控。

验收证据：`.tmp/halatali-verify/native-dtfamily-20261201-` 的 model09 为60相关PASS（13本批、2个Brotherhood共用队列、45相关消费者），build03为0错4既有Crucible警告，catalog02无筛选2834行首PASS、356独立入口、13本批实际PASS，全部exit0。DLL SHA256 `c72cf9e6343897383cb08d90cb4e7706844058f2e4f1b26e25fe6abea0beb541`。联合replay04另有本批及Nophica/Thaliak/CE42实际消费者通过，最终验收使用catalog02同一DLL。失败model02/03/06/08、replay01/02/03及catalog01保留；分别涉及真实配置/障碍通道、夹具角度与边界队员、十字句柄计数、快照字段名与入口内部常量独立编译，未降低关键断言。SDK10.0.303已验，SDK11、游戏实时采样/显示像素/执行仍未验。


## Dawntrail 四模块批次：Brotherhood / Gwyddrud / Tturuhhetso / Viper

本批共48实际组件。Brotherhood15、Gwyddrud10、Viper13已离线验收；Tturuhhetso10保持pending，默认关闭，未退旧桥。四个入口使用`masterplayer.quest.`加源类型小写为GUID；区域分别1212、1213、1244、1236。独立入口发现含候选，不代表该候选已完成。普通规则以一组源差分及每模块一条实际事件流逐AID核接入、Effect不代普通Finish和几何/伤害输出；未改的公共owner/真实状态槽/执行隔离合同沿已证Father等消费者复用，避免逐机制重造夹具。

客户端证据在`.tmp/dtquest-batch/client-report02.json`及Brotherhood既有查询：Quest70444/T1212/CFC982/NameID12734，Quest70478/T1213/CFC998/NameID13170，Quest70785/T1244/CFC1009/NameID13593，Quest70389/T1236/CFC1002/NameID12829。后三模块87条源AID引用均存在，Brotherhood59唯一源AID均存在。Gwyddrud38230/38232客户端extra700ms，Brotherhood37207/40065 extra3100ms；模型仍消费raw NPC时钟，不把extra再加一次。OID4206/4349/4638/42A7仅据源；5069/5075/5081/5079仅Quest参数与CFC.Content引用，不声称QuestBattle表行。多边形从实际源解析结果确定性导出，保真实Center/Radius及relative算术，Ttur中心为(395.735,-45.365005)、radius19.500004，不用理想构造值替代。

Brotherhood保15个独立组件。Dual共用Father已证cone/cross队列；RoaringStarRect只由Timeline1E46按量化原点/当前旋转/Now+8.5追加，39302 Effect清全；Sublime37206按原Effect位置和Now+7.5追加，前6可见，37176普通Finish跨caster FIFO；Noble37218锁raw caster→Loc，Primary不可选中仅隐藏，普通Finish清，保零长原语。Lay首发37207/40065保存原Target引用并可重复追加，所有37207..37215/40065..40073 Effect混合计数，空列表也计，恰9才清全归零；普通Finish不消费。Heart37195安全色矩形仍Risky，只有Distance反转，Hint只首caster；独立HeartRaidwides同AID发布“Raidwides x7”与raw诊断，不合并事件消费。Heart导航沿既有线分摊矩形Goal适配，真实solver默认.5余量进入矩形；不声称其硬危险补集类别与源完全一致。

Gwyddrud的Violet38220使用raw Loc/Rotation/NPC钟+6d；38221 Effect删首，普通Finish不删，前2可见，Risky/颜色查询原地sticky，反向下一项可仅显示不导航。KB38230径向12/stopwall，真实slot59免疫只影响投影；AI override仍用首KB对所有当前38231圈发R100、asin(6/dist)锥，不加免疫或clamp过滤；落点危险只查RoaringBolt原caster。Grouped十AID、Rolling六可见/前2Danger、Stack19276 R6/5..5、Spread19181 R5分别由参数化源差分覆盖。实际solver验证圈与KB锥输出。

Viper保13组件，Brutal真实R25；未激活的Enrage/telegraph不补造。Swoop38728永远追加，38730才按各轴<=1全列表去重；rawLoc/NPC钟+1.5，前3可见，38728/29 Effect FIFO。Cycle38794→38720和Storm38795→38719各持独立阶段与计数，仅非空Finish处理；合法order先计数，即使无匹配，下一钟Now+2.4d。Fervid38723/24负22.5、38725正22.5；cross50/half7、5次，interval为2.9f提升double；38723..26 Effect空表也计，非空推进首序列。缓存只在count/NumCasts变化后Update刷新；future在前、imminent在后，future钟max(next,updateNow)+interval。四AOE预览与六宿主危险句柄分开核，不能将十字双矩形计成两个源机制。

Ttur非收球分支已源差分与实际DLL验证，但不能据此关闭整模块。Flame冷/热Created沿BossModule过滤Player/Pet/Chocobo/Buddy；4639锁点/方向+90、Now+6.7，前10可见、前5风险与>5染色、后5保查询sticky；40580普通Finish FIFO。Line40572保存原引用，普通Finish先作单条目标替换，再递增counter，仅counter恰1且找到目标时删除并归零；未匹配Finish会越过等值阈值，之后匹配也不删。TB40571单值Source/Target，普通Finish同Source即清；Hint固定，lazy首Koana锥与首Wuk反矩形分别输出，Wuk沿既有Goal适配。Firestorm40576十项才排序，严格前缀activation<首项+1d，非全表筛选；Grouped Finish按caster首删。Icon140按事件Actor加R6/4.7f提升double；Effect40574按MainTarget首删，无匹配删首；dead在Update永久删除；任意Director清表。

Orb仅lazy463A且tetherID非0，保dead/untargetable及原引用。源R1安全outline与固定正Z、中心pos+.5dir的1×1反矩形交集分别验证；Sprint只保意图/提示，不执行动作。精确补集几何保源SDF与segment的孔边界、外框切分。严格复现`--native-replay=DawntrailQuestOrbBlockedReplay`在默认HardSafetyMargin=.5、原DateTime.MaxValue窗口下得到NoReachableSafeCell，当前仍失败。普通批runner明确输出BLOCKED并只验证本模块非收球部分；严格断言未删除、未改成预期失败PASS，审计保持pending。解锁条件是明确并实现收球安全孔与宿主余量/时间窗的导航合同，保持源尺寸/时钟与默认全局余量，再让严格runner成功；不能以其他三模块通过关闭。

显示中的敌人红R.5、优先级红/192÷255灰R.5属于MP显示适配，非源Actor箭头像素一致。雷达/世界共用同一preview样式；实际显示像素、实时事件采集和游戏执行仍需实机。模型层的高槽为离线Party64合同，实时采集仍仅0..23。
