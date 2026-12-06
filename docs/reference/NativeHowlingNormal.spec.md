# 中量级4：剑嚎（普通）

入口 `Presets/Raids/Entries/HowlingNormal.cs`，ID `masterplayer.raid.howlingnormal`。客户端核表确认CFC1025、区域1262、Name13843、Primary OID4722。19个实际组件按源TrivialPhase顺序激活；生产模型在 `Presets/Raids/HowlingNormal/`，BMR只作源码和测试oracle。

## 模型合同

- 标准Raidwide、严格8人Stack、Spread、SimpleAOEs和Groups沿用公共合同，逐AID核冷热激活、锁点锁向、Effect不清、Finish与过期保持。MoonbeamsBite显示上限2、达到6个施法者才按源排序，Danger上限1；FangedCharge的Danger和Risky均只取前2。RavenousSaber只消费41855，并保留`Raidwide x5`。
- 初始场地是中心(100,100)、R17的40顶点Polygon；缩场为R12的40顶点Polygon。Map index0/state0x200010发布Donut12–17、Now+11.2，真正index0/state0x20001才清预告并换结束边界，不按预测时间自动缩场。
- index8–25/state0x20001按源18组中心与角度追加20顶点R3.5柱洞，包括±89.98°。无去重，严格柱列表Count==3才裁切并按最终轮廓包围盒重心重建，第四柱不重建。恢复包state0x200004只在当前Bounds不是End时清柱并恢复(100,100)。单独记录源Bounds身份，不能用当前几何对象引用代替。
- 三柱后直接index0缩场只换Bounds，保留当前偏移Center；原生结束轮廓同样沿用当前Center。随后柱恢复包因Bounds已为End而不清中心或柱列表。该特殊顺序有独立源差分。
- WolvesReignCone仅43383/41841 Start覆盖单条Cone40/半角60°，锁spell位置、当时朝向Center的角及NPC读条钟加5.1秒。Teleport Finish、Effect、后续场地变化不清或改方向；只有43386/42928 Finish清当前预告。
- Towerfall由43317 Start锁位置方向，Rect前30/半宽3，NPC读条钟加`7f`。只显示前3条，隐藏序列保留；任意caster的43315 Finish删首，43317 Finish及Effect不消费。
- TrackingTremors的Icon316使用事件actor原引用，非targetID，追加R6/严格8人Stack，Now+5秒。重复Icon继续追加，不清计数；42211 Effect即使队列空也累计，第5次才全清并归零。死亡对象及队伍语义复用公共Stack合同。
- GreatDivide保留原source/target，矩形前60/半宽3从source当前位置朝原target当前位置。原source任意Finish清状态，Effect不清；缺失target不画几何但仍预测Tank伤害。目标本人无矩形导航，其余Tank取矩形补集，非Tank避开矩形；不误套圆共享死刑的目标本人避让队友规则。Tank轮廓、非Tank背景、原目标Interesting场内标记和角色提示分别接入。

## 验证边界

证据目录 `.tmp/howling-normal-20261202/`。初轮模型发现缩场后SampleRadius仍为17，已修复；七组源事件差分通过。随后对全部18组柱参数、三次重复柱、第三/第四柱、恢复及所有原生裁切顶点和相邻微小偏移做源判定差分；独立审查补出偏移Center的直接缩场顺序，并另行差分通过。完整命令、退出码、产物和文件指纹见 `source-manifest.json`。

全目录回归0次。SDK10.0.303；根SDK11与实机像素/移动未验。执行仍由公共门面门控，回放只规划绘制，不扩大自动动作、治疗或其他策略；既有独立缺口保留。

实际DLL定向回放已验证默认入口、区域、已消费Teleport与未消费Visual的接管区别、缩场与柱洞发布到安全区、延迟Cone、前3倒柱与隐藏晋升、第五击清Icon分摊、矩形共享死刑前景、死亡清理、逆Seek和owner释放。生产构建零错误、11项既有警告。
