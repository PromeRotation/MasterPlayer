using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Criterion;

[MechanicScript("零式异闻六根山·狮子王", [1156], "masterplayer.criterion.c021sshishio",
    "1.0.0", "PromeRadar", note: "原生机制与精确场地；按源时间轴与多状态组件", DefaultEnabled = true)]
public sealed class C021SShishio : BozjaScript
{
    public C021SShishio() : base(1156, "C021SShishio") { }
}
