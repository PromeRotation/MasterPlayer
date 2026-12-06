using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HeavyFlightAoes
{
    internal List<SuperiorFlightAoe> Lower { get; } = [];
    internal List<SuperiorFlightAoe> Upper { get; } = [];
    internal List<SuperiorFlightAoe> Impacts { get; } = [];
    internal int LowerCasts { get; private set; }
    internal int UpperCasts { get; private set; }
    private static readonly GeometryTemplate[] upperShapes =
    [
        new FanTemplate(16, 60f * MathConstants.DegToRad),
        new PtDonutSectorTemplate(14, 23, 60f * MathConstants.DegToRad),
        new PtDonutSectorTemplate(21, 30, 60f * MathConstants.DegToRad),
    ];

    internal void Animation(uint oid, uint state, Vector3 position, Vector3 center, DateTime now)
    {
        if (oid != 0x1EA1A1 || state is not (0x00100020 or 0x00800100)) return;
        var delta = position - center;
        var rotation = MathF.Round(MathF.Atan2(delta.X, delta.Z) * (180f / MathF.PI) / 60f) * 60f * MathConstants.DegToRad;
        var activation = now.AddSeconds(9.7d);
        if (state == 0x00100020)
            Lower.Add(new(new FanTemplate(40, 60f * MathConstants.DegToRad), DungeonEncounter.QuantizedDungeonPosition(center), rotation, activation));
        else
        {
            for (var i = 0; i < 3; ++i)
                Upper.Add(new(upperShapes[i], center, rotation, activation.AddSeconds(i * 3d), risky: false));
            if (Upper.Count == 9)
            {
                var sorted = Upper.ToArray();
                BozjaEncounter.SortActivations(sorted, 0, sorted.Length - 1, a => a.Activation);
                Upper.Clear();
                Upper.AddRange(sorted);
            }
        }
    }

    internal void Start(uint action, Vector3 location, DateTime now, float npcRemaining)
    {
        if (action != 20479) return;
        Impacts.Add(new(new CircleTemplate(8), location, 0, now.AddSeconds(npcRemaining + .2d)));
        if (Impacts.Count == 3)
            Impacts.Add(new(new DonutTemplate(12, 60), location, 0, now.AddSeconds(npcRemaining + 4.1d)));
    }

    internal SuperiorFlightAoe[] VisibleUpper()
    {
        var count = Upper.Count;
        if (count == 0) return [];
        var promoted = Lower.Count != 0 ? 3 : count;
        for (var i = 0; i < promoted; ++i)
        {
            if (i < 3 && count > 3) Upper[i].Danger = true;
            Upper[i].Risky = true;
        }
        return Upper.Take(Math.Min(6, count)).ToArray();
    }

    internal SuperiorFlightAoe[] VisibleImpacts()
    {
        if (Impacts.Count > 1) Impacts[0].Danger = true;
        return Impacts.ToArray();
    }

    internal void Effect(uint action)
    {
        // Lower counts Effects even with an empty queue; Upper does not.
        if (action == 20470 && ++LowerCasts == 18)
        {
            Lower.Clear();
            LowerCasts = 0;
        }
        if (Upper.Count != 0 && action is >= 20615 and <= 20617 or >= 20471 and <= 20473)
        {
            if (++UpperCasts == 15)
            {
                Upper.RemoveRange(0, 3);
                UpperCasts = 0;
            }
        }
        if (Impacts.Count != 0 && action is 20478 or 20480) Impacts.RemoveAt(0);
    }

    internal void Clear()
    {
        Lower.Clear();
        Upper.Clear();
        Impacts.Clear();
        LowerCasts = UpperCasts = 0;
    }
}
