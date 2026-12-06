using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentCrawlingDeath
{
    internal CrescentLockedAoeQueue Clawmarks { get; } = new(1d);
    internal List<SuperiorFlightAoe> Shadows { get; } = [];
    internal List<SuperiorFlightAoe> Crosshatch { get; } = [];
    internal IEnumerable<SuperiorFlightAoe> VisibleCrosshatch => Clawmarks.Pending.Count == 0 ? Crosshatch : [];
    private uint lastOid;
    private int wave;
    private static readonly GeometryTemplate cone = new FanTemplate(50, 2f * (45f * (MathF.PI / 180f)));

    internal void Created(BozjaActor actor, DateTime now)
    {
        var oid = actor.Actor.Oid;
        if (oid is not (0x46C6 or 0x46C7 or 0x46C8)) return;
        if (oid != lastOid)
        {
            if (lastOid != 0) ++wave;
            lastOid = oid;
        }
        var delay = wave switch { 0 => 6.7d, 1 => 8.7d, 2 => 10.8d, _ => 0 };
        if (delay != 0)
            Clawmarks.Add(actor.Actor.Id, RayRectangleTemplate.Symmetric(7, 60),
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, now.AddSeconds(delay));
    }

    internal void Start(uint action, Vector3 location, DateTime now, float remaining)
    {
        if (action is 41309 or 41310 or 41311) { lastOid = 0; wave = 0; }
        if (action is not (41324 or 41331 or 41323 or 41330)) return;
        float[] angles = [-90.004f, 89.999f, -.003f, 180f];
        for (var i = 0; i < 4; ++i)
        {
            var index = action is 41323 or 41330 ? 3 - i : i;
            Crosshatch.Add(new(cone, location with { Y = 0 }, angles[index] * (MathF.PI / 180f),
                now.AddSeconds(remaining + (i < 2 ? 0d : 2d)), i < 2) { Danger = i < 2 });
        }
    }

    internal void Animation(BozjaActor actor, uint state, DateTime now)
    {
        if (state == 0x00100020 && actor.Actor.Oid == 0x1EBCF0)
            Shadows.Add(new(cone, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                actor.Actor.Rotation, now.AddSeconds(Shadows.Count < 3 ? 8.1d : 10.6d)));
    }

    internal void Finish(uint action, ulong actor)
    {
        if (action is 41315 or 41316 or 41317) Clawmarks.Finish(actor);
    }

    internal void Effect(uint action)
    {
        if (action == 41327 && Shadows.Count != 0) Shadows.RemoveAt(0);
        if (action != 41325 || Crosshatch.Count == 0) return;
        var previous = Crosshatch.Count;
        Crosshatch.RemoveAt(0);
        if (previous == 3)
            for (var i = 0; i < 2; ++i) Crosshatch[i].Risky = true;
    }
}
