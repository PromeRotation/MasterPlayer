using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentWebPath
{
    private static readonly Vector2[] known =
    [
        new(195, -136), new(170, -111), new(145, -136), new(170, -161),
        new(152.25f, -118.25f), new(187.75f, -153.75f), new(187.75f, -118.25f), new(152.25f, -153.75f),
    ];
    private readonly List<ulong> chain = [];
    private readonly List<ulong> order = [];
    private readonly List<Vector2> snapshots = [];
    private readonly List<Vector2> lastPositions = [];
    private readonly List<DateTime> stopSince = [];
    private readonly List<(Vector2 Position, int Precision)> landing = [];
    private readonly List<float> nextCheckSq = [];
    private readonly Dictionary<int, (Vector2 Start, Vector2 End, SuperiorFlightAoe Aoe)> views = [];
    private bool active;
    private DateTime castStart;
    private DateTime firstActivation;
    private Vector2 bossStart;
    private int settled;
    private int startedSegments;

    internal void Start(BozjaActor caster, IEnumerable<BozjaActor> daughters,
        IReadOnlyDictionary<ulong, BozjaActor> actors, DateTime now, DateTime activation)
    {
        if (caster.Cast!.EffectSeen) return;
        active = true;
        castStart = now;
        firstActivation = activation;
        bossStart = XZ(caster.Actor.Position);
        settled = startedSegments = 0;
        order.Clear();
        snapshots.Clear();
        landing.Clear();
        lastPositions.Clear();
        stopSince.Clear();
        views.Clear();
        // The source retains the old checkpoint prefix across casts.
        foreach (var id in chain)
            if (actors.TryGetValue(id, out var daughter) && !daughter.Destroyed && !daughter.Actor.Dead)
                Add(daughter);
        if (order.Count == 0)
            foreach (var daughter in daughters.OrderBy(a => a.Actor.Id))
                if (!daughter.Destroyed && !daughter.Actor.Dead) Add(daughter);
    }

    private void Add(BozjaActor daughter)
    {
        var position = XZ(daughter.Actor.Position);
        order.Add(daughter.Actor.Id);
        snapshots.Add(position);
        landing.Add((position, 0));
        lastPositions.Add(position);
        stopSince.Add(default);
        nextCheckSq.Add(4);
    }

    internal void Update(IReadOnlyDictionary<ulong, BozjaActor> actors, Vector3 center, DateTime now)
    {
        if (!active || now < castStart.AddSeconds(.5d)) return;
        for (var i = 0; i < landing.Count; ++i)
        {
            if (i >= order.Count || !actors.TryGetValue(order[i], out var daughter)
                || daughter.Destroyed || daughter.Actor.Dead) continue;
            var snapshot = snapshots[i];
            var current = XZ(daughter.Actor.Position);
            if (landing[i].Precision is 0 or 1)
            {
                var displacement = LengthSq(current - snapshot);
                if (displacement >= nextCheckSq[i])
                {
                    var point = Snap(current, snapshot, i);
                    var old = landing[i].Position;
                    if (LengthSq(point - old) > .5f)
                    {
                        var angle = MathF.Acos(Math.Clamp(Dot(Normalize(current - snapshot), Normalize(old - current)), -1, 1));
                        if (angle >= .1745f) landing[i] = (point, 1);
                    }
                    if (displacement < 25) nextCheckSq[i] = 25;
                    else if (displacement < 100) nextCheckSq[i] = 100;
                    else if (displacement < 225) nextCheckSq[i] = 225;
                    else nextCheckSq[i] = float.MaxValue;
                }
            }
            if (landing[i].Precision == 3) continue;
            if (MathF.Abs(MathF.Sqrt(LengthSq(current - XZ(center))) - 25) < .5f)
            {
                landing[i] = (current, 2);
                continue;
            }
            if (stopSince[i] == default)
            {
                lastPositions[i] = current;
                stopSince[i] = now;
            }
            else if (LengthSq(current - lastPositions[i]) < .01f)
            {
                if (now >= stopSince[i].AddSeconds(.3d)) landing[i] = (current, 2);
            }
            else
            {
                lastPositions[i] = current;
                stopSince[i] = now;
            }
        }
    }

    private Vector2 Snap(Vector2 current, Vector2 snapshot, int self)
    {
        var direction = Normalize(current - snapshot);
        var best = current;
        var bestAngle = float.MaxValue;
        foreach (var point in known)
        {
            var occupied = false;
            for (var j = 0; j < landing.Count; ++j)
                if (j != self && landing[j].Precision != 0 && LengthSq(point - landing[j].Position) < .5f)
                {
                    occupied = true;
                    break;
                }
            if (occupied) continue;
            var angle = MathF.Acos(Math.Clamp(Dot(direction, Normalize(point - current)), -1, 1));
            if (angle < bestAngle)
            {
                bestAngle = angle;
                best = point;
            }
        }
        return best;
    }

    internal void Finish(IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (active) Settle(0, actors);
    }

    internal void Effect(BozjaActor caster, uint action, ulong target, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        bool Daughter(ulong id) => actors.TryGetValue(id, out var actor) && actor.Actor.Oid == 0x4DFB;
        if (action == 0xC4C1)
        {
            var head = Daughter(caster.Actor.Id) ? caster.Actor.Id : target;
            if (Daughter(head) && !chain.Contains(head)) chain.Add(head);
        }
        if (action == 0xC4C2)
        {
            var sourceNew = Daughter(caster.Actor.Id) && !chain.Contains(caster.Actor.Id);
            var targetNew = Daughter(target) && !chain.Contains(target);
            if (sourceNew) chain.Add(caster.Actor.Id);
            if (targetNew)
            {
                var index = chain.IndexOf(caster.Actor.Id);
                if (index >= 0) chain.Insert(index + 1, target);
                else chain.Add(target);
            }
        }
        if (!active) return;
        if (action == 0xC4C3)
        {
            Settle(0, actors);
            startedSegments = Math.Max(startedSegments, 1);
        }
        if (action == 0xC4C4)
        {
            ++startedSegments;
            settled = Math.Max(settled, startedSegments - 1);
            Settle(startedSegments - 1, actors);
        }
        if (action == 0xC5F8) settled = Math.Min(settled + 1, landing.Count);
    }

    private void Settle(int index, IReadOnlyDictionary<ulong, BozjaActor> actors)
    {
        if (index >= 0 && index < landing.Count && index < order.Count
            && actors.TryGetValue(order[index], out var daughter))
            landing[index] = (XZ(daughter.Actor.Position), 3);
    }

    internal void Destroy(ulong id)
    {
        if (active && order.Contains(id)) active = false;
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        if (!active || landing.Count == 0 || now < castStart.AddSeconds(2d)
            || landing.All(p => p.Precision == 0)) yield break;
        for (var i = settled; i < landing.Count && i < settled + 3; ++i)
        {
            var start = i == 0 ? bossStart : landing[i - 1].Position;
            var direction = landing[i].Position - start;
            var lengthSq = LengthSq(direction);
            if (lengthSq < .01f) continue;
            var end = landing[i].Position;
            if (!views.TryGetValue(i, out var view) || view.Start != start || view.End != end)
            {
                view = (start, end, new(RayRectangleTemplate.Symmetric(20, MathF.Sqrt(lengthSq)),
                    new(start.X, 0, start.Y), MathF.Atan2(direction.X, direction.Y),
                    firstActivation.AddSeconds(i * 1.55d)));
                views[i] = view;
            }
            view.Aoe.Danger = i == settled;
            yield return view.Aoe;
        }
    }

    private static Vector2 XZ(Vector3 value) => new(value.X, value.Z);
    private static float LengthSq(Vector2 value) => value.X * value.X + value.Y * value.Y;
    private static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
    private static Vector2 Normalize(Vector2 value)
    {
        var length = MathF.Sqrt(LengthSq(value));
        return length > 0 ? value * (1f / length) : default;
    }
}
