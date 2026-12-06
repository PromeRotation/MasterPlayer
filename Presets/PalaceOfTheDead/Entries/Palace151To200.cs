using MasterPlayer.Mechanics.PalaceOfTheDead;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.PalaceOfTheDead;

[MechanicScript("死者宫殿 151–200层", [603u, 604u, 605u, 606u, 607u], "promeradar.potd151-200", "1.0.0", "XSZ",
    "MP 原生道中范围、视线、打断、反伤及160/170/180/190层Boss机制；ARR与离线回放只绘制和规划", DefaultEnabled = true)]
public sealed class Palace151To200 : PalaceScript;
