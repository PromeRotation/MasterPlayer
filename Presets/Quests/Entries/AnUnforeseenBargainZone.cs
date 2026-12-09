using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Quests;

[MechanicScript("一块面包的交易（区域凝视）", [1120], "masterplayer.quest.an-unforeseen-bargain-zone", "1.0.0", "PromeRadar",
    "MP 原生任务区域机制：敌方咏唱心魔（33042）时输出 45 度背对凝视朝向、图标预览与提示（省略 ZeroAI 自动循环与脱战自动前行）。", DefaultEnabled = true)]
public sealed class AnUnforeseenBargainZone : AnUnforeseenBargainZoneScript;
