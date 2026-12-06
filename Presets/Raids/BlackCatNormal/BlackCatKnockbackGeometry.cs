using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BlackCatKnockbackGeometry(BlackCatKnockbackTemplate template, float y) : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 80, 80);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= GeometryGridSampler.Sample(Position, 30f, template.Distance)
            .SelectMany(s => s.GetContours(segments)).ToArray();
}
