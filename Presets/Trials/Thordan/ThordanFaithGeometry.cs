using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Dungeons;

// Navigation uses the source landing predicate; no raster state enters the model.
internal sealed class ThordanFaithGeometry(ThordanDisplacement movement) : GeometryShape(default)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        var landing = movement.Landing(point);
        return landing.X * landing.X + landing.Z * landing.Z > 18 * 18;
    }
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
        => DisplacementGeometryHelper.IntersectsSampledSegment(this, start, end, epsilon);
    public override GeometryBounds GetBounds() => GeometryBounds.FromCenterRadius(default, 24);
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
}
