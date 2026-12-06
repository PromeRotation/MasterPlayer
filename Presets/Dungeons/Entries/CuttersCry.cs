using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("流沙迷宫樵鸣洞", [1303u], "masterplayer.dungeon.cutters-cry", "1.0.0", "XSZ",
    "三场原始场地、沙虫七段沙柱及吸引后爆炸、奇美拉内外圈和追踪雷球。", DefaultEnabled = true)]
public sealed class CuttersCry() : DungeonScript(1303);
