using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻六根山·怨灵猛虎", [1156], "masterplayer.criterion.c023smoko",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C023SMoko : BozjaScript
{
    public C023SMoko() : base(1156, "C023SMoko") { }
}
