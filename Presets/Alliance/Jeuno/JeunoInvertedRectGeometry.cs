using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class JeunoInvertedRectGeometry(JeunoInvertedRectTemplate template, float y)
    : GeometryShape(template.Origin with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.Origin with { Y = y },
        MathF.Max(template.LenFront, template.LenBack) + template.HalfWidth + 10f);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= GeometryGridSampler.Sample(Position,
            MathF.Max(template.LenFront, template.LenBack) + template.HalfWidth,
            (x, z) => template.Contains(x, z) ? 0f : 1f).SelectMany(s => s.GetContours(segments)).ToArray();
}
