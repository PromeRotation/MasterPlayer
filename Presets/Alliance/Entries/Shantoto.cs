using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行1·香托托", [1368], "masterplayer.alliance.shantoto",
    "1.0.0", "PromeRadar", note: "Dawntrail 24人团队副本《温达斯：第三巡行》Boss 1 恶魔香托托", DefaultEnabled = true)]
public sealed class Shantoto() : BozjaScript(1368, "A30Shantoto");
