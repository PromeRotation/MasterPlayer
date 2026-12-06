using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class RhalgrDestroyerShards
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly CircleTemplate shape = new(20);
    private static readonly Vector3[] east =
    [
        new(-30.025f, 0, 266.9f), new(-46.525f, 0, 269.6f), new(-26.225f, 0, 292.9f),
        new(-2.825f, 0, 283.5f), new(-37.425f, 0, 283.7f), new(1.575f, 0, 271.5f),
        new(-18.825f, 0, 278.8f), new(-12.325f, 0, 298.3f), new(-34.125f, 0, 250.5f),
    ];
    private static readonly Vector3[] west =
    [
        new(-6.925f, 0, 268), new(-.175f, 0, 285), new(-25.625f, 0, 298.5f),
        new(-34.225f, 0, 283.5f), new(-11.625f, 0, 293.5f), new(-46.125f, 0, 270.5f),
        new(-18.125f, 0, 279), new(-40.325f, 0, 290.5f), new(-2.125f, 0, 252),
    ];

    internal void Start(uint action, DateTime finish)
    {
        var locations = action switch { 29147 => east, 29152 => west, _ => null };
        if (locations == null) return;
        foreach (var point in locations)
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(point), 0, finish));
    }

    internal void Effect(uint action, Vector3 caster)
    {
        if (action != 29149) return;
        ++NumCasts;
        var index = Aoes.FindIndex(a => Math.Abs(a.Origin.X - caster.X) <= .1f && Math.Abs(a.Origin.Z - caster.Z) <= .1f);
        if (index >= 0) Aoes.RemoveAt(index);
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
