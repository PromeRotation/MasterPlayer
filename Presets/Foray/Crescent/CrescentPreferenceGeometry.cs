using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

// Solver goal scoring calls Contains. Contours are a display-only sampling
// of that same predicate; no sampled polygon replaces the goal membership.
internal sealed class CrescentPreferenceGeometry(CrescentPreferenceTemplate preference, Vector3 center) : GeometryShape(center)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => GeometryBounds.FromCenterRadius(Position, preference.Radius);
    public override bool Contains(Vector3 point, float epsilon = 0) => preference.Check(point);
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => GeometryGridSampler.Sample(Position, preference.Radius,
            (x, z) => preference.Check(new(x, Position.Y, z)) ? -1 : 1)
            .SelectMany(g => g.GetContours(segments)).ToArray();
}
