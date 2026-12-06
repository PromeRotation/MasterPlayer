using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("泽莲尼娅歼灭战", [1270u], "masterplayer.trial.zelenia", "1.0.0", "XSZ",
    "六扇区传导、雷法FIFO、震击与四连分摊、条带、环形场地及击退站位。", DefaultEnabled = true)]
public sealed class Zelenia() : DungeonScript(1270);
