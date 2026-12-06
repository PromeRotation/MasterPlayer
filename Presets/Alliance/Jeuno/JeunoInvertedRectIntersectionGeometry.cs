using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class JeunoInvertedRectIntersectionGeometry(JeunoInvertedRectIntersectionTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Center with { Y = y }, template.SampleRadius + 5f);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= GeometryGridSampler.Sample(Position, template.SampleRadius + 2f,
            (x, z) => template.Contains(x, z) ? 0f : 1f).SelectMany(s => s.GetContours(segments)).ToArray();
}
