using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentGustGeometry(CrescentGustTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Center with { Y = y }, 32);
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 0)
        => exterior.Contains(point, epsilon) && template.SourceDistance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var ox = start.X + (double)template.Displacement.X - Position.X;
        var oz = start.Z + (double)template.Displacement.Z - Position.Z;
        var bx = (double)start.X - Position.X;
        var bz = (double)start.Z - Position.Z;
        var cuts = new List<double> { 0, 1 };
        cuts.AddRange(CompoundKnockbackGeometry.Roots([ox * ox + oz * oz - 484, 2 * (ox * dx + oz * dz), dx * dx + dz * dz]));
        cuts.AddRange(CompoundKnockbackGeometry.Roots([bx * bx + bz * bz - (32d + epsilon) * (32d + epsilon),
            2 * (bx * dx + bz * dz), dx * dx + dz * dz]));
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5d)) return true;
        return false;
        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => GeometryGridSampler.Sample(Position, 32, template.SourceDistance)
            .SelectMany(shape => shape.GetContours(segments)).ToArray();
}
