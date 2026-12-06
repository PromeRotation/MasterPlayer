using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MerchantObjectsStripTemplate(Vector3 Center, float Angle, float Front, float Back, float HalfWidth) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Rectangle;

    internal float Distance(float x, float z)
    {
        var dx = x - Center.X;
        var dz = z - Center.Z;
        var dirX = (float)Math.Sin(Angle);
        var dirZ = (float)Math.Cos(Angle);
        var along = dx * dirX + dz * dirZ;
        var side = dx * dirZ - dz * dirX;
        var front = along - Front;
        var back = -along - Back;
        var left = side - HalfWidth;
        var right = -side - HalfWidth;
        var parallel = front > back ? front : back;
        var perpendicular = left > right ? left : right;
        return parallel > perpendicular ? parallel : perpendicular;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        var direction = new Vector3((float)Math.Sin(Angle), 0, (float)Math.Cos(Angle));
        return new RectangleGeometry((Center + direction * ((Front - Back) * .5f)) with { Y = position.Y },
            Angle, HalfWidth * 2, Front + Back);
    }
}
