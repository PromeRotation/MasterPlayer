using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AlthykAxioma
{
    internal bool ShouldBeInZone { get; private set; }
    internal AlthykRiftTemplate? Normal { get; private set; }
    internal AlthykRiftTemplate? Inverted { get; private set; }
    private DateTime activation = DateTime.MaxValue;

    internal void Map(byte index, uint state, Vector3 center)
    {
        if (index != 0 || state != 0x20001) return;
        Normal = new(center, false);
        Inverted = new(center, true);
        activation = DateTime.MaxValue;
    }

    internal void Start(uint action, DateTime finish)
    {
        if (action != 31299) return;
        ShouldBeInZone = true;
        if (Inverted != null) activation = finish;
    }

    internal void Finish(uint action)
    {
        if (action == 31299) ShouldBeInZone = false;
    }

    internal SuperiorFlightAoe? Visible => Normal == null ? null
        : new(ShouldBeInZone ? Inverted! : Normal, Normal.Origin, 0,
            ShouldBeInZone ? activation : DateTime.MaxValue);

    internal BozjaHint? Hint(Vector3 viewer)
    {
        if (Normal == null) return null;
        var inside = Normal.Check(viewer);
        if (ShouldBeInZone) return new(inside ? "Stay inside rift!" : "Walk into a rift!", !inside);
        return inside ? new("GTFO from rifts!") : null;
    }
}
