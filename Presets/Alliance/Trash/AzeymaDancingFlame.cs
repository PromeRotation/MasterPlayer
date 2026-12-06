using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AzeymaDancingFlame
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly RectangleTemplate diagonal = new(35, 35);
    private static readonly RayRectangleTemplate starting = RayRectangleTemplate.Symmetric(5, 3);
    private static readonly (Vector3 Position, float Degrees)[] initial =
    [
        (new(-750, 0, -766.5f), -.003f), (new(-733.5f, 0, -750), -90.004f),
        (new(-766.5f, 0, -750), 89.999f), (new(-750, 0, -733.5f), 180),
    ];

    internal void Start(uint action, Vector3 casterPosition, float casterRotation, float spellRotation, DateTime finish)
    {
        if (action != 28810) return;
        var (sin, cos) = Math.SinCos(casterRotation);
        var point = casterPosition + 40f * new Vector3((float)sin, 0, (float)cos);
        Aoes.Add(new(diagonal, DungeonEncounter.QuantizedDungeonPosition(point), spellRotation, finish.AddSeconds(1d)));
        if (Aoes.Count == 6) Aoes.RemoveRange(0, 4);
    }

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index != 0x1B) return;
        if (state == 0x00080004) Aoes.Clear();
        else if (state == 0x00020001)
            foreach (var (point, degrees) in initial)
                Aoes.Add(new(starting, DungeonEncounter.QuantizedDungeonPosition(point),
                    degrees * (MathF.PI / 180f), now.AddSeconds(2d)));
    }

    internal void Effect(uint action)
    {
        if (action == 28811) ++NumCasts;
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
