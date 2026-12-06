using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 60层 — Ancestral Maliktender", [1286u], "promeradar.pt60", "1.0.1", "XSZ", "转格预判、双向针与十轮旋转针；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse60() : PilgrimsBossScript(60);
