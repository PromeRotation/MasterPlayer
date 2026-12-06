using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行3·亚历山大", [1368], "masterplayer.alliance.alexander",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《温达斯：第三巡行》Boss 3 巨神重现 亚历山大", DefaultEnabled = true)]
public sealed class AlexanderA32() : BozjaScript(1368, "A32Alexander");
