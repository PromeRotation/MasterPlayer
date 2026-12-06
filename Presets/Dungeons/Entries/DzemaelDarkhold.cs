using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("山中战线泽梅尔要塞", [1330u], "masterplayer.dungeon.dzemael", "1.0.0", "XSZ",
    "三场重制首领场地、分批辅助体暗物质、长射线及无敌首领精确禁攻与水晶选敌。", DefaultEnabled = true)]
public sealed class DzemaelDarkhold() : DungeonScript(1330);
