using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 20层 — Forgiven Emulation", [1282u], "promeradar.pt20", "1.0.1", "XSZ", "击退接四连圆、边缘诱导及生长树根；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse20() : PilgrimsBossScript(20);
