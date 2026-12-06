using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("哈迪斯歼灭战", [847u], "masterplayer.trial.hades", "1.0.0", "XSZ",
    "多阶段连续判定、监牢禁攻与接近、破碎信仰、末日塔及连线引导。", DefaultEnabled = true)]
public sealed class Hades() : DungeonScript(847);
