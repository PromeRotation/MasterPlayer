using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻六根山·狮子王", [1155], "masterplayer.criterion.c021nshishio",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C021NShishio : BozjaScript
{
    public C021NShishio() : base(1155, "C021NShishio") { }
}
