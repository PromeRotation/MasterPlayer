using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("桑多利亚：第二巡行2·阿尔蒂玛与欧米茄", [1304], "masterplayer.alliance.ultima-omega",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《桑多利亚：第二巡行》Boss 2 阿尔蒂玛与欧米茄", DefaultEnabled = true)]
public sealed class UltimaOmega() : BozjaScript(1304, "A22UltimaOmega");
