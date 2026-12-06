# FF16联动：炎影伊弗利特

入口 `Presets/Quests/Entries/InfernalShadow.cs`，脚本 ID `masterplayer.quest.infernalshadow`。本机客户端核表确认区域1166、CFC959、Name12564、Primary OID3FE4；源元数据为Quest70334。中心(0,0)、圆场R20，17个实际组件按源TrivialPhase顺序激活。生产状态由 `Presets/Quests/InfernalShadow/` 持有，经 `BozjaScript` 公共门面输出，BMR只作源码及测试oracle。

## 状态和输出

- 标准圆、半角75°扇形、分散、Charge和读条全屏按参数、冷热激活、锁点锁向、Finish和过期保持逐实例差分。VulcanBurst与FieryRampageRaidwide保留原提示 `Time your dodge correctly`。
- SpreadingFire只由36247 Start建序列，四段Circle10、Donut10–20、20–30、30–40由36247–36250 Finish按当前order及逐轴1码容差匹配。每次推进预测Now+2，保持插入顺序；Effect不推进，隐藏状态到Update才发布，错序Finish不消费序列。
- FireRampageCleave由35084/35086锁定施法位置、朝向及结束钟，Cone40/半角90°；使用既有源等价右轴快速排序，等时钟也保源重排，只显示首项。任意来源的对应Finish删FIFO首项，无关Finish不消费。
- CrimsonStreak只消费35060，35903不接管。长度和方向使用未量化的目标点减施法者位置，原点单独量化。全部队列可见且Risky，多项时仅首项Danger；35060 Finish删首，其他Finish不消费。
- Eruption2由36257/36260/36263锁R8并按源排序。相对首钟严格小于1秒才Risky；首尾差严格大于1秒才给早组Danger色，恰好1秒不满足两个严格条件。只改显示副本，不改队列。对应Finish跨施法者删首。
- Hellfire由35080 Start设置源NPC剩余读条加`0.6f`预测钟；Finish和过期不清，35082 Effect清。只有全屏提示和伤害诊断。
- BurningStrike的35064 Start置casting，Update每次查询共享Enemies列表首个DefendClive，可选中时清casting。保留Created追加、Destroyed删原引用的顺序，避免Dictionary空槽重用改变第一对象。只提示准备防御或手动交互QTE；可选中时绘R1.4安全outline，不执行交互。
- SearingStomp只在35046 Start累计次数恰好为2时开启QTE准备提示，36130 Finish清理，不按每两次循环。
- HP恰好为1或Dead/Destroyed结束；不会把HP0替代源的HP1条件。停止、重建和owner释放清理本实例状态，回放逆Seek重建队列。

敌人前景按Primary、Clive、InfernalSword、DefendClive顺序，分别保敌对、Vulnerable及Object颜色。未入战但模块已加载时仍显示敌人；场外Actor不画，不夹到圆边。组件QTE outline先于敌人前景提交。

## 证据和边界

证据目录 `.tmp/infernal-shadow-20261202/`。六组初始源差分通过；独立审查发现Finish遍历所有规则时的三FIFO消费缺口及Enemies顺序缺口，已增加重叠队列、无关Finish和A/B销毁A再创建C的专项源差分。首次实际DLL回放同时复现FIFO错误，修复后以新生产DLL重验。完整命令、退出码、最终产物和文件指纹见 `source-manifest.json`。

实际DLL覆盖默认发现启用、区域和动作接管、未入战标记、场外裁剪、同心环、排序队首、Risky分组、延迟全屏、QTE提示与前景顺序、HP1结束、逆Seek及owner释放。全目录回归0次。SDK10.0.303；根SDK11和实机像素、移动未验。QTE没有自动点击、交互、动作或治疗策略，回放只规划与绘制，既有独立缺口保留。
