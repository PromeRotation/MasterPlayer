using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("青龙镇魂战", [824u], "masterplayer.trial.seiryu", "1.0.0", "XSZ",
    "式神连线、直线分摊、阴阳蛇眼、塔、分散与两类击退。", DefaultEnabled = true)]
public sealed class Seiryu() : DungeonScript(824);
