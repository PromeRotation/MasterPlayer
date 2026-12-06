using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 10层 — Ornamental Leafman", [1281u], "promeradar.pt10", "1.0.2", "XSZ", "场地边界、树篱、压花连跳与小怪分散；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse10() : PilgrimsBossScript(10);
