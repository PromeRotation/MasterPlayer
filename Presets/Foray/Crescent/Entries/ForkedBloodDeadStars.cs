using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("新月岛血之魔之塔：星头三兄弟", [1252], "masterplayer.foray.forked.blood.deadstars", "1.0.0", "PromeRadar",
    note: "新月岛血之魔之塔星头三兄弟原生机制。", DefaultEnabled = true)]
public sealed class ForkedBloodDeadStars() : BozjaScript(1252, "FTB2DeadStars");
