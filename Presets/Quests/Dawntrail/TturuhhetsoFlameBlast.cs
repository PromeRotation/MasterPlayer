using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class TturuhhetsoFlameBlast
{
    private static readonly RectangleTemplate shape = new(4, 40);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Created(uint oid, Vector3 position, float rotation, DateTime now)
    {
        if (oid == 0x4639)
            Aoes.Add(new(shape, position with { Y = 0 }, rotation + 90f * (MathF.PI / 180f), now.AddSeconds(6.7d)));
    }

    internal IEnumerable<SuperiorFlightAoe> Visible()
    {
        for (var i = 0; i < Math.Min(10, Aoes.Count); ++i)
        {
            if (i < 5)
            {
                Aoes[i].Risky = true;
                if (Aoes.Count > 5) Aoes[i].Danger = true;
            }
            else if (DawntrailQuestAngles.AlmostEqual(Aoes[0].Rotation, Aoes[5].Rotation, MathF.PI / 180f))
                Aoes[i].Risky = false;
        }
        return Aoes.Take(10);
    }

    internal void Finish(uint action)
    {
        if (action == 40580 && Aoes.Count != 0) Aoes.RemoveAt(0);
    }
}
