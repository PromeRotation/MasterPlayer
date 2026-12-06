using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻阿罗阿罗岛·凯图嘟凯", [1179], "masterplayer.criterion.c031nketuduke",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C031NKetuduke : BozjaScript
{
    public C031NKetuduke() : base(1179, "C031NKetuduke") { }
}
