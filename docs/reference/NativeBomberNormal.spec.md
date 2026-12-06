# 轻量级3：野蛮爆弹（普通）

入口 `Presets/Raids/Entries/BomberNormal.cs`，ID `masterplayer.raid.bombernormal`。客户端核表为CFC989、区域1229、Name13356、Primary OID42C2，中心(100,100)、Square15。12个实际组件按源状态机顺序激活，机制状态由 `Presets/Raids/BomberNormal/` 原生持有，BMR仅作源码和测试oracle。

## 状态及输出

- 普通矩形、圆、扇形、全屏和严格8人分摊复用已验合同，逐参数核对热/冷激活、锁点锁向、Effect不清与Finish清理。NPC读条剩余钟保持源语义，不额外叠加客户端Action表ExtraCast。
- KnuckleSandwich保留原施法者与目标引用，跟随原目标当前位置；原施法者的任意Finish清理，Effect不清。缺失目标仍保留坦克伤害预测，无几何。提示和导航按存活队伍及Tank角色计算；目标Tank轮廓危险、其他Tank轮廓安全，非Tank填充危险。位置重合不改变对象身份。原目标Interesting标记只在场内且非当前观看者时显示。
- MapEffect index1/state0x20004每次追加四塔，顺序(106,94)、(94,106)、(106,106)、(94,94)，R4、一人、Now+10；重复包继续追加。37811 Effect清全部塔。击退Update快照只取前四塔，逐段从当前落点复核范围、免疫及零方向，Away22；只有显示和危险提示，不扩为导航执行。源ArmsLength/Surecast双动作仅转为防击退诊断意图，严格第一塔剩余时间小于5秒且站在任一当前塔内时出现。
- 同心仅37837 Start建Circle8，37837–39 Finish按当前order及逐轴1码容差推进为Donut8–16、16–24，Now+2；错序不消费，Effect不推进。
- FireSpin四种Start锁位置方向，顺/逆时针45°，Cone40/半角30°，读条钟加0.5秒，8次。39768–71 Finish推进首序列，Now+1秒；Effect不推进。显示顺序未来项在前、即将项在后，后者仅剩余次数大于1时Danger，全部Risky。未来钟取max(nextActivation,Now)+1，发布缓存只由Spin自身数量或结算版本失效；同心事件不会刷新过期Spin未来钟。
- LitFuse在任意对象4015/4016状态获得时锁R8及Now+7.4/10.4秒，真实状态槽和冷激活回灌保留。仅数量恰8时使用源等价排序，包括等时重排。Fury读条后有塔且恰8项时统一延后3秒一次。前四项在超过四项时Danger，塔存在时不Risky；后四项始终不Risky。37816/17 Finish跨对象删除首项并清Fury，无关Finish不消费，不按死亡或过期推断清理。
- Lariat四种Start各建两项，前20/后5/半宽30，方向组合(+90,-90)、(+90,+90)、(-90,+90)、(-90,-90)，第二钟加源`4.4f`。只显示首项，39652–55 Finish删首，视觉Finish不删。源AOEShapeRect的Check不含方向偏移，而绘制和距离函数包含偏移；原生独立保留点包含、显示轮廓、导航SDF三条语义，不用一个旋转模板混同。

## 验证与边界

证据目录 `.tmp/bomber-normal-20261202/`，命令、退出码、源码和最终DLL指纹见 `source-manifest.json`。初轮七组差分定位Lariat的Check偏移差异，修复后七组通过；独立审查补出同心与Spin缓存干扰，增加重叠事件第八组。实际DLL另核入口默认启用、区域与消耗动作接管、冷状态、塔与引线Risky切换、Spin与Lariat队列、共享死刑对象身份和场外标记、诊断文本、死亡、逆Seek及owner释放。

四塔导航是一个圆并集的补集，未将四个独立补集叠成交集。Lariat结算Finish动作属于消费事件，未消费的39648等视觉动作仍由通用识别处理。首次DLL两次失败分别纠正这两处测试预期，未放宽机制语义。

全目录回归0次。SDK10.0.303，根SDK11及实机像素/移动未验。不执行防击退动作、不扩大治疗或移动策略，回放只规划绘制；既有独立缺口保持原状态。
