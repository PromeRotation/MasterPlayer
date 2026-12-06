using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaleiaCircleKnockbackGeometry(ThaleiaCircleKnockbackTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Center with { Y = y }, template.SampleRadius);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f) => template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= GeometryGridSampler.Sample(Position, template.SampleRadius, template.Distance)
            .SelectMany(s => s.GetContours(segments)).ToArray();
}
