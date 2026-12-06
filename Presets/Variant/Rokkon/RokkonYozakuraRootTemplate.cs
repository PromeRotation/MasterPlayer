using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RokkonYozakuraRootTemplate(Vector3 Center) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Rectangle;

    internal float Distance(float x, float z)
    {
        // Source SDRect keeps the first endpoint as origin; centering the SDF
        // changes float cancellation even for this axis-aligned rectangle.
        var dx = x - (Center.X + 19);
        var dz = z - Center.Z;
        var along = dx * -1 + dz * 0;
        var side = dx * 0 + dz;
        var front = along - 38;
        var back = -along;
        var left = side - 20;
        var right = -side - 20;
        var parallel = front > back ? front : back;
        var perpendicular = left > right ? left : right;
        return parallel > perpendicular ? parallel : perpendicular;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new RectangleGeometry(Center with { Y = position.Y }, 0, 38, 40);
}
