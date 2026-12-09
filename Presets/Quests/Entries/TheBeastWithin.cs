using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("The Beast Within", [329], "masterplayer.quest.the-beast-within", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：0x5F3 显式优先级 -1，其余保留基础优先级。", DefaultEnabled = true)]
public sealed class TheBeastWithin() : QuestTargetScript(329);
