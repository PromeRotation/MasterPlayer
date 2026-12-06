using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentGemstoneProjectionGeometry(CrescentGemstoneProjectionTemplate template, float y)
    : GeometryShape(template.Center with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Center with { Y = y }, 0, 64, 64);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => exterior.GetBounds();
    public override bool Contains(Vector3 point, float epsilon = 0)
        => exterior.Contains(point, epsilon) && template.SourceDistance(point.X, point.Z) <= epsilon;

    public override bool IntersectsSegment(Vector3 start, Vector3 end, float epsilon = 0)
    {
        if (Contains(start, epsilon) || Contains(end, epsilon)) return true;
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var (sin, cos) = Math.SinCos(template.Rotation);
        var rx = (float)cos;
        var rz = -(float)sin;
        var cuts = new List<double> { 0, 1 };
        var sideStart = (start.X - (double)template.Origin.X) * rx + (start.Z - (double)template.Origin.Z) * rz;
        var sideVelocity = dx * rx + dz * rz;
        AddLinear(sideStart, sideVelocity, 0);
        foreach (var sign in new[] { -1, 1 })
        {
            var px = start.X + (double)(15f * (sign * rx));
            var pz = start.Z + (double)(15f * (sign * rz));
            foreach (var wall in new[] { -template.HalfWidth, template.HalfWidth })
            {
                AddLinear(px, dx, template.Center.X + wall);
                AddLinear(pz, dz, template.Center.Z + wall);
            }
            if (template.CircleOrigin is not { } circle) continue;
            var ox = px - circle.X;
            var oz = pz - circle.Z;
            var r0 = ox * ox + oz * oz;
            var r1 = 2 * (ox * dx + oz * dz);
            var r2 = dx * dx + dz * dz;
            cuts.AddRange(CompoundKnockbackGeometry.Roots([r0, r1, r2]));
            foreach (var wall in new[] { -template.HalfWidth, template.HalfWidth })
            {
                AddProjection(px, dx, template.Center.X + wall, ox, dx);
                AddProjection(pz, dz, template.Center.Z + wall, oz, dz);
            }
            void AddProjection(double position, double velocity, double wall, double radial, double radialVelocity)
            {
                var u = position - wall;
                cuts.AddRange(CompoundKnockbackGeometry.Roots([
                    u * u * r0 - 900 * radial * radial,
                    2 * u * velocity * r0 + u * u * r1 - 1800 * radial * radialVelocity,
                    velocity * velocity * r0 + 2 * u * velocity * r1 + u * u * r2 - 900 * radialVelocity * radialVelocity,
                    velocity * velocity * r1 + 2 * u * velocity * r2,
                    velocity * velocity * r2,
                ]));
            }
        }
        foreach (var wall in new[] { -32, 32 })
        {
            AddLinear(start.X, dx, Position.X + wall);
            AddLinear(start.Z, dz, Position.Z + wall);
        }
        cuts.Sort();
        for (var i = 1; i < cuts.Count; ++i)
            if (At(cuts[i]) || At((cuts[i - 1] + cuts[i]) * .5d)) return true;
        return false;

        bool At(double t) => Contains(new((float)(start.X + dx * t), start.Y, (float)(start.Z + dz * t)), epsilon);
        void AddLinear(double position, double velocity, double wall)
        {
            if (velocity == 0) return;
            var t = (wall - position) / velocity;
            if (t > 0 && t < 1) cuts.Add(t);
        }
    }

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        const int WIDTH = 129;
        var safe = new bool[WIDTH * WIDTH];
        for (var z = 0; z < WIDTH; ++z)
            for (var x = 0; x < WIDTH; ++x)
                safe[z * WIDTH + x] = template.SourceDistance(Position.X + (x - 64) * .5f, Position.Z + (z - 64) * .5f) > 0;
        var holes = GeometryGridSampler.Trace(safe, WIDTH, int.MaxValue, 1,
            (x, z) => new(Position.X + (x - 64 - .5f) * .5f, Position.Y, Position.Z + (z - 64 - .5f) * .5f));
        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> points)
            => new(points.Select(p => new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64();
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(holes.SelectMany(h => h.GetContours()).Select(Path)));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("Gemstone projection complement contour failed");
        return result.Select(path => (IReadOnlyList<Vector3>)path.Select(p =>
            new Vector3(Position.X + (float)(p.X / SCALE), Position.Y, Position.Z + (float)(p.Y / SCALE))).ToArray()).ToArray();
    }
}
