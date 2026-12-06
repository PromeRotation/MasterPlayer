using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("异闻希拉狄哈水道·第一组杂兵", [1075], "masterplayer.criterion.c010ntrash1",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源整包生命周期", DefaultEnabled = true)]
public sealed class C010NTrash1 : BozjaScript
{
    public C010NTrash1() : base(1075, "C010NTrash1") { }
}
