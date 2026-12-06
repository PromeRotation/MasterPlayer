using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Fates;

[MechanicScript("FATE：自怨自艾的歌手——伊阿姆柏", [1346],
    "masterplayer.fate.inconstantgardener", "1.0.0", "PromeRadar",
    "原生FATE战斗机制、花种爆裂预测、强制移动预瞄与停手/落点导航。", DefaultEnabled = true)]
public sealed class InconstantGardener : CrescentFateScript
{
    public InconstantGardener() : base(0x4C41) { }
}
