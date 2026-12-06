using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 40层 — Forgiven Naivety", [1284u], "promeradar.pt40", "1.0.0", "XSZ", "内外圈、连续圆形与连续击退落点；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse40() : PilgrimsBossScript(40);
