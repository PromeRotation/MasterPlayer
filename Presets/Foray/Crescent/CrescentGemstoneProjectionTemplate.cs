using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentGemstoneProjectionTemplate(Vector3 Center, Vector3 Origin, float Rotation,
    float HalfWidth, Vector3? CircleOrigin = null) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float SourceDistance(float x, float z)
    {
        var point = new Vector3(x, 0, z);
        var first = point + 15f * CrescentGemstoneKnockbacks.AsideDirection(point, Origin, Rotation);
        if (!(MathF.Abs(first.X - Center.X) <= HalfWidth && MathF.Abs(first.Z - Center.Z) <= HalfWidth)) return 0;
        if (CircleOrigin is { } circle)
        {
            var away = first - circle;
            var length = MathF.Sqrt(away.X * away.X + away.Z * away.Z);
            var second = length == 0 ? first : first + 30f * (away * (1f / length));
            if (!(MathF.Abs(second.X - Center.X) <= HalfWidth && MathF.Abs(second.Z - Center.Z) <= HalfWidth)) return 0;
        }
        return 1;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentGemstoneProjectionGeometry(this, position.Y);
}
