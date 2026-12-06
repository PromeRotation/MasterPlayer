using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class GwyddrudVioletVoltage
{
    private static readonly FanTemplate shape = new(20, 2f * (90f * (MathF.PI / 180f)));
    internal List<SuperiorFlightAoe> Aoes { get; } = [];

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (action == 38220) Aoes.Add(new(shape, location with { Y = 0 }, rotation, activation));
    }

    internal IEnumerable<SuperiorFlightAoe> Visible()
    {
        if (Aoes.Count != 0)
        {
            Aoes[0].Risky = true;
            if (Aoes.Count > 1)
            {
                Aoes[0].Danger = true;
                if (DawntrailQuestAngles.AlmostEqual(Aoes[0].Rotation,
                    Aoes[1].Rotation + 180f * (MathF.PI / 180f), MathF.PI / 180f))
                    Aoes[1].Risky = false;
            }
        }
        return Aoes.Take(2);
    }

    internal void Effect(uint action)
    {
        if (action == 38221 && Aoes.Count != 0) Aoes.RemoveAt(0);
    }
}
