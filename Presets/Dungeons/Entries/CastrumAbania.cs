using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("巨炮要塞帝国白山堡", [1145u], "masterplayer.dungeon.castrum-abania", "1.0.0", "XSZ",
    "Magna Roader、Subject Number XXIV、Inferno：多辅助体范围、分摊、塔、引导、连线、点名与击退落点规划。", DefaultEnabled = true)]
public sealed class CastrumAbania() : CastrumAbaniaScript;
