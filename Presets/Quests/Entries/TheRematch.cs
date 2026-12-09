using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("The Rematch", [257], "masterplayer.quest.the-rematch", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：0x52C 设为禁攻优先级 -4，其余保留基础优先级。", DefaultEnabled = true)]
public sealed class TheRematch() : QuestTargetScript(257);
