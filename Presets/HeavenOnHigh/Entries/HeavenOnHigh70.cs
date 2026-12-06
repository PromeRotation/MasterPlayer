using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.HeavenOnHigh;

[MechanicScript("天之御柱 70层 Boss", [774u], "masterplayer.hoh.70", "1.0.0", "XSZ",
    "犬蛊双池槽、点名、动态冲锋和独立捕食诱导原生机制，保留楼层会话。", DefaultEnabled = true)]
public sealed class HeavenOnHigh70() : DungeonScript(774);
