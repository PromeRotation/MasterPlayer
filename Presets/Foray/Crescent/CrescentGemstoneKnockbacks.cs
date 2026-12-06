using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentGemstoneKnockbacks
{
    internal readonly record struct Aside(Vector3 Origin, Vector3 Circle, float Rotation, DateTime Activation, ulong Actor);
    internal List<CrescentDisplacement> Circles { get; } = [];
    internal List<Aside> Asides { get; } = [];
    private readonly List<Aside> pending = [];
    private static readonly GeometryTemplate circle = new CircleTemplate(60);
    internal static readonly GeometryTemplate AsideShape = RayRectangleTemplate.Symmetric(60, 40);
    internal int CircleCasts { get; private set; }
    internal int AsideCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime activation, bool circular)
    {
        var cast = actor.Cast!;
        if (circular)
        {
            if ((cast.ActionId & 0xFFFF) == 0xBCA0)
            {
                Circles.RemoveAll(source => source.Actor == actor.Actor.Id);
                Circles.Add(new(cast.Location, 30, activation.AddSeconds(6d), circle, cast.Rotation ?? 0, actor.Actor.Id));
            }
            return;
        }
        switch (cast.ActionId & 0xFFFF)
        {
            case 0xBCA1:
                pending.RemoveAll(source => source.Actor == actor.Actor.Id);
                pending.Add(new(actor.Actor.Position with { Y = 0 }, default, cast.Rotation ?? 0,
                    activation.AddSeconds(5.1d), actor.Actor.Id));
                break;
            case 0xBCA0:
                for (var i = pending.Count - 1; i >= 0; --i)
                {
                    var source = pending[i];
                    Asides.RemoveAll(old => old.Actor == source.Actor);
                    Asides.Add(source with { Circle = cast.Location });
                    pending.RemoveAt(i);
                }
                break;
        }
    }

    internal void Effect(uint action)
    {
        if ((action & 0xFFFF) == 0xC162)
        {
            Circles.Clear();
            ++CircleCasts;
        }
        if ((action & 0xFFFF) == 0xC163)
        {
            Asides.Clear();
            pending.Clear();
            ++AsideCasts;
        }
    }

    internal Aside? Paired(CrescentDisplacement circle)
    {
        foreach (var source in Asides)
            if (source.Activation < circle.Activation
                && MathF.Abs(source.Circle.X - circle.Origin.X) <= .5f
                && MathF.Abs(source.Circle.Z - circle.Origin.Z) <= .5f)
                return source;
        return null;
    }

    internal static Vector3 AsideDirection(Vector3 point, Vector3 origin, float rotation)
    {
        var (sin, cos) = Math.SinCos(rotation);
        var right = new Vector3(-(float)cos, 0, (float)sin);
        var delta = point - origin;
        return delta.X * right.X + delta.Z * right.Z >= 0 ? right : -right;
    }

    internal IEnumerable<CrescentDisplacement> AsideSources(Vector3 viewer)
        => Asides.Select(source => new CrescentDisplacement(source.Origin, 15, source.Activation, AsideShape,
            source.Rotation, source.Actor,
            Vector3.Dot(viewer - source.Origin, AsideDirection(source.Origin, source.Origin, source.Rotation)) >= 0 ? 4 : 3));

    internal void Destroyed(ulong actor)
    {
        // CircularKnockback deliberately has no OnActorDestroyed override.
        Asides.RemoveAll(source => source.Actor == actor);
        pending.RemoveAll(source => source.Actor == actor);
    }

    internal void Prune(DateTime now)
    {
        Circles.RemoveAll(source => now > source.Activation.AddSeconds(1d));
        Asides.RemoveAll(source => now > source.Activation.AddSeconds(1d));
        pending.RemoveAll(source => now > source.Activation.AddSeconds(1d));
    }
}
