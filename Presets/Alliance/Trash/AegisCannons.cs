using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

// Each source component owns its queue and clear event. This state will be
// consumed by the Aegis encounter; no BossModule is used in production.
internal sealed class AegisCannons
{
    internal List<AegisCannonAoe> Beam { get; } = [];
    internal List<AegisCannonAoe> Collider { get; } = [];
    internal List<AegisCannonAoe> Refraction { get; } = [];
    internal List<AegisCannonAoe> Surface { get; } = [];
    internal int SurfaceCount { get; private set; }

    internal void Start(uint action, Vector3 location, float rotation, DateTime now, float npcRemaining)
    {
        if (action == 20595)
        {
            var at = now.AddSeconds(npcRemaining + .3d);
            Beam.Add(new(new FanTemplate(40, 2 * (15f * MathConstants.DegToRad)), location, rotation + -144f * MathConstants.DegToRad, at));
            Beam.Add(new(new FanTemplate(40, 2 * (30f * MathConstants.DegToRad)), location, rotation + 72f * MathConstants.DegToRad, at));
            Beam.Add(new(new FanTemplate(40, 2 * (30f * MathConstants.DegToRad)), location, rotation + 0, at));
            Beam.Add(new(new FanTemplate(40, 2 * (45f * MathConstants.DegToRad)), location, rotation + -72f * MathConstants.DegToRad, at));
            Beam.Add(new(new FanTemplate(40, 2 * (45f * MathConstants.DegToRad)), location, rotation + 144f * MathConstants.DegToRad, at));
            return;
        }
        float? colliderOffset = action switch { 20603 => -120f * MathConstants.DegToRad, 20604 => 0f, 20605 => 48f * MathConstants.DegToRad, _ => null };
        if (colliderOffset is { } co)
        {
            var at = now.AddSeconds(npcRemaining + .5d);
            for (var i = 0; i < 5; ++i)
                Collider.Add(new(new FanTemplate(40, 2 * (15f * MathConstants.DegToRad)), location, rotation + co + i * (72f * MathConstants.DegToRad), at));
            return;
        }
        float? refractionOffset = action switch { 20607 => -18f * MathConstants.DegToRad, 20608 => 18f * MathConstants.DegToRad, _ => null };
        if (refractionOffset is { } ro)
        {
            var at = now.AddSeconds(npcRemaining + .5d);
            for (var i = 0; i < 5; ++i)
                Refraction.Add(new(new FanTemplate(40, 2 * (18f * MathConstants.DegToRad)), location, rotation + ro + i * (72f * MathConstants.DegToRad), at));
        }
    }

    internal void Effect(uint action, Vector3 sourcePosition)
    {
        switch (action)
        {
            case 20596: Beam.Clear(); break;
            case 20606: Collider.Clear(); break;
            case 20609: Refraction.Clear(); break;
            case 20625:
                Surface.Add(new(new CircleTemplate(4), DungeonEncounter.QuantizedDungeonPosition(sourcePosition), 0, default));
                break;
            case 20626:
                // The equality uses the current total list length, including
                // locks appended after some hits. Empty-list hits still count.
                if (++SurfaceCount == 10 * Surface.Count)
                {
                    Surface.Clear();
                    SurfaceCount = 0;
                }
                break;
        }
    }

    internal void Clear()
    {
        Beam.Clear();
        Collider.Clear();
        Refraction.Clear();
        Surface.Clear();
        SurfaceCount = 0;
    }
}
