using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻阿罗阿罗岛·拉拉鲁", [1180], "masterplayer.criterion.c032slala",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C032SLala : BozjaScript
{
    public C032SLala() : base(1180, "C032SLala") { }
}
