using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("月读歼灭战", [778u], "masterplayer.trial.tsukuyomi", "1.0.0", "XSZ",
    "连续座敷游扇、黄泉之枪引导、直线与圆形分摊、月相三层换边及幻影优先级。", DefaultEnabled = true)]
public sealed class Tsukuyomi() : DungeonScript(778);
