using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Foray;

[MechanicScript("零式女王古殿", [937], "masterplayer.foray.delubrum.savage",
    "1.0.1", "PromeRadar", note: "大兀、博兹雅幻灵及DRS1–DRS8原生机制；未迁首领保留既有机制模块", DefaultEnabled = true)]
public sealed class DelubrumSavage() : BozjaScript(937);
