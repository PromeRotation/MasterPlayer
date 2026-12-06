# Dreams / MightiestShield 原生任务批次

本批包含三个完整源类型：DreamsOfANewDayP1/P2各11个实际激活组件，TheMightiestShield十个，共32个。两个 Dreams入口共用配置与定制实现，但各有独立 Primary、owner、输入历史及完成生命周期；不合并为一个内部双阶段模块。生产模型不构造或消费 BossModule/MechanicSession。

## 输入、场地与证据复用

Dreams为Quest70359/T1214/CFC1003/NameID13046，Primary OID分别4481、44A1；Mightiest为Quest70377/T1217/CFC999/NameID12923、Primary43C7。客户端`.tmp/role-defense-batch/client-report01.json`核对63个唯一源AID引用均存在；39043/39039额外时间为1000ms，均为视觉技能。OID只据源，5080/5076只称Quest参数及CFC.Content，不称QuestBattle或BNpcBase表验收。

三源类型的场地均由实际ArenaBoundsCustom解析结果导出，记录在`.tmp/role-defense-batch/arenas/`及`RoleDefenseArenas.cs`。保留多边形、真实Center和Radius，不用理想圆替代。

普通AOE、分摊/分散、塔、不可避免伤害与打断按每个消费AID走共享参数化源差分及实际事件流。原Actor/代际、raw NPC判定钟、Party64/60物理状态槽、owner、回放禁执行沿已证Father/QuestControl合同复用。本批新增差异是动态零人塔、原Effect盾、拦截队列、特殊两项排序、预测格挡与移动导弹。旧QuestControl和AllianceNox塔消费者用于检验公共人数读取改动。

## 共同生命周期

三个模块均只按`Raid.Player().InCombat`拉怪；Primary单独进入战斗不能激活。各自Primary死亡、销毁或HP0结束，不等待另一套Dreams形态。冷激活按实际组件顺序补当前输入；瞬时Effect历史不从当前Actor快照补造。完成时释放本批借用的SeekerBaits、DelayedHits及原对象引用。

## Dreams P1/P2

每个入口均激活全部11组件：Bladestorm、KeenTempest、AethericBurst、AetherialExposure、Conviction、AetherialRay、Aethershot、BloodyTrinity、PoisonDaggers、CradleOfTheSleepless、Daggerflight。来源、动作、参数及结束分流在RoleDefenseCatalog中逐项配置。

KeenTempest是严格一秒列表前缀：遇到首个钟不小于首项加1d即停止，后续更早项也不能越过该项显示。AethericBurst由39047设raw NPC钟加0.9f，只有39049真实Effect清除，普通Finish不清。

Conviction构造时保持1/1，每次Update按先激活的AetherialExposure当前活Stack列表改成0/0或1/1，所有已有塔同步变化。0/0不是禁用塔或ForbiddenSoakers。人数按当前Party64计，包括友方NPC，死亡、离队、换槽立即生效。

BloodyTrinity复用DelayedTankbuster原目标及锁槽诊断：39032普通Finish不清，真实同AID Effect按目标首删。PoisonDaggers只发布打断意图及原文`Interrupt!`，不新增动作执行。

Cradle只由真实38329 Effect锁定合格caster当时位置、朝向加180度、R8/半角60度安全Cone，钟为default；39050真实Effect清除，普通Finish不清。Check仍为普通Cone，导航直接保留反转的源距离，不经过会丢弃大面积补集的65%采样阈值；特殊提示独立于普通AOE危险提示。

Daggerflight沿InterceptTether保bad84/good17的原Player/Enemy引用列表及槽位mask；重复Gain追加，Lose按原二元组删首项并直接清bit，不能用“仍有同槽其他线”推断保bit。39052只更新判定钟为raw NPC结束加.2d。Active取决于列表；AI几何两端固定为模块Primary和lazy首个Tentoawa447D，不取某条连线的端点。

拦截起点为Tentoawa位置加(hitbox+.1)乘其指向Primary的归一化方向，终点为Primary位置，半宽.5。严格源SDF和实际Goal顶点均使用最终两端点，保`WDir`先倒数再乘的运算；偏移起点越过Primary时仍指向正确方向。源零长度矩形产生非有限距离时不猜造有限走廊。

导航沿已有AlphaAlligator的窄线Goal适配：保源反矩形的raw距离用于对照，宿主消费实际矩形Goal。该类别适配不声称与源硬危险补集相同；真实solver使用默认.5余量检验能进入1码走廊，另有起点越过终点的短线反例。连线前景独立于导航，当前Party原引用为绿色，否则为默认危险色。

## TheMightiestShield

Fractures仅对43E1/43E4的4036/4037/4039 Gain预测三种侧面，保低四位；这三个状态Lose没有OID门槛，直接删对应字典项。680不会走基类Gain。AI取字典首项并按整个整数值判断右/左/后，inner为当前hitbox、outer20、半角20度、default判定钟的反甜甜圈扇形。输出几何直接保留源距离，线段按圆与半平面边界分段检查，不能以两端安全推断不会穿过内孔。override不调用基类AddAI，不引入Hansel式ForbiddenTargets或额外禁攻。

保继承的选中目标侧面Hint、CrackedMettle前景和R1.5弧线；它们先于其他组件前景，模块末尾敌人列表不重复绘制CrackedMettle。弧线沿既有MP线段预览适配，不称源Actor箭头像素一致。

NeedleGunOilShower先按插入前Count赋sticky Danger，新项Risky=false；仅Count恰2时比较并交换两项。查询只将当前首项Risky置true，不清其他Risky、不重赋色。四动作任意普通Finish跨caster FIFO删首项，不按超时或Effect删。源队列差分覆盖反序第二项、第三项更早、空表/不匹配Finish及查询晋升。

HeavySurfaceMissiles四动作Grouped，显示前2、expected8；普通Grouped Finish保caster首删。RagingArtillery只消费38742，不补造38744连击预测。

MagitekMissile仅过滤Dead，不增加Targetable或EventState过滤。显示R3/长5胶囊；AI依当前原引用位置/方向分别发布长2.5/5/10/15、Now+1.1d/3d/10d/MaxValue四段预测，另有独立R3 TemporaryObstacle。胶囊raw Check/Distance和既有24段半圆的显示/导航近似分别保留；不把障碍并入危险区。Hint为`GTFO from voidzone!`。

HomingLaser只由38622 Start锁原caster/target及Now+5.7d、长42/半宽4矩形；普通Finish不清，任意38624真实Effect清全部。沿源GenericBaitAway默认DamageType.None，不新增伤害预测或治疗策略。

## 验收与范围

批次使用共享QuestControl实际DLL参数化runner，入口为`RoleDefenseBatchReplay`，逐实例断言和定制事件流共同覆盖三个模块。批次日志、DLL哈希、正式状态和源码/依赖哈希在主迁移规格及`.tmp/role-defense-batch/source-manifest.json`登记；候选入口数不代表已经完成。

AnAntidoteForAnarchy有13个活跃组件，包含实际自动Esuna队列和Misdirection输入接线，保持pending；本批不扩自动治疗授权。Ttur、Rhalgr默认余量、Hansel、CE22、DRN5、Quantum冷方向、DD190宿主和混合Zone缺口保留。实时Party仍0..23，高槽为离线合同；SDK11、实时采样、实际显示及游戏执行仍需相应环境验证。

续作批次20261202-RD3：DreamsOfANewDayP1/P2、TheMightiestShield三完整源类型32实际组件完成原生离线验收。正式869 verified /344 pending /1 review，另45 excluded，1214目标不变。实际DLL发现367独立入口，含仍未完成Ttur候选；不能称367项均已迁移。客户端63唯一源AID引用均存在，三真实源场地保Center/Radius/多边形。model05为72相关场景PASS（7本批/15QuestControl/50AllianceNox），model06/07各7本批场景PASS；build02为0错4既有Crucible警告/11.38秒，同DLL replay03为50联合PASS，catalog01无筛选2904行首PASS含汇总/3本批模块汇总，全部exit0。DLL SHA256 `a9e1dfbb25661177a9edbbbb30443b3281b147af8477414acf8df5ea70c20a99`。本批生产构建2次/全目录1次；replay01/02真实失败保留：旧65%采样丢弃盾/格挡补集，现用精确源SDF和圆/半平面分段交点保内孔；线段夹具改读真实GetLines，未放宽断言。默认.5余量真实solver进入盾与1码Intercept Goal、反向短Goal、动态零人塔/slot63、原tuple/slotmask、Needle sticky FIFO、Fractures/60状态槽、导弹四钟及独立障碍、Homing真实Effect清除/无新增伤害、完成释放原引用、owner/逆Seek/回放隔离已验。Intercept Goal、有限胶囊轮廓及线段/优先级前景为明确MP适配。实时Party仍0..23，高槽仅离线合同；SDK11及实机未验。下一批CE101/102/103/106/108五完整模块32实际组件，按一批连续实施、集中验证；AnAntidote自动Esuna/Ttur/Rhalgr默认余量/Hansel/CE22/DRN5/Quantum/DD190/混合Zone缺口保留。未提交、推送、部署。

2026-12-02切触补验：圆最近点加入线段候选，原float Contains复核double负判别式分支；C#两端/中点安全而内部切点危险的严格反例及同DLL生产反射通过。model08/09各8本族场景PASS，replay02切触与三个模块PASS，全目录2906行首PASS/exit0。新DLL SHA256 `69eed9a0b63c6d0f39c6bf8b87c19ae0288e306fe5fabcb80c222a9b4413a342`。源类型计数不变；证据见Crescent CE首批，SDK11和实机未验。
