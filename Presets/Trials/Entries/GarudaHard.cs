using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("真迦楼罗讨伐战", [294u], "masterplayer.trial.garuda-hard", "1.0.0", "XSZ",
    "石柱视线、顺劈、风眼、旋风及绿线分身选敌。", DefaultEnabled = true)]
public sealed class GarudaHard() : DungeonScript(294);
