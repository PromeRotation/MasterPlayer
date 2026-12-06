using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Trials;

[MechanicScript("阿修罗歼灭战", [1136u], "masterplayer.trial.asura", "1.0.0", "XSZ",
    "六连斩时序、幻影爆炸、脸谱、万象、脉轮与地图缩场。", DefaultEnabled = true)]
public sealed class Asura() : DungeonScript(1136);
