using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Raids;

[MechanicScript("欧米茄时空狭缝 德尔塔幻境3", [693], "masterplayer.raid.halicarnassus.normal",
    "1.0.0", "PromeRadar", note: "原生读条范围、女王之舞与职业棋盘", DefaultEnabled = true)]
public sealed class HalicarnassusNormal() : DungeonScript(693);
