using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("In the Eyes of Gods and Men", [301], "masterplayer.quest.in-the-eyes-of-gods-and-men", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：0x6C4 优先级 1，0x6C9 显式优先级 -1，其余合法敌人优先级 0。", DefaultEnabled = true)]
public sealed class InTheEyesOfGodsAndMen() : QuestTargetScript(301);
