using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MerchantDaryaWaveTemplate(Vector3 Center, Vector3 Direction, Vector3[] Balls) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal bool Check(Vector3 point)
    {
        var projected = point + Direction;
        return MathF.Abs(projected.X - Center.X) > 20 || MathF.Abs(projected.Z - Center.Z) > 20
            || Balls.Any(p => (projected.X - p.X) * (projected.X - p.X) + (projected.Z - p.Z) * (projected.Z - p.Z) <= 25);
    }

    internal float Distance(float x, float z) => Check(new(x, 0, z)) ? 0 : 1;

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new MerchantDaryaWaveGeometry(this, position.Y);
}
