using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻阿罗阿罗岛·凯图嘟凯", [1180], "masterplayer.criterion.c031sketuduke",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C031SKetuduke : BozjaScript
{
    public C031SKetuduke() : base(1180, "C031SKetuduke") { }
}
