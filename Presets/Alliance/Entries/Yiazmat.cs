using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("封闭圣塔黎铎拉纳大灯塔·鬼龙雅兹玛特", [776], "masterplayer.alliance.yiazmat", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class Yiazmat : BozjaScript
{
    public Yiazmat() : base(776, "A24Yiazmat") { }
}
