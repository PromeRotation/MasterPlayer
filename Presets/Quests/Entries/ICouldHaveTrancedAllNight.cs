using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("I Could Have Tranced All Night", [502], "masterplayer.quest.i-could-have-tranced-all-night", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：其他合法敌人优先级 1，0x1321 优先级 0。", DefaultEnabled = true)]
public sealed class ICouldHaveTrancedAllNight() : QuestTargetScript(502);
