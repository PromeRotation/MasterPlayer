// Generated from real A31Thaliak boolean polygons using --thaliak-data.
using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Dungeons;

internal static class ThaliakArenas
{
    internal const float TriangleRadius = 24f;
    internal static IGeometryShape Triangle(float y) => new AllianceArenaGeometry(new(-945f, y, 941.7844f),
    [
        [new(24f, 20.784607f), new(-24f, 20.784607f), new(0f, -20.784607f)],
    ],
    [
        [new(24f, 20.784607f), new(-24f, 20.784607f), new(0f, -20.784607f)],
    ]);

    internal const float WarningRadius = 24f;
    internal static IGeometryShape Warning(float y) => new AllianceArenaGeometry(new(-945f, y, 945f),
    [
        [new(-24f, 17.56905f), new(24f, 17.569042f), new(24f, 24f), new(-24f, 24f), new(-24f, -24f), new(-9.727478E-05f, -24f)],
        [new(24f, 17.569035f), new(9.1552734E-05f, -24f), new(24f, -24f)],
    ],
    [
        [new(-24f, -24f), new(-9.727478E-05f, -24f), new(-24f, 17.56905f)],
        [new(-24f, 17.56905f), new(24f, 17.569042f), new(24f, 24f)],
        [new(-24f, 17.56905f), new(24f, 24f), new(-24f, 24f)],
        [new(24f, 17.569035f), new(9.1552734E-05f, -24f), new(24f, -24f)],
    ]);

}
