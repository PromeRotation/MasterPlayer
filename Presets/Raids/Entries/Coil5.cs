using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Raids;

[MechanicScript("巴哈姆特大迷宫 邂逅之章5", [245u], "masterplayer.raid.coil5", "1.0.0", "XSZ",
    "原生双塔尼亚：拘束装置阶段、火球火牢、六次俯冲、蛇群、以太失控、旋风骑士与孵化液体地狱。", DefaultEnabled = true)]
public sealed class Coil5() : CoilScript(245);
