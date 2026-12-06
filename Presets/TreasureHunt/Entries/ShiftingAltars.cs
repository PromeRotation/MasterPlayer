using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.TreasureHunt;

[MechanicScript("乌兹奈宝物运河神殿·原生首领", [794u], "masterplayer.treasure.shifting-altars", "1.0.0", "XSZ",
    "Hati、Altar Mandragora、The Great Gold Whisker：真实结束、延迟死刑、奖励怪顺序及精确场地。", DefaultEnabled = true)]
public sealed class ShiftingAltars() : DungeonScript(794);
