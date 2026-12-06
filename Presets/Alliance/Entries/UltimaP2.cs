using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("瓯博讷修道院·圣天使阿尔蒂玛（二阶段）", [826], "masterplayer.alliance.ultimap2", "1.0.0", "PromeRadar",
    note: "迁移源最终激活的十一个组件与灾变状态；源模块仍为WIP。", DefaultEnabled = true)]
public sealed class UltimaP2 : BozjaScript
{
    public UltimaP2() : base(826, "A35UltimaP2") { }
}
