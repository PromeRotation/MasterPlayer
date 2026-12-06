using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("失落之都拉巴纳斯塔·背德皇帝马提乌斯", [734], "masterplayer.alliance.mateus", "1.0.0", "PromeRadar",
    note: "十一激活组件；气泡 Sprint 请求保留为诊断意图。", DefaultEnabled = true)]
public sealed class Mateus : BozjaScript
{
    public Mateus() : base(734, "A11Mateus") { }
}
