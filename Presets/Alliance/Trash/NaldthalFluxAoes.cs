using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Keep the Order object captured at construction, including null. Resetting
// the producer must be followed by recreating both consumers in source order.
internal sealed class NaldthalFluxAoes(NaldthalFortuneFlux? order)
{
    internal IEnumerable<SuperiorFlightAoe> Visible()
    {
        if (order == null) yield break;
        foreach (var value in order.Mechanics.Skip(order.NumComplete))
            if (value.Mechanic == NaldthalFluxMechanic.AOE)
                yield return new(new CircleTemplate(20), value.Origin, 0, value.Activation);
    }
}
