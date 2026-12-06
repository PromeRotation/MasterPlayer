# 吉祥天女歼殛战

入口 `Presets/Trials/Entries/LakshmiExtreme.cs`，ID `masterplayer.trial.lakshmiextreme`。客户端核表确认CFC264、区域720、Name6385、Primary OID1C8E。生产模型位于 `Presets/Trials/LakshmiExtreme/`；BMR仅作为源码与测试oracle。

源模块成熟度为WIP，TrivialPhase只激活四个组件。本次迁移覆盖这些已有组件，不表示整场机制完整支持。未被源组件消费的Stotram等技能不接管。

- InnerDemons的9613同时驱动CastGaze和R7 SimpleAOEs，保持两个独立消费者、锁点锁向和真实Finish清理；Effect及预测时间经过不会提前结束。
- ThePallOfLight的8540为R7、最少和最多均8人的严格分摊，复用既有原目标引用及队伍合同。
- DivineDenial的8521为Raidwide提示；不新增治疗或自动动作。
- 场地中心(0,0)、R20。源构造时取得DreamingKshatriya共享列表，后续创建追加、销毁删除；原生单独保存该顺序，避免Dictionary销毁后复用槽位导致重排。敌人前景显式使用源Enemy红色；先Primary，再按共享列表顺序绘制1C90；沿用源场内、存活及可选中绘制判断。

证据目录 `.tmp/lakshmi-extreme-20261202/`。首轮模型因测试宿主默认成熟度过滤WIP而未加载源模块，保留失败日志；只在本模块夹具选择中显式允许WIP后，两组源差分通过。覆盖全部实际AID、冷热输入、锁点锁向、重叠消费者、过期、Effect、Finish、敌人共享列表顺序及主目标死亡。

生产构建零错误、11项既有警告。实际DLL专项通过默认入口、区域、预拉怪敌人绘制、场外过滤、圆与背对并存、严格八人分摊、Raidwide、接管范围、Finish、死亡、逆Seek及owner释放。命令、退出码与文件及产物指纹见同目录 `source-manifest.json`。

全目录回归0次。使用SDK10.0.303；根SDK11及实机像素、移动未验。回放只规划绘制，执行层继续使用既有门控；既有独立缺口保持。
