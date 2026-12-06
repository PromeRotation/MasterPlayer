using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("沙斯塔夏浸蚀洞窟", [1036u], "masterplayer.dungeon.sastasha", "1.1.0", "XSZ",
    "Chopper、Denn：读条范围躲避、水纹与珊瑚开关提示。", DefaultEnabled = true)]
public sealed class Sastasha() : DungeonScript(1036);
