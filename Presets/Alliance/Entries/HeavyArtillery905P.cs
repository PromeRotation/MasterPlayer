using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("人偶军事基地·905P：装备重型陆战装置", [917], "masterplayer.alliance.heavyartillery905p", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class HeavyArtillery905P : BozjaScript
{
    public HeavyArtillery905P() : base(917, "A23HeavyArtilleryUnit") { }
}
