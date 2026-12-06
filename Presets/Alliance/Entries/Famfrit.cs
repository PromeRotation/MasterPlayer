using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("封闭圣塔黎铎拉纳大灯塔·暗黑之云法姆弗里特", [776], "masterplayer.alliance.famfrit", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class Famfrit : BozjaScript
{
    public Famfrit() : base(776, "A21Famfrit") { }
}
