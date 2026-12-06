using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("须佐之男歼灭战", [674u], "masterplayer.trial.susano", "1.0.0", "XSZ",
    "独立海割读条、八秒图标分摊、双坦直线死刑、击退落点与雷球显示。", DefaultEnabled = true)]
public sealed class Susano() : DungeonScript(674);
