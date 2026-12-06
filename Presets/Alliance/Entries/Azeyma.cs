using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("灿烂神域阿格莱亚：阿泽玛", [1054], "masterplayer.alliance.azeyma", "1.0.0", "PromeRadar",
    note: "十四组件原生机制、动态场地与完整事件时间线。", DefaultEnabled = true)]
public sealed class Azeyma : BozjaScript
{
    public Azeyma() : base(1054, "A13Azeyma") { }
}
