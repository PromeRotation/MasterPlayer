using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("喜悦神域欧芙洛绪涅：梅茵菲娜", [1118], "masterplayer.alliance.menphina", "1.0.0", "PromeRadar",
    note: "十五类原生机制与源事件时间线；保留月光之吻原目标、组合顺劈及月轮清表差异。", DefaultEnabled = true)]
public sealed class Menphina : BozjaScript
{
    public Menphina() : base(1118, "A24Menphina") { }
}
