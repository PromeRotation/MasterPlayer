using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻六根山·铁鼠豪雷", [1156], "masterplayer.criterion.c022sgorai",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C022SGorai : BozjaScript
{
    public C022SGorai() : base(1156, "C022SGorai") { }
}
