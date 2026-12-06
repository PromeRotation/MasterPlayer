using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial record SugarRiverTemplate(Vector3 Origin, bool Inverted) : GeometryTemplate
{
    private const float INV_GRID = 0.2f;
    private const float EDGE_EPSILON = 1e-8f;

    private readonly struct Edge(float ax, float az, float dx, float dz)
    {
        public readonly float Ax = ax, Az = az, Dx = dx, Dz = dz, InvLenSq = 1f / (dx * dx + dz * dz + EDGE_EPSILON);
    }

    private static readonly (Edge[] Edges, int MinX, int MinZ, int Width, int Height, int[][] Grid) INDEX = BuildIndex();

    private static (Edge[] Edges, int MinX, int MinZ, int Width, int Height, int[][] Grid) BuildIndex()
    {
        var list = new List<Edge>();
        foreach (var contour in SugarNormalArena.RiverAoe.GetContours())
        {
            var count = contour.Count;
            if (count == 0) continue;
            var prev = contour[count - 1];
            for (var i = 0; i < count; ++i)
            {
                var curr = contour[i];
                list.Add(new(prev.X, prev.Z, curr.X - prev.X, curr.Z - prev.Z));
                prev = curr;
            }
        }
        var edges = list.ToArray();
        int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
        for (var i = 0; i < edges.Length; ++i)
        {
            ref readonly var e = ref edges[i];
            var bx = e.Ax + e.Dx;
            var bz = e.Az + e.Dz;
            minX = Math.Min(minX, (int)MathF.Floor(Math.Min(e.Ax, bx) * INV_GRID));
            maxX = Math.Max(maxX, (int)MathF.Floor(Math.Max(e.Ax, bx) * INV_GRID));
            minZ = Math.Min(minZ, (int)MathF.Floor(Math.Min(e.Az, bz) * INV_GRID));
            maxZ = Math.Max(maxZ, (int)MathF.Floor(Math.Max(e.Az, bz) * INV_GRID));
        }
        var w = maxX - minX + 1;
        var h = maxZ - minZ + 1;
        var cells = new List<int>[w * h];
        for (var i = 0; i < cells.Length; ++i) cells[i] = [];
        for (var i = 0; i < edges.Length; ++i)
        {
            ref readonly var e = ref edges[i];
            var bx = e.Ax + e.Dx;
            var bz = e.Az + e.Dz;
            var x0 = (int)MathF.Floor(Math.Min(e.Ax, bx) * INV_GRID) - minX;
            var x1 = (int)MathF.Floor(Math.Max(e.Ax, bx) * INV_GRID) - minX;
            var z0 = (int)MathF.Floor(Math.Min(e.Az, bz) * INV_GRID) - minZ;
            var z1 = (int)MathF.Floor(Math.Max(e.Az, bz) * INV_GRID) - minZ;
            for (var z = z0; z <= z1; ++z)
                for (var x = x0; x <= x1; ++x)
                    cells[z * w + x].Add(i);
        }
        return (edges, minX, minZ, w, h, cells.Select(c => c.ToArray()).ToArray());
    }

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SugarRiverGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var inside = ContainsPoint(x, z);
        if (Inverted ? !inside : inside) return 0f;
        var qx = x - Origin.X + SugarNormalArena.DefaultCenter.X;
        var qz = z - Origin.Z + SugarNormalArena.DefaultCenter.Z;
        var cx = (int)MathF.Floor(qx * INV_GRID) - INDEX.MinX;
        var cz = (int)MathF.Floor(qz * INV_GRID) - INDEX.MinZ;
        if ((uint)cx >= INDEX.Width || (uint)cz >= INDEX.Height) return MathF.Sqrt(float.MaxValue);
        var hits = INDEX.Grid[cz * INDEX.Width + cx];
        var minSq = float.MaxValue;
        for (var i = 0; i < hits.Length; ++i)
        {
            ref readonly var e = ref INDEX.Edges[hits[i]];
            var t = Math.Clamp(((qx - e.Ax) * e.Dx + (qz - e.Az) * e.Dz) * e.InvLenSq, 0f, 1f);
            var dx = qx - (e.Ax + t * e.Dx);
            var dz = qz - (e.Az + t * e.Dz);
            minSq = Math.Min(minSq, dx * dx + dz * dz);
        }
        return MathF.Sqrt(minSq);
    }

    internal bool ContainsPoint(float x, float z)
        => SugarNormalArena.RiverAoe.Contains(new(
            x - Origin.X + SugarNormalArena.DefaultCenter.X,
            0,
            z - Origin.Z + SugarNormalArena.DefaultCenter.Z), 0);
}
