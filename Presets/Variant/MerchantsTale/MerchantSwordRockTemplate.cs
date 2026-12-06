using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record MerchantSwordRockTemplate(Vector3 Center, Vector3 Origin, bool Pull) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        var point = new Vector2(x, z);
        var origin = new Vector2(Origin.X, Origin.Z);
        var delta = Pull ? origin - point : point - origin;
        var length = delta.Length();
        var direction = length > 0 ? delta * (1f / length) : default;
        var projected = point + (Pull ? MathF.Min(length, 20) : 20) * direction;
        var dx = projected.X - Center.X;
        var dz = projected.Y - Center.Z;
        return !(dx * dx + dz * dz <= 6.25f) || !Pull && !(MathF.Abs(dx) <= 20 && MathF.Abs(dz) <= 20) ? 0 : 1;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Swordmaster knockback uses sampled forbidden navigation.");
}
