using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("影之国·虚空死亡凝视", [627], "masterplayer.alliance.deathgazehollow", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class DeathgazeHollow : BozjaScript
{
    public DeathgazeHollow() : base(627, "A31DeathgazeHollow") { }
}
