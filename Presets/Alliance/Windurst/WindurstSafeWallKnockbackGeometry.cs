using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class WindurstSafeWallKnockbackGeometry(WindurstSafeWallKnockbackTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 70, 70);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => exterior.Contains(point, epsilon) && template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= GeometryGridSampler.Sample(Position, 35f, template.Distance)
            .SelectMany(s => s.GetContours(segments)).ToArray();
}
