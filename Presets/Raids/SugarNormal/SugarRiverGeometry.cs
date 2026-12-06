using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class SugarRiverGeometry(SugarRiverTemplate template, float y) : GeometryShape(template.Origin with { Y = y })
{
    private readonly RectangleGeometry exterior = new(template.Origin with { Y = y }, 0, 50, 50);
    private IReadOnlyList<IReadOnlyList<Vector3>>? contours;

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override GeometryBounds GetBounds() => template.Inverted
        ? exterior.GetBounds()
        : new GeometryBounds(
            template.Origin.X - 21f, template.Origin.X + 21f,
            template.Origin.Z - 21f, template.Origin.Z + 21f);

    public override bool Contains(Vector3 point, float epsilon = 1e-5f)
        => template.Inverted
            ? exterior.Contains(point, epsilon) && !template.ContainsPoint(point.X, point.Z)
            : template.ContainsPoint(point.X, point.Z);

    public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64)
        => contours ??= BuildContours();

    private IReadOnlyList<IReadOnlyList<Vector3>> BuildContours()
    {
        var offset = Position - SugarNormalArena.DefaultCenter;
        if (!template.Inverted)
            return SugarNormalArena.RiverAoe.GetContours()
                .Select(c => (IReadOnlyList<Vector3>)c.Select(p => new Vector3(p.X + offset.X, y, p.Z + offset.Z)).ToArray())
                .ToArray();

        const double SCALE = 1048576;
        Path64 Path(IEnumerable<Vector3> pts) => new(pts.Select(p => new Point64((p.X - Position.X) * SCALE, (p.Z - Position.Z) * SCALE)));
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([Path(exterior.GetContours().Single())]);
        clipper.AddClip(new Paths64(SugarNormalArena.RiverAoe.GetContours()
            .Select(c => Path(c.Select(p => new Vector3(p.X + offset.X, y, p.Z + offset.Z))))));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Difference, FillRule.NonZero, result))
            throw new InvalidOperationException("SugarNormal inverted river contours failed.");
        return result.Select(p => (IReadOnlyList<Vector3>)p.Select(v =>
            new Vector3(Position.X + (float)(v.X / SCALE), y, Position.Z + (float)(v.Y / SCALE))).ToArray()).ToArray();
    }

    internal IEnumerable<IGeometryShape> ConvertParts()
    {
        if (template.Inverted) return [this];
        var offset = Position - SugarNormalArena.DefaultCenter;
        return SugarNormalArena.RiverAoe.GetContours()
            .Select(c => (IGeometryShape)new WorldPolygonGeometry(c.Select(p => new Vector3(p.X + offset.X, y, p.Z + offset.Z))));
    }
}
