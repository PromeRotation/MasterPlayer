using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Dungeons;

[MechanicScript("神灵圣域放浪神古神殿", [159u], "masterplayer.dungeon.wanderers-palace", "1.0.0", "XSZ",
    "三场首领场地、吸入接近身爆炸的连续预测、布丁点名风筝及冬贝利王优先级。", DefaultEnabled = true)]
public sealed class WanderersPalace() : DungeonScript(159);
