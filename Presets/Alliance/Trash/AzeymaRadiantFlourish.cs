using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AzeymaRadiantFlourish
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int Teleports { get; private set; }
    private static readonly CircleTemplate shape = new(25);

    internal void Finish(uint action, Vector3 location, DateTime now)
    {
        if (action == 29374) Aoes.Add(new(shape, location with { Y = 0 }, 0, now.AddSeconds(16.6d)));
        else if (action == 28820)
        {
            Aoes.Clear();
            Teleports = 0;
        }
    }

    internal void Effect(uint action, Action<string> report)
    {
        if (action != 28818 || ++Teleports <= 8) return;
        Teleports = 0;
        // The source throws on an empty list. Report that missing history
        // without inventing geometry. A single prior item is valid: the second
        // read below observes the first newly appended item, as in the source.
        if (Aoes.Count == 0)
        {
            report("RadiantFlourish teleport correction has no prior SolarFans Finish entry.");
            return;
        }
        var activation = Aoes[0].Activation.AddSeconds(1.4d);
        Aoes.Add(new(shape, Rotate(Aoes[0].Origin), 0, activation));
        Aoes.Add(new(shape, Rotate(Aoes[1].Origin), 0, activation));
        Aoes.RemoveRange(0, 2);
    }

    private static Vector3 Rotate(Vector3 point)
    {
        point = DungeonEncounter.QuantizedDungeonPosition(point);
        var (sin, cos) = Math.SinCos(90f * (MathF.PI / 180f));
        var x = point.X + 750f;
        var z = point.Z + 750f;
        return new(-750f + ((float)cos * x - (float)sin * z), 0,
            -750f + ((float)sin * x + (float)cos * z));
    }

    internal void Clear()
    {
        Aoes.Clear();
        Teleports = 0;
    }
}
