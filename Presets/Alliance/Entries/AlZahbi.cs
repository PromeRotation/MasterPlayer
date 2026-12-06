using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行·白门杂兵", [1368], "masterplayer.alliance.alzahbi",
    "1.0.0", "PromeRadar", note: "原生战斗机制；按源保留地火及全杂兵结束条件", DefaultEnabled = true)]
public sealed class AlZahbi : BozjaScript
{
    public AlZahbi() : base(1368, "A31AlZahbi") { }
}
