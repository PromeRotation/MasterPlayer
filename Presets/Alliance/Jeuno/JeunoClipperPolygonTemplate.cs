using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record JeunoClipperPolygonTemplate(ClipperPolygon Polygon, Vector3 Center) : GeometryTemplate
{
    private const float InvGridSize = 1f / 5f;
    private readonly record struct Edge(float Ax, float Az, float Dx, float Dz, float InvLenSq);
    private readonly (Edge[] Edges, int MinX, int MinZ, int Width, int Height, int[][] Grid) index = BuildIndex(Polygon, Center);

    private static (Edge[], int, int, int, int, int[][]) BuildIndex(ClipperPolygon poly, Vector3 center)
    {
        var list = new List<Edge>();
        for (var i = 0; i < poly.Parts.Length; ++i)
        {
            var part = poly.Parts[i];
            Append(list, part.Exterior, center);
            for (var j = 0; j < part.Holes.Length; ++j)
                Append(list, part.Holes[j], center);
        }
        var edges = list.ToArray();
        int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
        for (var i = 0; i < edges.Length; ++i)
        {
            var e = edges[i];
            var bx = e.Ax + e.Dx;
            var bz = e.Az + e.Dz;
            minX = Math.Min(minX, (int)MathF.Floor(Math.Min(e.Ax, bx) * InvGridSize));
            maxX = Math.Max(maxX, (int)MathF.Floor(Math.Max(e.Ax, bx) * InvGridSize));
            minZ = Math.Min(minZ, (int)MathF.Floor(Math.Min(e.Az, bz) * InvGridSize));
            maxZ = Math.Max(maxZ, (int)MathF.Floor(Math.Max(e.Az, bz) * InvGridSize));
        }
        var width = maxX - minX + 1;
        var height = maxZ - minZ + 1;
        var cells = new List<int>[width * height];
        for (var i = 0; i < cells.Length; ++i) cells[i] = [];
        for (var i = 0; i < edges.Length; ++i)
        {
            var e = edges[i];
            var bx = e.Ax + e.Dx;
            var bz = e.Az + e.Dz;
            var x0 = (int)MathF.Floor(Math.Min(e.Ax, bx) * InvGridSize) - minX;
            var x1 = (int)MathF.Floor(Math.Max(e.Ax, bx) * InvGridSize) - minX;
            var z0 = (int)MathF.Floor(Math.Min(e.Az, bz) * InvGridSize) - minZ;
            var z1 = (int)MathF.Floor(Math.Max(e.Az, bz) * InvGridSize) - minZ;
            for (var z = z0; z <= z1; ++z)
                for (var x = x0; x <= x1; ++x)
                    cells[z * width + x].Add(i);
        }
        var grid = new int[cells.Length][];
        for (var i = 0; i < grid.Length; ++i) grid[i] = [.. cells[i]];
        return (edges, minX, minZ, width, height, grid);

        static void Append(List<Edge> dest, Vector2[] ring, Vector3 c)
        {
            if (ring.Length == 0) return;
            var prev = ring[^1];
            for (var k = 0; k < ring.Length; ++k)
            {
                var curr = ring[k];
                var dx = curr.X - prev.X;
                var dz = curr.Y - prev.Y;
                dest.Add(new(c.X + prev.X, c.Z + prev.Y, dx, dz, 1f / (dx * dx + dz * dz + 1e-8f)));
                prev = curr;
            }
        }
    }

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => Polygon.IsEmpty ? new EmptyGeometry(Center with { Y = position.Y }) : Polygon.ToArenaGeometry(Center with { Y = position.Y });

    private sealed class EmptyGeometry(Vector3 center) : GeometryShape(center)
    {
        public override GeometryKind Kind => GeometryKind.WorldPolygon;
        public override GeometryBounds GetBounds() => default;
        public override bool Contains(Vector3 point, float epsilon = 1e-5f) => false;
        public override IReadOnlyList<IReadOnlyList<Vector3>> GetContours(int segments = 64) => [];
    }

    internal float Distance(float x, float z)
        => Polygon.Contains(x - Center.X, z - Center.Z) ? 0f : EdgeDistance(x, z);

    internal float InvertedDistance(float x, float z)
        => !Polygon.Contains(x - Center.X, z - Center.Z) ? 0f : EdgeDistance(x, z);

    private float EdgeDistance(float x, float z)
    {
        var cx = (int)MathF.Floor(x * InvGridSize) - index.MinX;
        var cz = (int)MathF.Floor(z * InvGridSize) - index.MinZ;
        if ((uint)cx >= index.Width || (uint)cz >= index.Height)
            return MathF.Sqrt(float.MaxValue);
        var indices = index.Grid[cz * index.Width + cx];
        var minDistSq = float.MaxValue;
        for (var i = 0; i < indices.Length; ++i)
        {
            var e = index.Edges[indices[i]];
            var t = Math.Clamp(((x - e.Ax) * e.Dx + (z - e.Az) * e.Dz) * e.InvLenSq, 0f, 1f);
            var rx = x - (e.Ax + t * e.Dx);
            var rz = z - (e.Az + t * e.Dz);
            minDistSq = Math.Min(minDistSq, rx * rx + rz * rz);
        }
        return MathF.Sqrt(minDistSq);
    }
}
