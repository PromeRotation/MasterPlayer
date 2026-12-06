using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

[MechanicScript("复制工厂废墟·昂格士", [882], "masterplayer.alliance.engels", "1.0.0", "PromeRadar", DefaultEnabled = true)]
public sealed class Engels : BozjaScript
{
    public Engels() : base(882, "A13MarxEngels") { }
}
