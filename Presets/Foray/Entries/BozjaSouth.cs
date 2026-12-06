using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Foray;

[MechanicScript("南方博兹雅战线·守夜、地生人、恐惧妖犬、皮里福尔、阿克巴巴、爱国者、达因斯莱瓦、耶鲁、奇尔维尼克、火焰百夫队与魔导劳工X式", [920], "masterplayer.foray.bozja.south",
    "1.16.0", "PromeRadar", note: "十一CE、四场攻城战与三项遭遇战共一百五十七组件原生机制、地雷、塔、分摊、浮游炮、诱导、凝视、视线遮挡、延迟伤害、数学塔与强制行军", DefaultEnabled = true)]
public sealed class BozjaSouth : BozjaScript;
