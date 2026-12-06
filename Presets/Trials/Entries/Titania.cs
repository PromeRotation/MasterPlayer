using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("缇坦妮雅歼灭战", [845u], "masterplayer.trial.titania", "1.0.0", "XSZ",
    "水塔、火焰分摊、根系生长、动态引导及击退安全环。", DefaultEnabled = true)]
public sealed class Titania() : DungeonScript(845);
