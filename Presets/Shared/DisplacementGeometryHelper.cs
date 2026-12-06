using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Shared;

internal static class DisplacementGeometryHelper
{
    private const float SampleStep = .1f;

    /// <summary>Marches the segment in 0.1 steps and reports whether any sample satisfies <paramref name="shape"/>.Contains.</summary>
    internal static bool IntersectsSampledSegment(IGeometryShape shape, Vector3 start, Vector3 end, float epsilon)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(start, end) / SampleStep));
        for (var i = 0; i <= steps; ++i)
            if (shape.Contains(Vector3.Lerp(start, end, (float)i / steps), epsilon)) return true;
        return false;
    }
}
