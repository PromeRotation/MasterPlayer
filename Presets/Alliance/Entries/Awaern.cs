using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("温达斯：第三巡行·阿瓦·艾恩", [1368], "masterplayer.alliance.awaern",
    "1.0.0", "PromeRadar", note: "原生机制；保留源 Adds 优先级及两层敌人显示", DefaultEnabled = true)]
public sealed class Awaern : BozjaScript
{
    public Awaern() : base(1368, "A33Awaern") { }
}
