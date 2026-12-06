using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedCycloswords
{
    private readonly List<(ulong Actor, SuperiorFlightAoe Aoe)> previews = [];
    internal IEnumerable<SuperiorFlightAoe> Displayed => previews.Select(p => p.Aoe);

    internal void Start(ulong caster, uint action, IEnumerable<(ulong Actor, Vector3 Position, byte Model)> swords)
    {
        if (action == 49586)
        {
            previews.Clear();
            foreach (var sword in swords)
            {
                GeometryTemplate? shape = sword.Model switch
                {
                    4 or 5 => new DonutTemplate(15, 60),
                    7 => new CircleTemplate(15),
                    0x1F => new CircleTemplate(20),
                    _ => null,
                };
                if (shape != null) previews.Add((sword.Actor, new(shape, sword.Position, 0, default)));
            }
        }
        else if (action is 49589 or 49590 or 49592 or 49593)
            previews.RemoveAll(p => p.Actor == caster);
    }

    internal void Finish(ulong caster, uint action)
    {
        if (action == 49586)
            foreach (var preview in previews) preview.Aoe.Risky = true;
        else if (action is 49589 or 49590 or 49592 or 49593)
            previews.RemoveAll(p => p.Actor == caster);
    }
}
