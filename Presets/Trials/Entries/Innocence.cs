using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("无瑕灵君歼灭战", [846u], "masterplayer.trial.innocence", "1.0.0", "XSZ",
    "双阶段、连续旋转扇环、视线、水塔、直线分摊与引导。", DefaultEnabled = true)]
public sealed class Innocence() : DungeonScript(846);
