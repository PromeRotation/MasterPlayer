# 中量级3：野蛮恨心（普通）

原生入口 `Presets/Raids/Entries/BruteNormal.cs`，ID `masterplayer.raid.brutenormal`。客户端核表确认CFC1023、区域1260、Name13756、Primary OID4781。26个实际组件按源TrivialPhase顺序激活，模型位于 `Presets/Raids/BruteNormal/`。BMR仅作源码与测试oracle。

证据目录 `.tmp/brute-normal-20261202/`。模型定向差分与生产实际DLL专项均已通过，登记为`mp_native_offline_verified`。

## 模型合同

- 标准AOE、Raidwide、Spread、8人塔及Interrupt沿用公共合同。Sporesplosion显示12、危险色6；Explosion显示2、危险色1。分组扇形、22–88/半角90°环扇及前70/半宽16矩形按实际AID配置。两项打断需求保留原施法者意图和诊断，不发送自动打断。
- 初始中心(100,100)、半宽20方形。42287 Start切换为初始方形与中心(100,5)、半宽12.5/半长25矩形的分离联合场地，联合中心(100,50)。Map index0/state0x20001切最终矩形与中心；index1同state只恢复方形Bounds，保留当前Center。
- 58码位移显示使用每次Start锁定的spell位置，忽略免疫。AI只有Bounds为联合场地且有caster时才使用首caster的activation、当前Primary位置及缩进1码后的联合Polygon检查落点；不检查飞行线穿越间隙。归一化保持源先倒数后相乘的浮点顺序。
- 禁区接近全场时采用有限补集几何，不使用会丢弃高填充比区域的普通网格转换。点判定保留精确源落点谓词，轮廓单独从安全孔补集生成。
- QuarrySwamp使用BloomingAbomination原引用列表，包含死亡对象。每帧仅在有caster且有blocker时清并重建安全阴影；缺blocker不主动清旧阴影。最早剩余读条决定origin，首caster决定刷新activation；按源有限SDF边索引计算导航。安全阴影不进入通用“GTFO”提示。
- BrutalSmashTB的Icon600保存当时Primary及事件actor，activation为Now+5.9秒；42272/42273 Effect均清。R6共享死刑分离角色提示、导航、伤害及前景显示。
- PulpSmash的Icon161使用事件actor，严格8人、R6、Now+5.2f；42278 Effect按MainTarget匹配，否则删除首条。空队列Effect仍增加CastCounter且不重置，保留之后追加图标也不能正常消费的源行为。
- Blink的Icon327使用targetID解析结果，否则回退事件actor，保存原Primary及目标引用，R24、Now+6.3秒；Effect43154只删首，Update只删死亡目标。基础提示、背景/轮廓和伤害槽映射按角色ID，AI本人判断和额外“Bait away!”按原引用。本人另避中心前后24/半宽25矩形，钟为首bait.activation+1秒。
- 敌人前景先Primary再共享小怪列表，创建追加/销毁删除，过滤源不画的死亡、销毁、不可选中及场外对象。全部PotentialTargets中4782优先级1，其余0。

## 验证与限制

已有定向差分覆盖标准参数、冷热、Finish、显示上限、场地及缩进顶点、58码位移、动态图标/遮挡、FIFO、空队列计数、全PotentialTargets及打断意图。独立审查指出Blink混合身份和分离场地投影问题，已修身份并补同ID销毁重建差分。

源联合Polygon的某些斜向Raycast返回无交点，而常规轮廓求交有命中。首差异见 `model13-final.log`，from(100,110)到(169.28203,70)。已确认这是AABB出口上界与分子相乘时的float舍入剔除，原生按源在除法前比较，保留无交点结果；水平边仍按源单独使用倒数乘法。平台边缘及多条射线的源投影差分已通过，不使用固定半径方形裁剪双平台。

全目录回归0次。SDK10.0.303，根SDK11和实机未验。移动、PvP、owner、宿主让位及回放禁执行继续使用公共门控。
最终生产构建`build02.log`退出0，0错误、11个既有警告。`replay03.log`退出0，验证入口默认启用、预拉怪敌人、双平台击退导航、Finish保场地、Map只换Bounds、共享TB/Stack/Bait、移动LOS、打断诊断及接管、死亡、逆向Seek与owner清理。源模型分项证据见`source-manifest.json`，最终DLL SHA256 `2aff4889764ff5d1063b1b52ed1debf3b01dad73a815d21f601de15fde2ffd5f`。近全危险几何点判定精确，轮廓安全孔使用0.5码采样；游戏像素未验。
