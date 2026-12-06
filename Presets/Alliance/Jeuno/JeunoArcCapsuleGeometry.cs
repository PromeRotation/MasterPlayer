using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class JeunoArcCapsuleGeometry(JeunoArcCapsuleTemplate template, float y)
    : GeometryShape(template.Start with { Y = y })
{
    private readonly CircleGeometry exterior = new(template.OrbitCenter with { Y = y },
        Vector2.Distance(new(template.Start.X, template.Start.Z), new(template.OrbitCenter.X, template.OrbitCenter.Z)) + template.TubeRadius + 5f);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Contains(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
    {
        if (contours != null) return contours;
        var r = Vector2.Distance(new(template.Start.X, template.Start.Z), new(template.OrbitCenter.X, template.OrbitCenter.Z));
        contours = GeometryGridSampler.Sample(template.OrbitCenter with { Y = Position.Y }, r + template.TubeRadius + 2f,
            (x, z) => template.Contains(x, z) ? 0f : 1f).SelectMany(s => s.GetContours(segments)).ToArray();
        return contours;
    }
}
