using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedSwordTurn
{
    private readonly List<(ulong Actor, Vector3 Destination, DateTime CastEnd, SuperiorFlightAoe Aoe)> flying = [];
    internal IEnumerable<SuperiorFlightAoe> Displayed => flying.Select(f => f.Aoe);
    internal int NumCasts { get; private set; }

    private static (float Inner, float Outer, float Angle, bool Clockwise) Parameters(uint action) => action switch
    {
        49563 => (8.5f, 13.5f, 90, true),
        49565 => (18.5f, 24, 90, true),
        49566 => (8.5f, 13.5f, 90, false),
        49568 => (18.5f, 24, 90, false),
        49571 => (18.5f, 24, 78, true),
        49572 => (8.5f, 13.5f, 67.5f, false),
        49574 => (18.5f, 24, 78, false),
        49569 => (8.5f, 13.5f, 67.5f, true),
        _ => default,
    };

    internal void Start(ulong actor, uint action, Vector3 position, Vector3 location, DateTime activation, Vector3 center)
    {
        var p = Parameters(action);
        if (p.Angle == 0) return;
        flying.RemoveAll(f => f.Actor == actor);
        var delta = position - center;
        var half = p.Angle * (MathF.PI / 180) * .5f;
        var rotation = MathF.Atan2(delta.X, delta.Z) + (p.Clockwise ? -half : half);
        flying.Add((actor, location, activation,
            new(new PtDonutSectorTemplate(p.Inner, p.Outer, 2 * half), center, rotation, activation)));
    }

    internal void Update(DateTime now, IEnumerable<(ulong Actor, Vector3 Position, bool Dead)> swords)
    {
        var current = swords.ToArray();
        flying.RemoveAll(f => now > f.CastEnd.AddSeconds(3)
            || current.Any(s => s.Actor == f.Actor && !s.Dead && DistanceSquared(s.Position, f.Destination) <= 1));
    }

    internal void Resolve(ulong actor, uint action, DateTime now, IEnumerable<(ulong Actor, Vector3 Position, bool Dead)> swords)
    {
        if (Parameters(action).Angle == 0) return;
        var current = swords.ToArray();
        var index = flying.FindIndex(f => f.Actor == actor && (now > f.CastEnd.AddSeconds(3)
            || current.Any(s => s.Actor == actor && !s.Dead && DistanceSquared(s.Position, f.Destination) <= 1)));
        if (index >= 0) flying.RemoveAt(index);
    }

    internal void Effect(ulong actor, uint action, DateTime now, IEnumerable<(ulong Actor, Vector3 Position, bool Dead)> swords)
    {
        if (Parameters(action).Angle == 0) return;
        ++NumCasts;
        Resolve(actor, action, now, swords);
    }

    private static float DistanceSquared(Vector3 a, Vector3 b)
        => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z);
}
