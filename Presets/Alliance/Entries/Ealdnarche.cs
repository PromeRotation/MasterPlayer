using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("桑多利亚：第二巡行4·埃尔德纳修", [1304], "masterplayer.alliance.ealdnarche",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《桑多利亚：第二巡行》Boss 4 埃尔德纳修", DefaultEnabled = true)]
public sealed class Ealdnarche() : BozjaScript(1304, "A24Ealdnarche");
