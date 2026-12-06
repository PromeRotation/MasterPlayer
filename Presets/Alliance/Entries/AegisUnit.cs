using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("人偶军事基地·813P：装备据点防卫装置", [917], "masterplayer.alliance.aegisunit", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class AegisUnit : BozjaScript
{
    public AegisUnit() : base(917, "A21AegisUnit") { }
}
