using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("In Crimson It Began", [659], "masterplayer.quest.in-crimson-it-began", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：区域全部合法敌人优先级归零，保留 Pointless 保护。", DefaultEnabled = true)]
public sealed class InCrimsonItBegan() : QuestTargetScript(659);
