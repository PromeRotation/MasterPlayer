using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("新月岛血之魔之塔：恶魔板", [1252], "masterplayer.foray.forked.blood.demontablet", "1.0.0", "PromeRadar",
    note: "新月岛血之魔之塔恶魔板原生机制，黑暗防御驱散仅作文本提示与诊断。", DefaultEnabled = true)]
public sealed class ForkedBloodDemonTablet() : BozjaScript(1252, "FTB1DemonTablet");
