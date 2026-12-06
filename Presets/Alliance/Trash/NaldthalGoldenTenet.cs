using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalGoldenTenet
{
    internal BozjaActor? Source { get; private set; }
    internal BozjaActor? Target { get; private set; }
    internal DateTime Activation { get; private set; }
    internal int NumCasts { get; private set; }
    internal bool Active => Source != null;
    private static readonly CircleTemplate shape = new(6);

    internal void Start(BozjaActor source, uint action, BozjaActor? target, DateTime activation)
    {
        if (action != 28955) return;
        Source = source;
        Target = target;
        Activation = activation;
    }

    // CastSharedTankbuster consumes by original source identity alone,
    // including a different action's Finish; its Effect counter is separate.
    internal void Finish(BozjaActor source)
    {
        if (ReferenceEquals(source, Source)) Source = Target = null;
    }

    internal void Effect(uint action)
    {
        if (action == 28955) ++NumCasts;
    }

    private static bool Tank(BozjaActor actor) => JobRoleHelper.IsTank(actor.Actor.ClassJob);

    private static IEnumerable<(int Slot, BozjaActor Actor)> Alive(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
        => members.Where(p => p.Slot is >= 0 and < 64 && !p.Actor.Actor.Dead);

    private bool InAoe(BozjaActor actor)
    {
        if (Source == null || Target == null) return false;
        var delta = actor.Actor.Position - Target.Actor.Position;
        return delta.X * delta.X + delta.Z * delta.Z <= 36f;
    }

    internal IEnumerable<BozjaHint> Hints(BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Target == null) yield break;
        if (ReferenceEquals(viewer, Target))
            yield return new("Stack with other tanks or press invuln!", !Alive(members).Any(p =>
                !ReferenceEquals(p.Actor, viewer) && Tank(p.Actor) && InAoe(p.Actor)));
        else if (Tank(viewer)) yield return new("Stack with tank!", !InAoe(viewer));
        else yield return new("GTFO from tank!", InAoe(viewer));
    }

    internal IEnumerable<BozjaZone> Navigation(BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Source == null || Target == null) yield break;
        if (!ReferenceEquals(viewer, Target))
        {
            if (Tank(viewer))
                yield return new("naldthal/golden/join", "GoldenTenet", Activation, null, default, 0,
                    Join: [Target.Actor.Position], JoinRadius: 6);
            else
                yield return new("naldthal/golden/avoid", "GoldenTenet", Activation, shape, Target.Actor.Position, Target.Actor.Rotation);
        }
        else
        {
            foreach (var (_, actor) in Alive(members))
                if (!Tank(actor) && !ReferenceEquals(actor, Target))
                    yield return new($"naldthal/golden/avoid/{actor.Actor.Id}", "GoldenTenet", Activation, shape, actor.Actor.Position, 0);
        }
    }

    internal IEnumerable<BozjaDamage> Damage(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        if (Source == null) yield break;
        ulong mask = 0;
        foreach (var (slot, actor) in Alive(members))
            if (Tank(actor)) mask |= 1UL << slot;
        if (mask != 0) yield return new(mask, Activation, "Tankbuster");
    }

    internal void Clear()
    {
        Source = Target = null;
        Activation = default;
        NumCasts = 0;
    }
}
