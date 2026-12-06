using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("桑多利亚：第二巡行1·信仰之麒麟", [1304], "masterplayer.alliance.faithbound-kirin",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《桑多利亚：第二巡行》Boss 1 信仰之麒麟", DefaultEnabled = true)]
public sealed class FaithboundKirin() : BozjaScript(1304, "A21FaithboundKirin");
