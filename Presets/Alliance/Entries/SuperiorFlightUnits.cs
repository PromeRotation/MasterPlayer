using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("人偶军事基地·724P：强化型飞行装置", [917], "masterplayer.alliance.superiorflightunits", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class SuperiorFlightUnits : BozjaScript
{
    public SuperiorFlightUnits() : base(917, "A22SuperiorFlightUnits") { }
}
