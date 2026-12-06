using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentBladeCapsuleTemplate(Vector3 Origin, Vector2 Direction) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        var t = (x - Origin.X) * Direction.X + (z - Origin.Z) * Direction.Y;
        t = t < 0 ? 0 : t > 8 ? 8 : t;
        var px = x - (Origin.X + t * Direction.X);
        var pz = z - (Origin.Z + t * Direction.Y);
        return MathF.Sqrt(px * px + pz * pz) - 4.5f;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentBladeCapsuleGeometry(this, position.Y);
}
