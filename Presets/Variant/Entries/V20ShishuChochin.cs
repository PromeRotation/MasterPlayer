using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Variant;

[MechanicScript("六根山·紫州提灯", [1137], "masterplayer.variant.v20shishuchochin",
    "1.0.0", "PromeRadar", note: "原生机制与精确多边形场地；紫州提灯三盏灯笼位置及灯火扇形", DefaultEnabled = true)]
public sealed class V20ShishuChochin() : BozjaScript(1137, "V20ShishuChochin");
