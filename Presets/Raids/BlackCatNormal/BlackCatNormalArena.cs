using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BlackCatNormalArena
{
    internal static readonly Vector3 DefaultCenter = new(100, 0, 100);
    internal static readonly IGeometryShape DefaultShape = new RectangleGeometry(DefaultCenter, 0, 40, 40);

    internal static Vector2[] RectangleContour(Vector3 center, float halfWidth, float halfHeight)
        => [
            new(center.X + halfWidth, center.Z - halfHeight),
            new(center.X - halfWidth, center.Z - halfHeight),
            new(center.X - halfWidth, center.Z + halfHeight),
            new(center.X + halfWidth, center.Z + halfHeight),
        ];

    internal static Vector3 CellCenter(int index)
        => new(100f - 15f + 10f * (index & 3), 0f, 100f - 15f + 10f * (index >> 2));

    internal static int CellIndex(Vector3 pos)
    {
        var ox = pos.X - DefaultCenter.X;
        var oz = pos.Z - DefaultCenter.Z;
        var xi = ox < -10 ? 0 : ox < 0 ? 1 : ox < 10 ? 2 : 3;
        var zi = oz < -10 ? 0 : oz < 0 ? 1 : oz < 10 ? 2 : 3;
        return (zi << 2) | xi;
    }

    internal static (IGeometryShape Shape, Vector3 Center, float Radius, ClipperPolygon Polygon, ClipperPolygon InsetPolygon) Build(uint destroyedMask)
    {
        var broken = new List<Vector2[]>();
        for (var i = 0; i < 16; ++i)
            if ((destroyedMask & (1u << i)) != 0)
                broken.Add(RectangleContour(CellCenter(i), 5f, 5f));
        var poly = ClipperPolygon.Difference([RectangleContour(DefaultCenter, 20f, 20f)], broken,
            out var center, out _, out _, out var radius);
        var inset = poly.Offset(-1f);
        return (poly.ToArenaGeometry(center), center, radius, poly, inset);
    }
}
