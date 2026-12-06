using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻商客奇谭·人鱼达莉娅", [1317], "masterplayer.criterion.c011daryatheseamaid",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C011DaryaTheSeaMaid : BozjaScript
{
    public C011DaryaTheSeaMaid() : base(1317, "C011DaryaTheSeaMaid") { }
}
