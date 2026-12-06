using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record WindurstSafeWallKnockbackTemplate(
    Vector3 Center,
    Vector3 Direction,
    WindurstSafeWall[] Walls,
    float DistanceValue) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new WindurstSafeWallKnockbackGeometry(this, position.Y);

    internal float Distance(float x, float z) => Contains(x, z) ? 0f : 1f;

    internal bool Contains(float x, float z)
    {
        var origin = new Vector3(x, 0f, z);
        for (var i = 0; i < Walls.Length; ++i)
        {
            ref readonly var wall = ref Walls[i];
            if (WindurstKnockbackHelper.RaySegment(origin, Direction, wall.Vertex1, wall.Vertex2) < DistanceValue)
                return false;
        }
        return true;
    }
}
