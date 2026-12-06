using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("究极神兵破坏作战", [1048u], "masterplayer.trial.porta-decumana", "1.0.0", "XSZ",
    "究极神兵两阶段：护盾禁攻、蛮神组合、击退与抗击退、分摊分散、炮台优先避让和吸球。", DefaultEnabled = true)]
public sealed class PortaDecumana() : DungeonScript(1048);
