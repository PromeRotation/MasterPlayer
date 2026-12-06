using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("监狱废墟托托·拉克千狱", [1039u], "masterplayer.dungeon.totorak", "1.0.0", "XSZ",
    "Graffias 直线范围、爆炸茧、持续毒区及尾部/小怪选敌。", DefaultEnabled = true)]
public sealed class Totorak() : DungeonScript(1039);
