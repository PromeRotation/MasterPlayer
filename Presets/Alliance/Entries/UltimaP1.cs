using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("瓯博讷修道院·圣天使阿尔蒂玛（一阶段）", [826], "masterplayer.alliance.ultimap1", "1.0.0", "PromeRadar",
    note: "迁移源实际激活的十三个组件；源模块仍为WIP。", DefaultEnabled = true)]
public sealed class UltimaP1 : BozjaScript
{
    public UltimaP1() : base(826, "A34UltimaP1") { }
}
