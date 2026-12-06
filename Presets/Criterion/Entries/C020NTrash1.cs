using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻六根山·第一组杂兵", [1155], "masterplayer.criterion.c020ntrash1",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源双阶段及整包生命周期", DefaultEnabled = true)]
public sealed class C020NTrash1 : BozjaScript
{
    public C020NTrash1() : base(1155, "C020NTrash1") { }
}
