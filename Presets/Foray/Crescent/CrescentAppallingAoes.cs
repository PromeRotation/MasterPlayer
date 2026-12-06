using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentAppallingAoes
{
    private sealed record Pending(int Key, uint Action, ulong Actor, GeometryTemplate? Shape,
        Vector3 Origin, float Rotation, DateTime Activation, bool Follow, bool Predicted = false, int Slot = -1);
    private static readonly GeometryTemplate Breath = new FanTemplate(50, 100 * MathF.PI / 180);
    private static readonly GeometryTemplate LargeCircle = new CircleTemplate(30);
    private static readonly GeometryTemplate Hammer = new CircleTemplate(8);
    private readonly List<Pending> pending = [];
    private readonly HashSet<uint> seen = [];
    private readonly HashSet<ulong> instructionSources = [];
    private DateTime firstActivation;
    private bool? circleFirst;
    private int instructionTethers;
    private int resolvedInstructions;
    private int serial;
    internal int NumCasts { get; private set; }

    private static (GeometryTemplate Shape, bool Location)? Config(uint action) => action switch
    {
        0xC271 or 0xC53B => (Breath, false),
        0xC273 => (LargeCircle, false),
        0xC53D => (new CircleTemplate(15), false),
        0xC280 => (new FanTemplate(40, MathF.PI), false),
        0xC282 => (Hammer, true),
        0xC285 => (new CircleTemplate(6), true),
        _ => null,
    };

    internal DateTime? InstructionActivation(int slot) => pending.FirstOrDefault(p => p.Slot == slot)?.Activation;

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var cast = actor.Cast!;
        var action = cast.ActionId;
        if (action is 0xC26D or 0xC26E)
        {
            pending.RemoveAll(p => p.Slot >= 0);
            instructionSources.Clear();
            instructionTethers = resolvedInstructions = 0;
            circleFirst = action == 0xC26E ? null : true;
            firstActivation = activation;
            return;
        }
        if (Config(action) is not { } config || cast.EffectSeen || activation <= now) return;
        if (action is 0xC271 or 0xC273)
        {
            if (circleFirst == null)
            {
                circleFirst = action == 0xC273;
                firstActivation = activation;
                for (var i = 0; i < pending.Count; ++i)
                {
                    var p = pending[i];
                    if (p.Slot < 0) continue;
                    var circle = circleFirst == (p.Slot % 2 == 0);
                    pending[i] = p with { Action = circle ? 0xC273u : 0xC271u,
                        Shape = circle ? LargeCircle : Breath, Activation = activation.AddSeconds(4.5d * p.Slot) };
                }
            }
            var index = Earliest(true);
            if (index >= 0)
            {
                pending[index] = pending[index] with { Action = action, Actor = actor.Actor.Id,
                    Shape = config.Shape, Origin = actor.Actor.Position, Rotation = cast.Rotation ?? 0,
                    Activation = activation, Follow = true, Predicted = false };
                return;
            }
        }
        pending.RemoveAll(p => p.Action == action && p.Actor == actor.Actor.Id);
        pending.Add(new(++serial, action, actor.Actor.Id, config.Shape,
            config.Location ? cast.Location with { Y = 0 } : actor.Actor.Position,
            cast.Rotation ?? 0, activation, !config.Location));
    }

    internal void Finish(ulong actor, ReplayCast cast)
    {
        if (cast.EffectSeen && cast.ActionId is not (0xC271 or 0xC273))
            pending.RemoveAll(p => p.Action == cast.ActionId && p.Actor == actor);
    }

    internal void Tether(BozjaActor actor, uint tether)
    {
        if (tether != 0xE || actor.Actor.Oid != 0x4D90 || firstActivation == default
            || instructionTethers >= 4 || !instructionSources.Add(actor.Actor.Id)) return;
        var slot = instructionTethers++;
        var circle = circleFirst is { } first && first == (slot % 2 == 0);
        uint action = 0;
        GeometryTemplate? shape = null;
        if (circleFirst != null)
        {
            action = circle ? 0xC273u : 0xC271u;
            shape = circle ? LargeCircle : Breath;
        }
        pending.Add(new(++serial, action, actor.Actor.Id, shape, actor.Actor.Position, actor.Actor.Rotation,
            firstActivation.AddSeconds(4.5d * slot), true, true, slot));
    }

    internal void Effect(BozjaActor actor, uint action, uint sequence, float rotation)
    {
        if (action is 0xC278 or 0xC279 or 0xC27A)
        {
            var index = pending.FindIndex(p => p.Predicted && p.Actor == actor.Actor.Id);
            if (index < 0) return;
            var distance = action == 0xC278 ? 40f : 20f * MathF.Sqrt(2);
            var origin = actor.Actor.Position + new Vector3(MathF.Sin(rotation), 0, MathF.Cos(rotation)) * distance;
            var delta = new Vector3(807, 0, -562) - origin;
            pending[index] = pending[index] with { Origin = origin, Rotation = MathF.Atan2(delta.X, delta.Z), Follow = false };
            return;
        }
        if (Config(action) == null || sequence != 0 && !seen.Add(sequence)) return;
        var removed = pending.RemoveAll(p => p.Action == action && p.Actor == actor.Actor.Id);
        if (action is 0xC271 or 0xC273)
        {
            var index = Earliest(false);
            if (removed == 0 && index >= 0) pending.RemoveAt(index);
            ++resolvedInstructions;
        }
        ++NumCasts;
    }

    private int Earliest(bool predictedOnly)
    {
        var result = -1;
        for (var i = 0; i < pending.Count; ++i)
            if (pending[i].Slot >= 0 && (!predictedOnly || pending[i].Predicted)
                && (result < 0 || pending[i].Activation < pending[result].Activation)) result = i;
        return result;
    }

    internal void Destroy(ulong actor) => pending.RemoveAll(p => p.Actor == actor);
    internal void Prune(DateTime now) => pending.RemoveAll(p => now > p.Activation.AddSeconds(2d));

    internal void Update(CrescentChainSchedule schedule, Vector3 center, DateTime now)
    {
        for (var i = 0; i < pending.Count; ++i)
        {
            var p = pending[i];
            if (p.Slot < 0) continue;
            var kind = schedule.KindOf(p.Actor);
            var position = schedule.PositionOf(p.Actor);
            if (kind == 0 && position == null) continue;
            var follow = p.Follow && !(schedule.Reverse && schedule.SwapDone);
            var origin = position ?? p.Origin;
            var shape = kind == 0xC273 ? LargeCircle : kind == 0xC271 ? Breath : p.Shape;
            var rotation = p.Rotation;
            if (!follow && kind == 0xC271)
                rotation = MathF.Atan2(center.X - origin.X, center.Z - origin.Z);
            pending[i] = p with { Action = kind == 0 ? p.Action : kind, Shape = shape,
                Origin = origin, Rotation = rotation, Follow = follow };
        }
        Prune(now);
    }

    internal IEnumerable<(int Key, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool Danger, bool Risky)>
        Views(CrescentChainSchedule schedule, IReadOnlyDictionary<ulong, BozjaActor> actors, DateTime now, bool navigation)
    {
        Prune(now);
        var ordered = pending.Where(p => p.Shape != null).OrderBy(p => p.Activation).ToArray();
        var deadline = DateTime.MinValue;
        if (ordered.Length > 0)
            deadline = ordered[0].Activation.AddSeconds(!navigation && ordered[0].Action == 0xC282 ? 1.25d : .25d);
        var shown = 0;
        foreach (var p in ordered)
        {
            var origin = p.Origin;
            var rotation = p.Rotation;
            if (p.Follow && actors.TryGetValue(p.Actor, out var actor))
            {
                origin = actor.Actor.Position;
                rotation = actor.Actor.Rotation;
            }
            var risky = p.Activation <= deadline;
            var danger = risky;
            if (navigation)
            {
                if (p.Slot >= 0 && resolvedInstructions < 3) continue;
                risky |= p.Slot >= 0;
                if (!risky && !ReferenceEquals(p.Shape, Hammer) && !ReferenceEquals(p.Shape, Breath)
                    && !ReferenceEquals(p.Shape, LargeCircle)) continue;
            }
            else if (p.Slot >= 0)
            {
                if (schedule.Reverse && !schedule.SwapDone || shown >= 2) continue;
                danger = shown == 0;
                risky = danger && resolvedInstructions >= 3;
                ++shown;
            }
            yield return (p.Key, p.Shape!, origin, rotation, p.Activation, danger, risky);
        }
    }
}
