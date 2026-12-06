using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ForkedCurseLandingTemplate(Vector3 Center, Vector3 Displacement,
    SuperiorFlightAoe[] Aoes) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float SourceDistance(float x, float z)
    {
        var projected = new Vector3(x, 0, z) + Displacement;
        if (!(MathF.Abs(projected.X - Center.X) <= 19.5f && MathF.Abs(projected.Z - Center.Z) <= 19.5f))
            return 0;
        return Aoes.Any(a => DungeonSourceGeometry.Contains(a.Shape, a.Origin, a.Rotation, projected)) ? 0 : 1;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new ForkedCurseLandingGeometry(this, position.Y);
}
