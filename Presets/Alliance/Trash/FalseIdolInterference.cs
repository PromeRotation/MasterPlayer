using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolInterference
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(10, 50);

    internal void Animation(uint oid, uint state, Vector3 position, float rotation, DateTime now)
    {
        if (oid == 0x1EB169 && state == 0x00010002)
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(position), rotation, now.AddSeconds(8.1d), false));
    }

    internal IReadOnlyList<SuperiorFlightAoe> Visible()
    {
        if (Aoes.Count == 0) return [];
        var first = Aoes[0].Activation;
        var visibleDeadline = first.AddSeconds(6d);
        var dangerDeadline = first.AddSeconds(2d);
        var lastDanger = Aoes[^1].Activation.AddSeconds(-1d);
        var count = 0;
        foreach (var aoe in Aoes)
        {
            if (aoe.Activation >= visibleDeadline) break;
            var imminent = aoe.Activation < dangerDeadline;
            if (imminent || Aoes.Count < 6) aoe.Risky = true;
            if (imminent) aoe.Danger = aoe.Activation < lastDanger;
            ++count;
        }
        return Aoes.GetRange(0, count);
    }

    internal void Effect(uint action)
    {
        if (action == 23509 && Aoes.Count != 0) Aoes.RemoveAt(0);
    }

    internal void Clear() => Aoes.Clear();
}
