using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.HeavenOnHigh;

[MechanicScript("天之御柱 50层 Boss", [773u], "masterplayer.hoh.50", "1.0.0", "XSZ",
    "牛头原生读条、PR凝视、持续虚无圈及独立精确场地，仅接管首领。", DefaultEnabled = true)]
public sealed class HeavenOnHigh50() : DungeonScript(773);
