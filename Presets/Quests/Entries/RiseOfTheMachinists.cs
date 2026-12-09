using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("Rise of the Machinists", [489], "masterplayer.quest.rise-of-the-machinists", "1.0.0", "PromeRadar",
    "MP 原生任务选敌：优先击杀攻击泰达尔（0x1158）的敌人（优先级 5），保留基础仇恨与 Pointless 保护。", DefaultEnabled = true)]
public sealed class RiseOfTheMachinists : RiseOfTheMachinistsScript;
