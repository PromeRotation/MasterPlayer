using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SanDoriaRectKnockbackTemplate(
    Vector3 Center,
    Vector3 Direction,
    float HalfWidth,
    float HalfHeight) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SanDoriaRectKnockbackGeometry(this, position.Y);

    internal bool Contains(float x, float z)
    {
        var tx = x + Direction.X;
        var tz = z + Direction.Z;
        return MathF.Abs(tx - Center.X) > HalfWidth || MathF.Abs(tz - Center.Z) > HalfHeight;
    }

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;
}
