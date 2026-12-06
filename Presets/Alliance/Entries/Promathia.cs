using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行5·普罗玛西亚", [1368], "masterplayer.alliance.promathia",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《温达斯：第三巡行》Boss 5 普罗玛西亚", DefaultEnabled = true)]
public sealed class Promathia() : BozjaScript(1368, "A34Promathia");
