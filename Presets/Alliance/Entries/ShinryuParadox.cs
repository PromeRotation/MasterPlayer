using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行4·神龙", [1368], "masterplayer.alliance.shinryu-paradox",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《温达斯：第三巡行》Boss 4 异界神龙", DefaultEnabled = true)]
public sealed class ShinryuParadox() : BozjaScript(1368, "A35ShinryuParadox");
