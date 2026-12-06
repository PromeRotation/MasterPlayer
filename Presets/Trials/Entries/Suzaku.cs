using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("朱雀镇魂战", [810u], "masterplayer.trial.suzaku", "1.0.0", "XSZ",
    "连续读条、击退轨迹及赤热击结束后的圆环场地。", DefaultEnabled = true)]
public sealed class Suzaku() : DungeonScript(810);
