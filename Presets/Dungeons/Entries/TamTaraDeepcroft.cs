using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("塔姆塔拉墓园", [1037u], "masterplayer.dungeon.tamtara", "1.1.0", "XSZ",
    "Void Soulcounter 三段场地、Galvanth：读条范围躲避与小恶魔提示。", DefaultEnabled = true)]
public sealed class TamTaraDeepcroft() : DungeonScript(1037);
