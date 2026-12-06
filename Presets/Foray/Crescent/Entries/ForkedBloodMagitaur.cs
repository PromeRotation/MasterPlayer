using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("新月岛血之魔之塔：魔陶洛斯", [1252], "masterplayer.foray.forked.blood.magitaur", "1.0.0", "PromeRadar",
    note: "新月岛血之魔之塔魔陶洛斯原生机制。", DefaultEnabled = true)]
public sealed class ForkedBloodMagitaur() : BozjaScript(1252, "FTB4Magitaur");
