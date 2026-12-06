using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SuperiorFlightCenterTemplate(Vector3 Center) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
        => -MathF.Max(MathF.Abs(x - Center.X) - 2, MathF.Abs(z - Center.Z) - 40);

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        var rule = SuperiorFlightCatalog.Definition.Rules.Single(r => r.Component == "SlidingSwipe");
        var view = new BozjaCast(0, rule, null!, Center - Vector3.UnitZ * 40, 0, default)
            { ShapeOverride = RayRectangleTemplate.Symmetric(4, 80) };
        return new SuperiorFlightLineGeometry(new([view]), Center with { Y = position.Y }, SuperiorFlightCatalog.Definition.SampleRadius);
    }
}
