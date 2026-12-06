using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class UwUDisjointSegmentList
{
    internal readonly List<(float Min, float Max)> Segments = [];

    internal void Add(float min, float max)
    {
        var (index, count) = Intersect(min, max);
        if (count == 0)
        {
            Segments.Insert(index, (min, max));
        }
        else
        {
            var mergedMin = Math.Min(min, Segments[index].Min);
            var mergedMax = Math.Max(max, Segments[index + count - 1].Max);
            Segments[index] = (mergedMin, mergedMax);
            if (count > 1)
                Segments.RemoveRange(index + 1, count - 1);
        }
    }

    internal void Clear() => Segments.Clear();

    internal (int First, int Count) Intersect(float min, float max)
    {
        var index = Segments.FindIndex(s => s.Max >= min);
        if (index < 0)
            return (Segments.Count, 0);
        if (max < Segments[index].Min)
            return (index, 0);
        var last = index + 1;
        while (last < Segments.Count && Segments[last].Min <= max)
            ++last;
        return (index, last - index);
    }
}
