using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("封闭圣塔黎铎拉纳大灯塔·魔人贝利亚斯", [776], "masterplayer.alliance.belias", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class Belias : BozjaScript
{
    public Belias() : base(776, "A22Belias") { }
}
