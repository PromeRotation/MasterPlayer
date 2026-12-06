using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SilkieWashTemplate(Vector3 Center, Vector3 Displacement) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
        => MathF.Abs(x + Displacement.X - Center.X) <= 19 && MathF.Abs(z + Displacement.Z - Center.Z) <= 19 ? 1 : 0;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SilkieWashGeometry(this, position.Y);
}
