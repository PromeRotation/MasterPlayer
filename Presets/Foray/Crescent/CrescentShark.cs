using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentShark
{
    internal List<SuperiorFlightAoe> Tidal { get; } = [];
    internal List<SuperiorFlightAoe> Inner { get; } = [];
    internal List<SuperiorFlightAoe> Outer { get; } = [];
    internal int InnerCasts { get; private set; }
    internal int OuterCasts { get; private set; }
    private static readonly Vector3 center = new(-117, 0, -850);

    internal void Start(uint action, BozjaActor caster, DateTime now, float remaining)
    {
        if (action == 41723)
            Tidal.Add(new(new CircleTemplate(20), caster.Cast!.Location with { Y = 0 }, 0, now.AddSeconds(remaining)));
        if (action == 41686)
        {
            Inner.Clear(); Outer.Clear();
            InnerCasts = OuterCasts = 0;
        }
        if (action != 41687) return;
        var delta = caster.Actor.Position - center;
        var inside = delta.X * delta.X + delta.Z * delta.Z < 225f;
        var rotation = caster.Actor.Rotation;
        var (sin, cos) = Math.SinCos(rotation);
        var dot = -delta.Z * (float)sin + delta.X * (float)cos;
        var increment = (dot < 0 ? 1f : -1f) * ((inside ? 22.5f : 12.5f) * (MathF.PI / 180f));
        var count = inside ? 35 : 59;
        var interval = inside ? 1.2f : .8f;
        var list = inside ? Inner : Outer;
        for (var i = 0; i < count; ++i)
        {
            var angle = increment * i;
            var (s, c) = Math.SinCos(angle);
            var point = new Vector3(delta.X * (float)c + delta.Z * (float)s, 0,
                delta.Z * (float)c - delta.X * (float)s) + center;
            list.Add(new(new CircleTemplate(inside ? 4 : 5),
                DungeonEncounter.QuantizedDungeonPosition(point), 0, now.AddSeconds(remaining + (double)(interval * i))));
        }
    }

    internal void Teleport(Vector3 target, DateTime now)
        => Tidal.Add(new(new CircleTemplate(20), target with { Y = 0 }, 0, now.AddSeconds(Tidal.Count == 1 ? 8.7d : 9.9d)));

    internal void Finish(uint action)
    {
        if (Tidal.Count != 0 && action is 41723 or 41722) Tidal.RemoveAt(0);
    }

    internal void Effect(Vector3 casterPosition)
    {
        var delta = casterPosition - center;
        if (delta.X * delta.X + delta.Z * delta.Z < 225f)
        {
            if (++InnerCasts == 35) { Inner.Clear(); InnerCasts = 0; }
        }
        else if (++OuterCasts == 59) { Outer.Clear(); OuterCasts = 0; }
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(string component)
    {
        if (component == "TidalGuillotine")
        {
            if (Tidal.Count > 1) Tidal[0].Danger = true;
            return Tidal;
        }
        var inner = component == "OpenWaterInside";
        var list = inner ? Inner : Outer;
        var cursor = inner ? InnerCasts : OuterCasts;
        var maximum = inner ? 35 : 59;
        if (cursor >= list.Count) return [];
        if (cursor < maximum - 1) list[cursor].Danger = true;
        return list.Skip(cursor).Take(Math.Min(5, list.Count - cursor));
    }
}
