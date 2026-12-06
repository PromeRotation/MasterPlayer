using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MokoSpearTemplate(float Front, float Back, float HalfWidth = 2) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Rectangle;
    internal float Distance(Vector3 origin, float rotation, float x, float z)
    {
        var (sin, cos) = Math.SinCos(rotation);
        var along = (x - origin.X) * (float)sin + (z - origin.Z) * (float)cos;
        var side = (x - origin.X) * (float)cos - (z - origin.Z) * (float)sin;
        var front = along - Front;
        var back = -along - Back;
        var width = MathF.Abs(side) - HalfWidth;
        var depth = front > back ? front : back;
        return width > depth ? width : depth;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new MokoRectangleGeometry(this, position, rotation);
    internal IGeometryShape Display(Vector3 position, float rotation)
    {
        var (sin, cos) = Math.SinCos(rotation);
        return new RectangleGeometry(position + new Vector3((float)sin, 0, (float)cos) * ((Front - Back) / 2),
            rotation, HalfWidth * 2, Front + Back);
    }
}
