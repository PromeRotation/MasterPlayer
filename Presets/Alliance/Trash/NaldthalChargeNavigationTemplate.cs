using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record NaldthalChargeNavigationTemplate(NaldthalChargeLine[] Lines) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float Distance(float x, float z)
    {
        var inside = 0;
        var minimum = float.MaxValue;
        foreach (var line in Lines)
        {
            var distance = line.InvertedDistance(new(x, 0, z));
            if (distance >= 0) ++inside;
            var magnitude = Math.Abs(distance);
            if (magnitude < minimum) minimum = magnitude;
        }
        return inside == 1 ? minimum : -minimum;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new NaldthalChargeNavigationGeometry(this, position);
}
