using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.PilgrimsTraverse;

// This is a landing constraint, not the damaging footprint. No filled preview.
internal sealed class PtKnockbackGeometry(PtKnockbackTemplate template) : GeometryShape(template.Arena.Position)
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon)
    {
        var landing = template.Landing(point);
        return !template.Arena.Contains(landing, -MathF.Abs(epsilon))
            || template.LandingAllowed?.Contains(landing, -MathF.Abs(epsilon)) == false
            || template.LandingDangers?.Any(s => s.Contains(landing, epsilon)) == true;
    }
    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon)
        => DisplacementGeometryHelper.IntersectsSampledSegment(this, start, end, epsilon);
    public override GeometryBounds GetBounds() => template.Arena.GetBounds();
    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
}
