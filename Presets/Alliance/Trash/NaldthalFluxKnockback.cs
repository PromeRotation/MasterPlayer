using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalFluxKnockback(NaldthalFortuneFlux? order)
{
    internal IEnumerable<(Vector3 Origin, float Distance, DateTime Activation)> Active()
    {
        if (order == null) yield break;
        foreach (var value in order.Mechanics.Skip(order.NumComplete))
            if (value.Mechanic == NaldthalFluxMechanic.Knockback)
                yield return (value.Origin, 30, value.Activation);
    }

    internal IEnumerable<BozjaZone> Navigation(Func<DateTime, bool> isImmune)
    {
        if (order == null) yield break;
        for (var i = order.NumComplete; i < order.Mechanics.Count; ++i)
        {
            var value = order.Mechanics[i];
            if (value.Mechanic != NaldthalFluxMechanic.Knockback || isImmune(value.Activation)) continue;
            yield return new($"naldthal/flux/shelter/{i}", "FortuneFluxKnockback", value.Activation,
                new NaldthalFluxShelterTemplate(value.Origin, value.Rotation + 180f * (MathF.PI / 180f)), value.Origin, 0);
            for (var j = order.NumComplete; j < order.Mechanics.Count; ++j)
            {
                var aoe = order.Mechanics[j];
                if (aoe.Mechanic != NaldthalFluxMechanic.AOE) continue;
                var dx = value.Origin.X - aoe.Origin.X;
                var dz = value.Origin.Z - aoe.Origin.Z;
                var length = MathF.Sqrt(dx * dx + dz * dz);
                // Source Asin is deliberately unclamped, including coincident
                // or nearby sources. Preserve NaN and let conversion omit it.
                var halfAngle = (float)Math.Asin(20f / length);
                yield return new($"naldthal/flux/avoid/{i}/{j}", "FortuneFluxKnockback", value.Activation.AddSeconds(1d),
                    new FanTemplate(100, halfAngle * 2), value.Origin, MathF.Atan2(dx, dz));
            }
            yield break;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> Movements(Vector3 start, Func<DateTime, bool> isImmune)
    {
        var from = start with { Y = 0 };
        foreach (var source in Active())
        {
            if (isImmune(source.Activation)) continue;
            var delta = from - source.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (!(length > 0f)) continue;
            var to = from + 30f * (delta * (1f / length));
            yield return (from, to);
            from = to;
        }
    }
}
