using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("灿烂神域阿格莱亚：比尔格", [1054], "masterplayer.alliance.byregot", "1.0.0", "PromeRadar",
    note: "十组件原生机制、锤子场地与完整时间线。", DefaultEnabled = true)]
public sealed class Byregot : BozjaScript
{
    public Byregot() : base(1054, "A11Byregot") { }
}
