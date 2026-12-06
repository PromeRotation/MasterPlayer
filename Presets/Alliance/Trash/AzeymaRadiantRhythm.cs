using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AzeymaRadiantRhythm
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly PtDonutSectorTemplate shape = new(20, 30, 90f * (MathF.PI / 180f));

    internal SuperiorFlightAoe[] Visible()
    {
        if (Aoes.Count > 3)
            for (var i = 0; i < 2; ++i) Aoes[i].Danger = true;
        return Aoes.Take(4).ToArray();
    }

    internal void Start(uint action, Vector3 location, Vector3 center, DateTime finish)
    {
        if (Aoes.Count != 0 || action != 28814) return;
        var activation = finish.AddSeconds(7.7d);
        var pattern = (int)location.Z == -750;
        for (var i = 1; i < 6; ++i)
        {
            var at = activation.AddSeconds(1.3d * (i - 1));
            var rotation = ((pattern ? 225f : 135f) + i * 90f) * (MathF.PI / 180f);
            var origin = DungeonEncounter.QuantizedDungeonPosition(center);
            Aoes.Add(new(shape, origin, rotation, at));
            Aoes.Add(new(shape, origin, rotation + 180f * (MathF.PI / 180f), at));
        }
    }

    internal void Effect(uint action)
    {
        if (action == 28819) ++NumCasts;
        if (action == 28817) Aoes.Clear();
        else if (Aoes.Count != 0 && action == 28819) Aoes.RemoveAt(0);
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
