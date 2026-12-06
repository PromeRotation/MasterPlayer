using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Fates;

[MechanicScript("FATE：美丽的咒杀者——执行者", [1252],
    "masterplayer.fate.fatalallure", "1.0.0", "PromeRadar", "新月岛南征FATE执行者原生机制、动态圆场地与魅惑延迟清理。", DefaultEnabled = true)]
public sealed class FatalAllure : CrescentFateScript
{
    public FatalAllure() : base(0x47DF) { }
}
