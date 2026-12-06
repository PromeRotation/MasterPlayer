using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("影之国·斯卡哈", [627], "masterplayer.alliance.scathach", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class Scathach : BozjaScript
{
    public Scathach() : base(627, "A34Scathach") { }
}
