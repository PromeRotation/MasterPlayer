using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("Fortune Favors the Bole", [473], "masterplayer.quest.fortune-favors-the-bole", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：战斗中 0x10D0 优先级 1、其他战斗中敌人优先级 0，非战斗保留基础优先级。", DefaultEnabled = true)]
public sealed class FortuneFavorsTheBole() : QuestTargetScript(473);
