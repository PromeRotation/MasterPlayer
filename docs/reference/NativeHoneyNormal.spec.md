# 普通轻量级2：蜂蜂小甜心

入口 `Presets/Raids/Entries/HoneyNormal.cs`，脚本 ID `masterplayer.raid.honeynormal`，区域1227、CFC987、Name12685、Primary OID422A。中心(100,100)、半径20。原生状态位于 `Presets/Raids/HoneyNormal/`，通过 `BozjaScript` 与公共门面输出；BMR只用于源码及测试oracle。

20个组件按源 TrivialPhase 顺序激活。普通施法、分组AOE、分摊和分散复用已验合同；参数、冷启动补播、锁点锁向、Finish、BlindingLove1仅前二危险色、HeartStruck3仅前八可见与隐藏晋升由本模块差分补足。

## 自定义状态

- SweetheartsN只由OID422C的timeline11D3追加原Actor引用，允许重复。Destroyed及37244 Effect各删首个原引用；死亡、时间流逝不清理。显示为当前位置及朝向的R1/长3胶囊；导航按固定顺序发布全部胶囊union（Now+1.5）与全部R1圆加场地中心Primary当前hitbox圆的union（默认钟）。显示条目使用独立ID，避免重复timeline相互覆盖。
- Splinter由37229 Effect的TargetPosition锁定R8，Now+5；任意来源37230 Finish清全部，37230 Effect不清。无位置时不猜测施法者位置，不添加TTL。
- HoneyBLive由37234 Start设置NPC剩余读条加8.3f；不再叠加Action额外时间。Finish、取消及超过预测时刻均不清，39550 Effect清理。只有提示与伤害诊断，无AOE导航。
- Fracture的37240塔半径4、人数1。每帧扫描存活主队的全部真实状态槽，SID3918/3919写入**紧凑数组下标**，保持源代码行为；塔人数、提示、显示、导航及伤害按原Party Slot消费。联盟及NPC参与通用塔统计，但不参与该主队扫描。每座新塔初始禁踩掩码为0，下一次Update才覆盖，不能立即继承已有塔的掩码。
- HoneyedBreeze由Icon230捕获当时Primary原引用及 `Find(targetID) ?? callbackActor`，锥40/半角15°，Now+5。任意37224 Effect删FIFO首项；Finish不清，Update只清Dead目标，不按销毁或TTL清理。显示和提示按ID分类，导航按原引用；伤害类型为Tankbuster。

## 离线证据与边界

证据目录 `.tmp/honey-normal-20261202/`，命令、退出码、失败原因与文件及DLL指纹见 `source-manifest.json`。模型使用真实源组件逐事件比较AOE、普通Check、导航SDF、钟、提示、伤害及队伍掩码；实际DLL专项覆盖默认发现、区域、接管、重复爱心显示及union导航、碎裂、塔、点名、死亡、逆Seek和owner释放。只运行本批及实际受影响的定向验证，全目录0次。

本机客户端表核对24动作及名称/CFC/区域/四OID；37234额外时间为5秒，37229及37237–37239为TargetArea，其余本批动作额外时间为0。该客户端数据不替代源组件的时钟合同。

SDK10.0.303离线验证；根SDK11、实机移动及最终游戏像素未验。回放只规划和绘制，不新增PR、原生动作、治疗或控制执行。既有独立迁移缺口不由本模块关闭。
