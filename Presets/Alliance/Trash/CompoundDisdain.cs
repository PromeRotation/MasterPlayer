using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CompoundDisdain
{
    internal List<(BozjaActor Target, DateTime Activation)> Stacks { get; } = [];
    internal BozjaActor? Target { get; private set; }
    internal int NumCasts { get; private set; }
    internal DateTime[] Activation { get; } = new DateTime[3];

    internal void Start(uint action, BozjaActor? target, DateTime activation)
    {
        if (action != 20891 || target == null) return;
        Stacks.Add((target, activation));
        Target = target;
        Activation[0] = activation;
        Activation[1] = activation.AddSeconds(1.2d);
        Activation[2] = activation.AddSeconds(1.4d);
        // A repeated Start replaces the knockback target/clock, not NumCasts.
    }

    internal void Effect(uint action)
    {
        if (action == 20893) Stacks.Clear();
        if (action is not (20891 or 20892 or 20893)) return;
        if (++NumCasts != 3) return;
        Target = null;
        NumCasts = 0;
    }

    internal void Update()
    {
        if (Stacks.Count != 0 && Stacks[0].Target.Actor.Dead) Stacks.Clear();
        if (Target?.Actor.Dead != true) return;
        Target = null;
        NumCasts = 0;
    }

    internal CompoundKnockback[] Knockbacks(BozjaActor viewer, BozjaActor? boss)
    {
        if (Target == null || !InCircle(viewer.Actor.Position, Target.Actor.Position, 6)) return [];
        if (boss == null) throw new NullReferenceException("ThreePartsDisdain requires the original Compound2P actor");
        var origin = boss.Actor.Position with { Y = 0 };
        var delta = Target.Actor.Position - origin;
        var direction = MathF.Atan2(delta.X, delta.Z);
        var count = 3 - NumCasts;
        var result = new CompoundKnockback[count];
        for (var i = 0; i < count; ++i)
            result[i] = new(origin, i != count - 1 ? 8 : 12, Activation[i], direction);
        return result;
    }

    internal void Clear()
    {
        Stacks.Clear();
        Target = null;
        NumCasts = 0;
        Array.Clear(Activation);
    }

    internal static bool InCircle(Vector3 point, Vector3 center, float radius)
    {
        var x = point.X - center.X;
        var z = point.Z - center.Z;
        return x * x + z * z <= radius * radius;
    }
}
