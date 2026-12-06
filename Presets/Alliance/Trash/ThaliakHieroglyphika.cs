using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaliakHieroglyphika
{
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(12, 12);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    internal bool BindsAssigned { get; private set; }
    internal Vector2 SafeSideDir { get; private set; }

    internal void Status(uint status)
    {
        if (status == 2518) BindsAssigned = true;
    }

    internal void Map(byte index, uint state)
    {
        if (state != 0x00020001) return;
        if (index == 0x17) SafeSideDir = new(-1, 0);
        if (index == 0x4A) SafeSideDir = new(0, 1);
    }

    internal void Icon(uint icon, Vector3 center, DateTime now)
    {
        var dir = icon switch
        {
            487 => new Vector2(-SafeSideDir.Y, SafeSideDir.X),
            490 => new Vector2(SafeSideDir.Y, -SafeSideDir.X),
            _ => default,
        };
        if (dir == default) return;
        // WDir.Rotate consumes a direction as (sin, cos), including signed zero.
        Vector2 Rotate(Vector2 p) => new(p.X * dir.Y + p.Y * dir.X, p.Y * dir.Y - p.X * dir.X);
        var safe1 = Rotate(new(6, -18));
        var safe2 = Rotate(new(-18, 18));
        for (var z = -3; z <= 3; z += 2)
        for (var x = -3; x <= 3; x += 2)
        {
            var offset = new Vector2(x * 6, z * 6);
            if (offset == safe1 || offset == safe2) continue;
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(center + new Vector3(offset.X, 0, offset.Y - 6)),
                -.003f * (MathF.PI / 180f), now.AddSeconds(17.1d)));
        }
    }

    internal void Effect(uint action)
    {
        if (action != 35024 || Aoes.Count == 0) return;
        Aoes.Clear();
        ++NumCasts;
    }
}
