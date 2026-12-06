using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Foray;

[MechanicScript("巴尔德西昂兵武塔·奥兹玛原型", [827], "masterplayer.foray.baldesion.protoozma",
    "1.0.0", "PromeRadar", note: "形态转换、黑洞、流星、加速度炸弹与球体原生机制", DefaultEnabled = true)]
public sealed class BaldesionProtoOzma() : BozjaScript(827, "BA4ProtoOzma");
