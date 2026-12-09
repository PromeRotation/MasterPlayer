using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("飞翔吧，前往维尔利特！ 目标系统", [925], "masterplayer.quest.guidancesystem", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class GuidanceSystem() : BozjaScript(925, "GuidanceSystem");
