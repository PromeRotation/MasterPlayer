using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("保镖歼灭战", [806u], "masterplayer.trial.yojimbo", "1.0.0", "XSZ",
    "龙头连续范围、分身标记、缩小集合、铁锁救援、冲锋及多段劈海斩。", DefaultEnabled = true)]
public sealed class Yojimbo() : DungeonScript(806);
