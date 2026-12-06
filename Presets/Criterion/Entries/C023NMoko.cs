using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻六根山·怨灵猛虎", [1155], "masterplayer.criterion.c023nmoko",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C023NMoko : BozjaScript
{
    public C023NMoko() : base(1155, "C023NMoko") { }
}
