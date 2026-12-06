using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ByregotSpire(ByregotHammerCells cells)
{
    internal List<(ulong Source, SuperiorFlightAoe Aoe)> Casters { get; } = [];
    internal Vector3? Safespot { get; private set; }
    internal int NumCasts { get; private set; }
    private static readonly RayRectangleTemplate shape = RayRectangleTemplate.Symmetric(30, 50);

    internal IReadOnlyList<SuperiorFlightAoe> Visible() => Safespot == null ? Casters.Select(c => c.Aoe).ToArray() : [];

    internal float GoalScore(Vector3 point)
        => Safespot is { } spot && MathF.Abs(point.X - spot.X) <= 5 && MathF.Abs(point.Z - spot.Z) <= 5 ? 10 : 0;

    internal void Start(ulong source, uint action, Vector3 location, float rotation, DateTime activation, Vector3 primaryPosition)
    {
        if (action != 29040) return;
        Casters.Add((source, new(shape, location with { Y = 0 }, rotation, activation)));
        var first = Casters[0].Aoe;
        var geometry = first.Shape.Resolve(first.Origin, first.Rotation, null);
        var closest = float.MaxValue;
        for (var z = -2; z <= 2; ++z)
            for (var x = -2; x <= 2; ++x)
            {
                var center = ByregotHammerCells.CellCenter(x, z);
                var offset = cells.LineOffset[z + 2];
                var futureOutside = Math.Abs(x - offset - cells.LineMovement[z + 2]) > 1;
                var currentOutside = Math.Abs(x - offset) > 1;
                if (futureOutside || !currentOutside || geometry.Contains(center, 0)) continue;
                var delta = center - primaryPosition;
                var distance = delta.X * delta.X + delta.Z * delta.Z;
                if (distance < closest)
                {
                    closest = distance;
                    Safespot = center;
                }
            }
    }

    internal void Finish(ulong source, uint action)
    {
        if (action != 29040) return;
        var index = Casters.FindIndex(c => c.Source == source);
        if (index >= 0) Casters.RemoveAt(index);
    }

    internal void Effect(uint action)
    {
        if (action == 29040) ++NumCasts;
    }

    internal void Map() => Safespot = null;

    internal void Clear()
    {
        Casters.Clear();
        Safespot = null;
        NumCasts = 0;
    }
}
