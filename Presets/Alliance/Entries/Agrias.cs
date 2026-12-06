using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("瓯博讷修道院·阿格莉亚丝", [826], "masterplayer.alliance.agrias", "1.0.0", "PromeRadar",
    note: "迁移源实际激活的四个组件；源模块仍为WIP。", DefaultEnabled = true)]
public sealed class Agrias : BozjaScript
{
    public Agrias() : base(826, "A32Agrias") { }
}
