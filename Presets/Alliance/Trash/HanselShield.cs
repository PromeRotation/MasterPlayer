namespace MasterPlayer.Mechanics.Bozja;

internal sealed class HanselShield
{
    internal Dictionary<ulong, int> States { get; } = [];
    internal bool Active => States.Values.Any(state => (state & 15) != 0);
    internal int State(ulong source) => States.GetValueOrDefault(source);

    internal void Start(ulong source, uint action)
    {
        if (action is 23659 or 23657)
            Set(source, (14 << 4) | (State(source) & 15));
    }

    internal void Status(ulong source, uint status, ushort extra, bool gain)
    {
        if (status != 680) return;
        // Gain assigns directly in DirectionalParry, retaining a zero entry.
        if (gain) States[source] = extra & 15;
        else Set(source, State(source) & ~15);
    }

    private void Set(ulong source, int state)
    {
        if (state == 0) States.Remove(source);
        else States[source] = state;
    }

    internal void Clear() => States.Clear();
}
