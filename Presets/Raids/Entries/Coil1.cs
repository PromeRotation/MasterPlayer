using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Raids;

[MechanicScript("巴哈姆特大迷宫 邂逅之章1", [241u], "masterplayer.raid.coil1", "1.0.0", "XSZ",
    "原生 ADS 与卡杜凯乌斯：打断、连续范围、平台站位与跳边、软泥怪及分身血量分工。", DefaultEnabled = true)]
public sealed class Coil1() : CoilScript(241);
