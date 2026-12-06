using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal static class DtEx7Arenas
{
    internal static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) Car1Bounds =
        BuildInsetBounds(
            [JeunoClipperHelper.RectContour(new(100f, 0f, 100f), 10.5f, 15f)],
            [
                JeunoClipperHelper.SquareContour(new(102.5f, 0f, 97.5f), 2.01f),
                JeunoClipperHelper.SquareContour(new(97.5f, 0f, 107.5f), 2.01f),
            ]);

    internal static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) Car2Bounds =
        BuildInsetBounds(
            [JeunoClipperHelper.RectContour(new(100f, 0f, 150f), 10.5f, 15f)],
            [
                JeunoClipperHelper.SquareContour(new(107.575f, 0f, 147.575f), 2.5f),
                JeunoClipperHelper.SquareContour(new(92.575f, 0f, 157.425f), 2.5f),
                JeunoClipperHelper.SquareContour(new(97.5f, 0f, 147.5f), 2.01f),
                JeunoClipperHelper.SquareContour(new(102.5f, 0f, 157.5f), 2.01f),
            ]);

    internal static readonly Vector3 Car3Center = new(100f, 0f, 200f);
    internal static readonly IGeometryShape Car3Arena = new RectangleGeometry(Car3Center, 0f, 20f, 29f);
    internal static readonly Vector3 IntermissionCenter = new(-400f, 0f, -400f);
    internal static readonly IGeometryShape IntermissionArena = new WorldPolygonGeometry(
        JeunoClipperHelper.PolygonContour(IntermissionCenter, 14.495f, 64).Select(p => new Vector3(p.X, 0f, p.Y)),
        IntermissionCenter);

    private static (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) BuildInsetBounds(
        IEnumerable<IReadOnlyList<Vector2>> unions,
        IEnumerable<IReadOnlyList<Vector2>> diffs)
    {
        var raw = ClipperPolygon.Difference(unions, diffs, out var rawCenter, out _, out _, out _);
        var adjusted = raw.Offset(-0.5f, JoinType.Round);
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (var i = 0; i < adjusted.Parts.Length; ++i)
        {
            var ext = adjusted.Parts[i].Exterior;
            for (var j = 0; j < ext.Length; ++j)
            {
                var v = ext[j];
                if (v.X < minX) minX = v.X;
                if (v.X > maxX) maxX = v.X;
                if (v.Y < minZ) minZ = v.Y;
                if (v.Y > maxZ) maxZ = v.Y;
            }
        }
        var shiftX = (minX + maxX) * 0.5f;
        var shiftZ = (minZ + maxZ) * 0.5f;
        var center = new Vector3(rawCenter.X + shiftX, 0f, rawCenter.Z + shiftZ);
        var radius = MathF.Max(MathF.Max(MathF.Abs(maxX - shiftX), MathF.Abs(minX - shiftX)),
            MathF.Max(MathF.Abs(maxZ - shiftZ), MathF.Abs(minZ - shiftZ)));
        var shift = new Vector2(shiftX, shiftZ);
        var shifted = new ClipperPolygon.Part[adjusted.Parts.Length];
        for (var i = 0; i < adjusted.Parts.Length; ++i)
        {
            var part = adjusted.Parts[i];
            shifted[i] = new(
                part.Exterior.Select(v => v - shift).ToArray(),
                part.Holes.Select(h => h.Select(v => v - shift).ToArray()).ToArray());
        }
        var finalPoly = new ClipperPolygon(shifted);
        return (finalPoly.ToArenaGeometry(center), center, radius, finalPoly);
    }
}
