using System.Numerics;
using System.Runtime.Intrinsics.X86;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed partial class AllianceArenaGeometry
{
    // Preserve source row order and its hardware-dependent rounding. This
    // display query never changes the navigable arena or its holes.
    internal Vector3 MarkerPoint(Vector3 point)
    {
        if (Contains(point, 0)) return point;
        var px = point.X - Position.X;
        var py = point.Z - Position.Z;
        if (Math.Abs(px) < .1f || Math.Abs(px) <= 1f && Math.Abs(py) <= 1f) return point;
        var firstRows = edges.Select(e => Row(e.Low)).ToArray();
        var lastRows = edges.Select(e => Row(MathF.BitDecrement(e.High))).ToArray();
        var cellHeight = Math.Max(maximum.Y - minimum.Y, EDGE_EPSILON) / rowEdges.Length;
        var row0 = Row(py);
        var rNeg = row0;
        var rPos = row0 + 1;
        var bestSquared = float.PositiveInfinity;
        var bestX = px;
        var bestY = py;
        Process(row0, VerticalDistance(row0), 0);
        while (true)
        {
            var progressed = false;
            if (rNeg - 1 >= 0)
            {
                var row = --rNeg;
                var distance = VerticalDistance(row);
                if (distance < bestSquared) { Process(row, distance, -1); progressed = true; }
            }
            if (rPos < rowEdges.Length)
            {
                var row = rPos++;
                var distance = VerticalDistance(row);
                if (distance < bestSquared) { Process(row, distance, 1); progressed = true; }
            }
            if (!progressed || bestSquared == 0 || rNeg <= 0 && rPos >= rowEdges.Length) break;
        }
        return new(Position.X + bestX, point.Y, Position.Z + bestY);

        float VerticalDistance(int row)
        {
            var low = minimum.Y + row * cellHeight;
            var high = low + cellHeight;
            var distance = Math.Max(0, Math.Max(low - py, py - high));
            return distance * distance;
        }

        void Process(int row, float verticalDistance, int direction)
        {
            int Group(int i)
            {
                if (firstRows[i] == row) return lastRows[i] == row ? 3 : 2;
                return lastRows[i] == row ? 1 : 0;
            }
            var ordered = rowEdges[row].OrderBy(Group).ToArray();
            var dx = Math.Max(0, Math.Max(rowMinX[row] - px, px - rowMaxX[row]));
            if (verticalDistance + dx * dx >= bestSquared) return;
            if (direction == 0) Kernel(ordered, true);
            else if (direction > 0) Kernel(ordered.Where(i => firstRows[i] == row).ToArray(), false);
            else
            {
                Kernel(ordered.Where(i => firstRows[i] != row && lastRows[i] == row).ToArray(), false);
                Kernel(ordered.Where(i => firstRows[i] == row && lastRows[i] == row).ToArray(), false);
            }
            foreach (var index in rowHorizontal[row].OrderBy(i => horizontal[i].Y))
            {
                var edge = horizontal[index];
                Accept(Math.Min(Math.Max(px, edge.MinX), edge.MaxX), edge.Y, false);
            }
        }

        void Kernel(int[] indices, bool padded)
        {
            var width = Avx512F.IsSupported ? 16 : Avx2.IsSupported ? 8 : 1;
            var count = padded ? (indices.Length + width - 1) / width * width : indices.Length;
            var i = 0;
            if (count >= 16 && Avx512F.IsSupported)
                for (; i + 16 <= count; i += 16)
                    for (var lane = i; lane < Math.Min(i + 16, indices.Length); ++lane) Project(indices[lane], true, true);
            if (count - i >= 8 && Avx2.IsSupported)
                for (; i + 8 <= count; i += 8)
                    for (var lane = i; lane < Math.Min(i + 8, indices.Length); ++lane) Project(indices[lane], Fma.IsSupported, false);
            for (; i < indices.Length; ++i) Project(indices[i], false, false);
        }

        void Project(int index, bool fusedDot, bool fusedPosition)
        {
            var edge = edges[index];
            var dy = edge.High - edge.Low;
            var dx = edge.Slope * dy;
            var inverse = 1f / Math.Max(dx * dx + dy * dy, 1e-12f);
            var rx = px - edge.StartX;
            var ry = py - edge.Low;
            var dot = fusedDot ? MathF.FusedMultiplyAdd(rx, dx, ry * dy) : rx * dx + ry * dy;
            var t = Math.Clamp(dot * inverse, 0, 1);
            var x = fusedPosition ? MathF.FusedMultiplyAdd(t, dx, edge.StartX) : edge.StartX + t * dx;
            var y = fusedPosition ? MathF.FusedMultiplyAdd(t, dy, edge.Low) : edge.Low + t * dy;
            Accept(x, y, fusedDot);
        }

        void Accept(float x, float y, bool fusedDistance)
        {
            var dx = x - px;
            var dy = y - py;
            var squared = fusedDistance ? MathF.FusedMultiplyAdd(dx, dx, dy * dy) : dx * dx + dy * dy;
            if (squared < bestSquared)
            {
                bestSquared = squared;
                bestX = x;
                bestY = y;
            }
        }
    }
}
