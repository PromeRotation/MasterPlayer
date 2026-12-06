using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HaloneTetrapagos
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly CircleTemplate circle = new(10), circlePredict = new(8);
    private static readonly DonutTemplate donut = new(10, 30), donutPredict = new(12, 30);
    private static readonly FanTemplate cone = new(30, 2 * (90f * (MathF.PI / 180f)));

    internal IEnumerable<SuperiorFlightAoe> Visible() => Aoes.Take(3);

    internal void Update()
    {
        if (Aoes.Count > 1) Aoes[0].Danger = true;
    }

    // Activation is the caller's raw NPC remaining clock plus 7.3d.
    // Actor rotation is deliberately distinct from packet/cast rotation.
    internal void Start(uint action, Vector3 location, float actorRotation, DateTime activation)
    {
        GeometryTemplate? shape = action switch
        {
            32070 => circle,
            32071 => donut,
            32072 or 32073 => cone,
            _ => null,
        };
        if (shape == null) return;
        var origin = location with { Y = 0 };
        if (Aoes.Count > 0)
        {
            var previous = Aoes[^1].Shape;
            var beforePrevious = Aoes.Count > 1 ? Aoes[^2].Shape : null;
            if (ReferenceEquals(shape, cone) && (ReferenceEquals(previous, cone) || ReferenceEquals(beforePrevious, cone)))
            {
                var (sin, cos) = Math.SinCos(actorRotation);
                origin += 3f * new Vector3((float)sin, 0, (float)cos);
            }
            else if (ReferenceEquals(shape, circle) && (ReferenceEquals(previous, donut) || ReferenceEquals(beforePrevious, donut)))
                shape = circlePredict;
            else if (ReferenceEquals(shape, donut) && (ReferenceEquals(previous, circle) || ReferenceEquals(beforePrevious, circle)))
                shape = donutPredict;
        }
        Aoes.Add(new(shape, origin, actorRotation, activation));
    }

    internal void Finish(uint action, Vector3 location)
    {
        if (action is not (32078 or 32079 or 32080 or 32081)) return;
        ++NumCasts;
        if (Aoes.Count == 0) return;
        var removed = Aoes[0].Shape;
        Aoes.RemoveAt(0);
        for (var i = 0; i < Aoes.Count; ++i)
        {
            var aoe = Aoes[i];
            GeometryTemplate? repaired = null;
            if (ReferenceEquals(removed, circle) && ReferenceEquals(aoe.Shape, donutPredict))
                repaired = donut;
            else if (ReferenceEquals(removed, donut) && ReferenceEquals(aoe.Shape, circlePredict))
                repaired = circle;
            if (repaired != null)
            {
                Aoes[i] = new(repaired, aoe.Origin, aoe.Rotation, aoe.Activation, aoe.Risky) { Danger = aoe.Danger };
                return;
            }
            if (ReferenceEquals(removed, cone) && ReferenceEquals(aoe.Shape, cone))
            {
                Aoes[i] = new(cone, location with { Y = 0 }, aoe.Rotation, aoe.Activation, aoe.Risky) { Danger = aoe.Danger };
                return;
            }
        }
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
