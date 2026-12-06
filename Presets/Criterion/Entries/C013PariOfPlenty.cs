using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻商客奇谭·火仙女佩莉", [1317], "masterplayer.criterion.c013pariofplenty",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C013PariOfPlenty : BozjaScript
{
    public C013PariOfPlenty() : base(1317, "C013PariOfPlenty") { }
}
