using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ByregotArena
{
    private const float SCALE = 1048576f;
    internal static readonly Vector3 OriginalCenter = new(0, 0, 700);
    internal Vector3 Center { get; private set; } = OriginalCenter;
    internal IGeometryShape Geometry { get; private set; } = new RectangleGeometry(OriginalCenter, 0, 49, 49);
    internal float Radius { get; private set; } = 24.5f;
    internal bool StartingBounds { get; private set; } = true;
    internal IReadOnlyList<SuperiorFlightAoe> Aoes { get; private set; } = [];

    internal void Start(uint action, DateTime finish)
    {
        if (action == 29046 && StartingBounds) Warning(finish.AddSeconds(.9d));
    }

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index == 0)
        {
            if (state == 0x00020001)
            {
                Rectangle(24, 24, false);
                Aoes = [];
            }
            else if (state == 0x00080004)
                Rectangle(24.5f, 24.5f, true);
        }
        else if (index == 0x4F && state == 0x00080004)
        {
            Center = OriginalCenter;
            Rectangle(24.5f, 24.5f, true);
            Warning(now.AddSeconds(10.6d));
        }
    }

    internal void EnterHammers() => Rectangle(15, 25, false);

    internal void ShiftRows(IReadOnlyList<int> offsets)
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(new Paths64(Enumerable.Range(0, 5)
            .Select(i => Path(new(offsets[i] * 10f, 0, 680 + 10f * i), 15, 5))));
        var result = new Paths64();
        if (!clipper.Execute(ClipType.Union, FillRule.NonZero, result))
            throw new InvalidOperationException("Byregot hammer row union failed.");
        var world = result.Select(path => path.Select(p => new Vector2(p.X / SCALE, p.Y / SCALE)).ToArray()).ToArray();
        var vertices = world.SelectMany(p => p).ToArray();
        var min = new Vector2(vertices.Min(p => p.X), vertices.Min(p => p.Y));
        var max = new Vector2(vertices.Max(p => p.X), vertices.Max(p => p.Y));
        var autoCenter = (min + max) * .5f;
        Center = new(autoCenter.X, 0, autoCenter.Y);
        Radius = Math.Max(Math.Max(max.X - autoCenter.X, autoCenter.X - min.X),
            Math.Max(max.Y - autoCenter.Y, autoCenter.Y - min.Y));
        var contours = world.Select(path => path.Select(p => p - autoCenter).ToArray()).ToArray();
        Geometry = new AllianceArenaGeometry(Center, contours, DungeonPolygonFill.Create(contours));
        StartingBounds = false;
    }

    internal void Clear()
    {
        Center = OriginalCenter;
        Rectangle(24.5f, 24.5f, true);
        Aoes = [];
    }

    private void Rectangle(float x, float z, bool starting)
    {
        Geometry = new RectangleGeometry(Center, 0, 2 * x, 2 * z);
        Radius = Math.Max(x, z);
        StartingBounds = starting;
    }

    private void Warning(DateTime activation)
    {
        // Keep the warning at its captured world center. The source custom shape
        // has static lazy caches shared between owners; do not reproduce that
        // query-order dependence or move an existing warning with later rows.
        var outer = Corners(25, 25);
        var inner = Corners(24, 24).Reverse().ToArray();
        Vector2[][] contours = [outer, inner];
        var ring = new AllianceArenaGeometry(Center, contours, DungeonPolygonFill.Create(contours));
        Aoes = [new(new ByregotWarningTemplate(ring), Center, 0, activation)];
    }

    private static Vector2[] Corners(float x, float z)
        => [new(x, -z), new(-x, -z), new(-x, z), new(x, z)];

    private static Path64 Path(Vector3 center, float x, float z)
        => new(Corners(x, z).Select(p => new Point64((p.X + center.X) * SCALE, (p.Y + center.Z) * SCALE)));
}
