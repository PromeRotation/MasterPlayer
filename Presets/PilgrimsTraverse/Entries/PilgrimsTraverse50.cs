using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 50层 — Ogbunabali", [1285u], "promeradar.pt50", "1.0.0", "XSZ", "异形场地、精确流沙、缩场洞口与四连追击；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse50() : PilgrimsBossScript(50);
