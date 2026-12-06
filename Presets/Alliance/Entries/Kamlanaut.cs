using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("桑多利亚：第二巡行3·卡姆拉纳特", [1304], "masterplayer.alliance.kamlanaut",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《桑多利亚：第二巡行》Boss 3 卡姆拉纳特", DefaultEnabled = true)]
public sealed class Kamlanaut() : BozjaScript(1304, "A23Kamlanaut");
