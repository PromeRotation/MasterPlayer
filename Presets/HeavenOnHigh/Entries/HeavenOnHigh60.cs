using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.HeavenOnHigh;

[MechanicScript("天之御柱 60层 Boss", [783u], "masterplayer.hoh.60", "1.0.0", "XSZ",
    "忍冬原生读条、杖创建环预测及真实结束，保留楼层机制。", DefaultEnabled = true)]
public sealed class HeavenOnHigh60() : DungeonScript(783);
