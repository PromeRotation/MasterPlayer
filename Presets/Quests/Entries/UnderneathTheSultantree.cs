using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("Underneath the Sultantree", [270], "masterplayer.quest.underneath-the-sultantree", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：0x375 优先级 2，0x3A5 优先级 1，其余保留基础优先级。", DefaultEnabled = true)]
public sealed class UnderneathTheSultantree() : QuestTargetScript(270);
