using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("希望之炮台·杰克", [966], "masterplayer.alliance.knaveofhearts", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class KnaveOfHearts : BozjaScript
{
    public KnaveOfHearts() : base(966, "A31KnaveofHearts") { }
}
