using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MateusFroth
{
    internal List<Vector3> Positions { get; } = [];

    internal void Created(uint oid, Vector3 position)
    {
        if (oid == 0x1FA3) Positions.Add(position);
    }

    internal void Destroyed(uint oid, Vector3 position)
    {
        if (oid != 0x1FA3) return;
        var index = Positions.FindIndex(p => p.X == position.X && p.Z == position.Z);
        if (index >= 0) Positions.RemoveAt(index);
    }

    internal bool Visible(BozjaActor viewer)
        => Positions.Count != 0 && Breathless(viewer) is >= 5;

    private static ushort? Breathless(BozjaActor viewer)
        => viewer.Statuses.FirstOrDefault(s => s?.Id == 1429)?.Param;

    internal BozjaZone? Navigation(BozjaActor viewer, DateTime now)
        => Visible(viewer) ? new("mateus/froth/join", "Froth", now.AddSeconds(10d - Breathless(viewer)!.Value),
            null, default, 0, Join: Positions.ToArray(), JoinRadius: 1.4f, JoinRadii: Positions.Select(_ => 1.4f).ToArray()) : null;

    // Preserve the source Sprint request as an intent. The migration's action
    // contract does not authorize new automatic combat actions.
    internal string? ActionIntent(BozjaActor viewer)
        => Visible(viewer) ? "Froth：Sprint（Action 3，High，目标=本人）意图；仅诊断" : null;

    internal void Clear() => Positions.Clear();
}
