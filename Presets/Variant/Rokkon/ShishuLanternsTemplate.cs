using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ShishuLanternsTemplate(Vector3[] LanternCenters) : GeometryTemplate
{
    private const float Scale = 1048576f;
    private const int Segments = 32;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        if (LanternCenters.Length == 0)
            return new EmptyLanternGeometry(position);

        var clipper = new Clipper64 { PreserveCollinear = false };
        var subject = new Paths64(LanternCenters.Length);
        foreach (var center in LanternCenters)
        {
            var path = new Path64(Segments);
            for (var i = 0; i < Segments; ++i)
            {
                var (sin, cos) = Math.SinCos(i * (MathF.Tau / Segments));
                path.Add(new Point64((center.X + (float)sin) * Scale, (center.Z + (float)cos) * Scale));
            }
            subject.Add(path);
        }
        clipper.AddSubject(subject);
        var union = new Paths64();
        if (!clipper.Execute(ClipType.Union, FillRule.NonZero, union))
            throw new InvalidOperationException("ShishuChochin lanterns build failed.");

        var originXZ = new Vector2(position.X, position.Z);
        var local = union.Select(p => p.Select(v => new Vector2(v.X * (1f / Scale), v.Y * (1f / Scale)) - originXZ).ToArray()).ToArray();
        return new AllianceArenaGeometry(position, local, DungeonPolygonFill.Create(local));
    }

    private sealed class EmptyLanternGeometry(Vector3 position) : GeometryShape(position)
    {
        public override GeometryKind Kind => GeometryKind.WorldPolygon;
        public override bool Contains(Vector3 point, float epsilon = GeometryHelper.DefaultEpsilon) => false;
        public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = GeometryHelper.DefaultEpsilon) => false;
        public override GeometryBounds GetBounds() => default;
        public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
    }
}
