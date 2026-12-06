using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("灿烂神域阿格莱亚：纳尔札尔", [1054], "masterplayer.alliance.naldthal", "1.0.0", "PromeRadar",
    note: "十七组件原生机制、真实场地与事件时间线。", DefaultEnabled = true)]
public sealed class Naldthal : BozjaScript
{
    public Naldthal() : base(1054, "A14Naldthal") { }
}
