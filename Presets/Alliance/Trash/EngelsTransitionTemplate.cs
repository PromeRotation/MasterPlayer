using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// DemolishStructure draws a safe square but forbids its complement. Keep that
// navigation independent from the source's ordinary square Check used by hints.
internal sealed record EngelsTransitionTemplate : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Rectangle;
    internal static float Distance(float x, float z)
    {
        var p = EngelsCatalog.TransitionSpot;
        return -MathF.Max(MathF.Abs(z - p.Z) - 5, MathF.Abs(x - p.X) - 5);
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new RectangleGeometry(position, 0, 10, 10);

    internal static IEnumerable<IGeometryShape> Convert(Vector3 center, float radius)
        => [new EngelsTransitionGeometry(center, radius)];
}
