using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("新月岛血之魔之塔：力之隐者", [1252], "masterplayer.foray.forked.blood.sanguinerecluse", "1.0.0", "PromeRadar",
    note: "新月岛血之魔之塔力之隐者原生机制，死宣仅作文本提示。", DefaultEnabled = true)]
public sealed class ForkedBloodSanguineRecluse() : BozjaScript(1252, "FTB0SanguineRecluse");
