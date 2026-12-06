using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("黎铎拉纳大灯塔·劳动七号", [776], "masterplayer.alliance.construct7", "1.0.0", "PromeRadar",
    note: "迁移源实际激活的八个组件与敌人绘图；源WIP未实现的算术机制不补造。", DefaultEnabled = true)]
public sealed class Construct7 : BozjaScript
{
    public Construct7() : base(776, "A23Construct7") { }
}
