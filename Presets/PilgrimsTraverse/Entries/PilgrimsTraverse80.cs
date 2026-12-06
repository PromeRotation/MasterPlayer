using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PilgrimsTraverse;

[MechanicScript("朝圣之路 80层 — Forgiven Profanity", [1288u], "promeradar.pt80", "1.0.1", "XSZ", "雷球连跳、终点爆炸、死亡扇形反转与移动层数；MP 原生机制", DefaultEnabled = true)]
public sealed class PilgrimsTraverse80() : PilgrimsBossScript(80);
