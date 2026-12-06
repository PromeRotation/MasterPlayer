using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("吉祥天女歼灭战", [719u], "masterplayer.trial.lakshmi", "1.0.0", "XSZ",
    "独立扇形与十字引导、八人分摊、任务技充能拿球与元气护盾、视线及击退。", DefaultEnabled = true)]
public sealed class Lakshmi() : DungeonScript(719);
