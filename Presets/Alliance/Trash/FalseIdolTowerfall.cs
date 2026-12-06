using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolTowerfall
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int Knockbacks { get; private set; }
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(14, 70);

    internal IReadOnlyList<SuperiorFlightAoe> Visible() => Knockbacks == 2 ? Aoes : [];

    internal void Created(uint oid, Vector3 position, float rotation, DateTime now)
    {
        if (oid == 0x1EB16D)
            Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(position), rotation, now.AddSeconds(30.2d), false));
    }

    internal void Finish(uint action)
    {
        switch (action)
        {
            case 23538: ++Knockbacks; break;
            case 23539:
                foreach (var aoe in Aoes) aoe.Risky = true;
                break;
            case 23540: Clear(); break;
        }
    }

    internal void Clear()
    {
        Aoes.Clear();
        Knockbacks = 0;
    }
}
