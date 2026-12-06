using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("瓯博讷修道院·雷神西德", [826], "masterplayer.alliance.thundergod", "1.0.0", "PromeRadar",
    note: "迁移源实际激活的HallowedBolt同心圆与原场地；源模块仍为WIP。", DefaultEnabled = true)]
public sealed class ThunderGod : BozjaScript
{
    public ThunderGod() : base(826, "A33ThunderGod") { }
}
