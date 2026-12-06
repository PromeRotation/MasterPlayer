using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record AzeymaWardTemplate(Vector3 Origin, float Direction) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float Distance(float x, float z)
    {
        var (sin, cos) = Math.SinCos(Direction);
        var px = x - Origin.X;
        var pz = z - Origin.Z;
        var along = px * (float)sin + pz * (float)cos;
        var side = px * (float)cos + pz * -(float)sin;
        var front = along - 2;
        var back = -along - 1;
        var left = side - 1;
        var right = -side - 1;
        var parallel = front > back ? front : back;
        var orthogonal = left > right ? left : right;
        return parallel > orthogonal ? -parallel : -orthogonal;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new AzeymaWardGeometry(this, position);
}
