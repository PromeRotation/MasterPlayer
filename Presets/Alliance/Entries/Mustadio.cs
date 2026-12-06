using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("瓯博讷修道院·姆斯塔迪奥", [826], "masterplayer.alliance.mustadio", "1.0.0", "PromeRadar",
    note: "迁移源实际激活的八个组件；源模块仍为WIP。", DefaultEnabled = true)]
public sealed class Mustadio : BozjaScript
{
    public Mustadio() : base(826, "A31Mustadio") { }
}
