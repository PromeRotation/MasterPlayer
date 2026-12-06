using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Crescent;

[MechanicScript("魔之塔·剑舞者", [1346], "masterplayer.crescent.ftmn2sworddancer", "1.0.0", "PromeRadar",
    note: "普通魔之塔剑舞者原生机制。", DefaultEnabled = true)]
public sealed class ForkedNormalSword() : BozjaScript(1346, "FTMN2SwordDancer");
