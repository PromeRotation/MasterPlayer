using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻希拉狄哈水道·第一组杂兵", [1076], "masterplayer.criterion.c010strash1",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源整包生命周期", DefaultEnabled = true)]
public sealed class C010STrash1 : BozjaScript
{
    public C010STrash1() : base(1076, "C010STrash1") { }
}
