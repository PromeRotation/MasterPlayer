using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("Violators Will Be Shot", [228], "masterplayer.quest.violators-will-be-shot", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：0x5AB 优先级 1，其余保留基础优先级。", DefaultEnabled = true)]
public sealed class ViolatorsWillBeShot() : QuestTargetScript(228);
