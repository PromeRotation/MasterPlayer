using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentRouletteGrid
{
    private static readonly GeometryTemplate Center = new CircleTemplate(5.5f);
    private static readonly GeometryTemplate Inner = new PtDonutSectorTemplate(4.5f, 12.5f, 2f * (62f * (MathF.PI / 180f)));
    private static readonly GeometryTemplate Outer = new PtDonutSectorTemplate(11.5f, 20.5f, 2f * (69.5f * (MathF.PI / 180f)));
    private readonly HashSet<uint> seen = [];
    private readonly Dictionary<ulong, float> baseline = [];
    private float? innerDirection;
    private float? outerDirection;
    private DateTime activation;
    private int resolvedCells;
    private bool directionsFresh;
    internal bool Armed { get; private set; }
    internal int NumCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime finish, ulong primary, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (actor.Cast is { ActionId: 0xC27B, EffectSeen: false }) Arm(finish, primary, actors);
    }

    private void Arm(DateTime at, ulong primary, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        Armed = true;
        activation = at;
        resolvedCells = 0;
        seen.Clear();
        baseline.Clear();
        innerDirection = outerDirection = null;
        foreach (var offset in new ulong[] { 37, 38, 39, 40 })
            if (Helper(primary + offset, actors) is { } actor) baseline[actor.Actor.Id] = actor.Actor.Rotation;
        directionsFresh = false;
    }

    internal void Animation(BozjaActor actor, uint state)
    {
        if (actor.Actor.Oid == 0x1EC02B)
        {
            if ((state & 0xFFFF) == 0x20) innerDirection = actor.Actor.Rotation + MathF.PI / 3;
            else if ((state & 0xFFFF) == 0x10) innerDirection = actor.Actor.Rotation;
        }
        else if (actor.Actor.Oid == 0x1EC02C)
        {
            if ((state & 0xFFFF) == 0x10) outerDirection = actor.Actor.Rotation - MathF.PI / 4;
            else if ((state & 0xFFFF) == 0x20) outerDirection = actor.Actor.Rotation - MathF.PI / 2;
        }
    }

    internal void Effect(uint action, uint sequence, DateTime now, ulong primary, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (action == 0xC27B)
        {
            if (!Armed) Arm(now.AddSeconds(14.38d), primary, actors);
            return;
        }
        if (action is < 0xC27C or > 0xC27E || sequence != 0 && !seen.Add(sequence)) return;
        if (++resolvedCells >= 5) Clear();
        ++NumCasts;
    }

    private void Clear()
    {
        Armed = false;
        resolvedCells = 0;
        baseline.Clear();
        innerDirection = outerDirection = null;
        directionsFresh = false;
    }

    internal void Update(DateTime now)
    {
        if (Armed && now > activation.AddSeconds(1d)) Clear();
    }

    private static BozjaActor? Helper(ulong id, IReadOnlyDictionary<ulong, BozjaActor> actors)
        => actors.GetValueOrDefault(id) is { Actor.Oid: 0x233C } actor ? actor : null;

    internal IEnumerable<(int Key, GeometryTemplate Shape, float Rotation, DateTime Activation)> Views(
        DateTime now, ulong primary, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        Update(now);
        if (!Armed) yield break;
        yield return (0, Center, 0, activation);
        var helpers = new ulong[] { 37, 38, 39, 40 }.Select(offset => Helper(primary + offset, actors)).ToArray();
        if (helpers.Any(a => a == null)) yield break;
        if (innerDirection is { } inner && outerDirection is { } outer)
        {
            yield return (1, Inner, inner, activation);
            yield return (2, Inner, inner + MathF.PI, activation);
            yield return (3, Outer, outer, activation);
            yield return (4, Outer, outer + MathF.PI, activation);
            yield break;
        }
        if (!directionsFresh && baseline.Count == 4)
            directionsFresh = helpers.All(a => baseline.TryGetValue(a!.Actor.Id, out var angle)
                && MathF.Abs(MathF.IEEERemainder(a.Actor.Rotation - angle, MathF.Tau)) > MathF.PI / 180f);
        if (!directionsFresh) yield break;
        for (var i = 0; i < helpers.Length; ++i)
            yield return (i + 1, i < 2 ? Inner : Outer, helpers[i]!.Actor.Rotation, activation);
    }
}
