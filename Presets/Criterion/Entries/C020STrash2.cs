using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻六根山·第二组杂兵", [1156], "masterplayer.criterion.c020strash2",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源整包生命周期", DefaultEnabled = true)]
public sealed class C020STrash2 : BozjaScript
{
    public C020STrash2() : base(1156, "C020STrash2") { }
}
