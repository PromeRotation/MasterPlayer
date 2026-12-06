using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalFortuneFlux
{
    internal List<(Vector3 Origin, NaldthalFluxMechanic Mechanic, DateTime Activation, float Rotation)> Mechanics { get; } = [];
    internal int NumComplete { get; private set; }
    internal List<string> Diagnostics { get; } = [];
    private BozjaActor? currentTethered;
    private NaldthalFluxMechanic currentMechanic;
    private DateTime activation;

    internal string? Order()
    {
        var order = string.Join(" > ", Mechanics.Skip(NumComplete).Select(m => m.Mechanic));
        return order.Length == 0 ? null : "Order: " + order;
    }

    internal void Tether(BozjaActor source, uint tether, DateTime now)
    {
        if (tether != 12) return;
        currentTethered = source;
        TryAdd(now);
    }

    internal void Start(uint action, Vector3 location, DateTime finish, DateTime now)
    {
        switch (action)
        {
            case 28946:
            case 29578:
            case 29722:
                currentMechanic = NaldthalFluxMechanic.AOE;
                TryAdd(now);
                break;
            case 28945:
            case 29577:
            case 29721:
                currentMechanic = NaldthalFluxMechanic.Knockback;
                TryAdd(now);
                break;
            case 29746: UpdateActivation(0, NaldthalFluxMechanic.AOE, location, finish); break;
            case 29745: UpdateActivation(1, NaldthalFluxMechanic.AOE, location, finish); break;
            case 29748: UpdateActivation(2, NaldthalFluxMechanic.AOE, location, finish); break;
            case 29744: UpdateActivation(0, NaldthalFluxMechanic.Knockback, location, finish); break;
            case 29747: UpdateActivation(1, NaldthalFluxMechanic.Knockback, location, finish); break;
            case 29749: UpdateActivation(2, NaldthalFluxMechanic.Knockback, location, finish); break;
        }
    }

    internal void Finish(uint action)
    {
        if (action is 29746 or 29745 or 29748 or 29744 or 29747 or 29749) ++NumComplete;
    }

    private void TryAdd(DateTime now)
    {
        if (currentTethered == null || currentMechanic == NaldthalFluxMechanic.None) return;
        if (activation == default) activation = now.AddSeconds(100d);
        Mechanics.Add((currentTethered.Actor.Position with { Y = 0 }, currentMechanic, activation, currentTethered.Actor.Rotation));
        currentTethered = null;
        currentMechanic = NaldthalFluxMechanic.None;
    }

    private void UpdateActivation(int order, NaldthalFluxMechanic mechanic, Vector3 location, DateTime finish)
    {
        if (order >= Mechanics.Count)
        {
            Diagnostics.Add($"Unexpected mechanic #{order}, only {Mechanics.Count} in list");
            return;
        }
        var value = Mechanics[order];
        if (value.Mechanic != mechanic)
        {
            Diagnostics.Add($"Unexpected mechanic #{order}: started {mechanic}, expected {value.Mechanic}");
            value.Mechanic = mechanic;
        }
        if (!(Math.Abs(value.Origin.X - location.X) <= .5f && Math.Abs(value.Origin.Z - location.Z) <= .5f))
        {
            Diagnostics.Add($"Unexpected mechanic #{order} position");
            value.Origin = location with { Y = 0 };
        }
        if (value.Activation != activation) Diagnostics.Add($"Several cast-start for #{order}");
        value.Activation = finish;
        Mechanics[order] = value;
    }

    internal void Clear()
    {
        Mechanics.Clear();
        Diagnostics.Clear();
        NumComplete = 0;
        currentTethered = null;
        currentMechanic = NaldthalFluxMechanic.None;
        activation = default;
    }
}
