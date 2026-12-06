using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolUnevenFooting
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(30, 80);

    internal void Created(uint oid, Vector3 position, float rotation, DateTime now)
    {
        if (oid != 0x1EB16C) return;
        var direction = rotation - 90f * (MathF.PI / 180f);
        var offset = new Vector3((float)Math.Sin(direction), 0, (float)Math.Cos(direction)) * 40;
        Aoes.Clear();
        Aoes.Add(new(shape, DungeonEncounter.QuantizedDungeonPosition(position - offset), direction, now.AddSeconds(13.2d), false));
    }

    internal void Animation(uint oid, uint state)
    {
        if (oid == 0x1EB16C && state == 0x00040008 && Aoes.Count != 0) Aoes[0].Risky = true;
    }

    internal void Finish(uint action)
    {
        if (action == 23522) Aoes.Clear();
    }

    internal void Clear() => Aoes.Clear();
}
