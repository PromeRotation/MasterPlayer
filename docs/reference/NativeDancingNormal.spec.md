# 普通中量级1：热舞绿光

入口 `Presets/Raids/Entries/DancingNormal.cs`，脚本 ID `masterplayer.raid.dancingnormal`，区域1256、CFC1019、Name13778、Primary OID47B6。中心(100,100)、方形半边长20。11个组件按源 TrivialPhase 顺序激活，原生状态位于 `Presets/Raids/DancingNormal/`，经 `BozjaScript` 和公共门面输出，BMR仅作源码和测试oracle。

标准分组AOE、点名锥形、严格八人分摊、分散与四种全屏读条复用已有合同，逐实例检查参数、冷热读条、锁点锁向及Finish。DeepCut保Icon471、目标解析失败回退事件Actor、原Primary引用、Now+5、任意42695 Effect删FIFO、死亡清理和Tankbuster诊断。

## 自定义状态

- Spotlight只在列表空时消费11DC，按Actor精确XZ选择四张固定坐标表；不添加OID过滤。Icon601激活并统一Now+8；六项只显示前三。2FCF/2FD0扫描包含Dead的全Party真实状态4460，有状态且六项时删前三，无状态清全，随后停用。显示R2.5安全圆及进入聚光灯提示；导航保圈外交集，使用精确补集几何，外框覆盖方形角落。
- FunkyFloor在index3且模式未知时先追加64格，再识别20001/200010；未知状态也保留追加。每组32格，false发布32至完整尾部，保重复Map形成96项的源行为。42742 Effect首轮五次、以后六次清全；其他次数翻模式并更新活动32格到Now+4。缺Map的Effect保源越界失败及已递增计数，不猜模式。
- LetsDance仅消费OID47B7非Pet的ModelState5/7，冷激活不重播旧模型。保89.999°/-90.004°，首钟Now+18.2，后续以首项钟加队列长度乘2。中心量化、第二项前偏5；39900 Effect删FIFO并调整晋升前二的位置，隐藏队列不丢弃。
- RideTheWaves保index4的十种alias、safe列1至6、七条前向矩形、Now+3，80004仅增加started。42744 Effect按原count3/7清safe、10/16删首七并减少started；推进七或十四项，Z+5、Now+2，保源索引失败边界。安全背景5×5在危险AOE之后绘制；AI另加安全矩形外禁区，钟取首项或第八项加1秒。转换时以等价居中5×5矩形复用精确补集，点符号、边界、线段及轮廓均定向验证，未修改通用采样器。
- TwoFourSnapTwist保十六种Start，每次锁两项，第二项初始后退5、角加180°、钟加3.5秒。只由42705/42706/42724/42725 Finish删FIFO；原长度二时晋升项再后退5。初始Start的Finish及其他Finish不删，显示前二并保隐藏队列。

## 离线证据与边界

证据目录 `.tmp/dancing-normal-20261202/`，命令、退出码、失败修复和产物指纹见 `source-manifest.json`。六组模型源差分通过；补集接入后仅重跑Spotlight/Waves两组，验证实际转换后的点包含、线段和孔洞轮廓，覆盖方形角落及全部safe列。实际DLL专项通过默认发现启用、区域、接管及无关动作保留、AOE与危险区计数、安全背景顺序、ModelState、FIFO、死亡、逆Seek和owner释放。

生产构建零错误、11个既有警告；本机客户端表核对全部源动作、Name/CFC/区域及三OID。全目录回归0次。使用SDK10.0.303，根SDK11和实机像素、移动未验。回放只规划绘制，不新增PR、遥控、原生动作或治疗执行，既有独立缺口保留。
