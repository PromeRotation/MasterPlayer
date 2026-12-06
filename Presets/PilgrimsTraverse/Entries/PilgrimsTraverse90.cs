using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 90层 — Malacoda", [1289u], "promeradar.pt90", "1.0.0", "XSZ", "菱形边界、270度扇形、光束与定向击退；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse90() : PilgrimsBossScript(90);
