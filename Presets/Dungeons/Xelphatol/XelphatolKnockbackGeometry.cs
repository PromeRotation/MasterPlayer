using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed class XelphatolKnockbackGeometry(XelphatolKnockbackTemplate template) : GeometryShape(template.Arena.Position)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        var landing = XelphatolKnockback.Landing(template.Arena, template.Origin, point, template.Hitbox);
        return !template.Arena.Contains(landing, 0)
            || template.Whirlwinds.Any(w => Vector2.DistanceSquared(new(w.X, w.Z), new(landing.X, landing.Z)) <= 36);
    }
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
        => DisplacementGeometryHelper.IntersectsSampledSegment(this, start, end, epsilon);
    public override GeometryBounds GetBounds() => template.Arena.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
}
