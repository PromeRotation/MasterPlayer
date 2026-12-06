// Generated from real A34XunZiMengZi resolved arena using --xun-arena.
using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Dungeons;

internal static class XunArena
{
    internal const float GroundRadius = 24.5f;
    internal static IGeometryShape Ground(float y) => new AllianceArenaGeometry(new(800f, y, 800f),
    [
        [new(22.78247f, -24.5f), new(24.5f, -22.78247f), new(24.5f, 22.714233f), new(22.714233f, 24.5f), new(-22.714355f, 24.5f), new(-24.5f, 22.714355f), new(-24.5f, -22.78247f), new(-22.78247f, -24.5f)],
    ],
    [
        [new(22.78247f, -24.5f), new(24.5f, -22.78247f), new(24.5f, 22.714233f)],
        [new(22.78247f, -24.5f), new(24.5f, 22.714233f), new(22.714233f, 24.5f)],
        [new(22.78247f, -24.5f), new(22.714233f, 24.5f), new(-22.714355f, 24.5f)],
        [new(22.78247f, -24.5f), new(-22.714355f, 24.5f), new(-24.5f, 22.714355f)],
        [new(22.78247f, -24.5f), new(-24.5f, 22.714355f), new(-24.5f, -22.78247f)],
        [new(22.78247f, -24.5f), new(-24.5f, -22.78247f), new(-22.78247f, -24.5f)],
    ]);

}
