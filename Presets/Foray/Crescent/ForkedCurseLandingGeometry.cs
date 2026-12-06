using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedCurseLandingGeometry(ForkedCurseLandingTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => GeometryBounds.FromCenterRadius(Position, 32);
    public override bool Contains(Vector3 point, float epsilon = 0)
        => template.SourceDistance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        // The safe square is convex, so only landing AOEs can intersect a segment
        // whose two projected endpoints are inside it.
        foreach (var aoe in template.Aoes)
        {
            if (aoe.Shape is DonutTemplate donut)
            {
                // Source AOEs exclude the inner boundary, while the general
                // DonutGeometry includes it. Classify the analytic cut intervals
                // with the source predicate to preserve a tangent safe segment.
                var a = start + template.Displacement - aoe.Origin;
                var d = end - start;
                var r0 = (double)a.X * a.X + (double)a.Z * a.Z;
                var r1 = 2d * (a.X * (double)d.X + a.Z * (double)d.Z);
                var r2 = (double)d.X * d.X + (double)d.Z * d.Z;
                var cuts = new List<double> { 0, 1 };
                cuts.AddRange(CompoundKnockbackGeometry.Roots([r0 - (double)donut.InnerRadius * donut.InnerRadius, r1, r2]));
                cuts.AddRange(CompoundKnockbackGeometry.Roots([r0 - (double)donut.OuterRadius * donut.OuterRadius, r1, r2]));
                cuts.Sort();
                for (var i = 1; i < cuts.Count; ++i)
                    if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5)) return true;
                bool At(double t) => Contains(new(
                    (float)(start.X + d.X * t), y, (float)(start.Z + d.Z * t)), epsilon);
                continue;
            }
            if (aoe.Shape.Resolve(aoe.Origin with { Y = y }, aoe.Rotation, null)
                .IntersectsSegment(start + template.Displacement, end + template.Displacement, 0))
                return true;
        }
        return false;
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => GeometryGridSampler.Sample(Position, 32, template.SourceDistance)
            .SelectMany(g => g.GetContours(segments)).ToArray();
}
