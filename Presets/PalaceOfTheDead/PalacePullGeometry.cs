using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.PalaceOfTheDead;

internal sealed class PalacePullGeometry(PalacePullTemplate template) : GeometryShape(PalaceArena.Center)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
        => PalaceArena.Boundary.Contains(point, epsilon) && template.Puddles.All(p =>
            Vector2.DistanceSquared(new(point.X, point.Z), new(p.X, p.Z)) > template.Radius * template.Radius);
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
        => DisplacementGeometryHelper.IntersectsSampledSegment(this, start, end, epsilon);
    public override GeometryBounds GetBounds() => PalaceArena.Boundary.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
}
