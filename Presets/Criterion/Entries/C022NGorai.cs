using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻六根山·铁鼠豪雷", [1155], "masterplayer.criterion.c022ngorai",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C022NGorai : BozjaScript
{
    public C022NGorai() : base(1155, "C022NGorai") { }
}
