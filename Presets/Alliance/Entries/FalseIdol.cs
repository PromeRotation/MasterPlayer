using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("希望之炮台：“塔”·伪造的神明", [966], "masterplayer.alliance.falseidol", "1.0.0", "PromeRadar",
    note: "两阶段十六组件；原生队列、动态场地与定向击退。", DefaultEnabled = true)]
public sealed class FalseIdol : BozjaScript
{
    public FalseIdol() : base(966, "A35FalseIdol") { }
}
