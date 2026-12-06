using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("新月岛血之魔之塔：大理石龙", [1252], "masterplayer.foray.forked.blood.marbledragon", "1.0.0", "PromeRadar",
    note: "新月岛血之魔之塔大理石龙原生机制，脆弱降低驱散仅作文本提示与诊断。", DefaultEnabled = true)]
public sealed class ForkedBloodMarbleDragon() : BozjaScript(1252, "FTB3MarbleDragon");
