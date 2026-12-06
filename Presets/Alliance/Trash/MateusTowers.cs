using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MateusTowers
{
    internal const string COMPONENT = "IceBubbleBlizzardIIITowers";
    internal List<MateusTower> Items { get; } = [];
    private long serial;

    internal void Created(uint oid, Vector3 position, DateTime now)
    {
        if (oid == 0x1F9E) Items.Add(new(++serial, position, 1, 1, now.AddSeconds(10d)));
    }

    internal void Animation(uint oid, uint state, Vector3 position, DateTime now)
    {
        if (oid != 0x1EA1A1) return;
        if (state == 0x00040008) Items.Add(new(++serial, position, 2, 3, now.AddSeconds(10d)));
        else if (state is 0x00010002 or 0x04000800) Remove(position);
    }

    internal void Effect(uint action, Vector3 position)
    {
        if (action == 10046) Remove(position);
    }

    internal void Destroyed(uint oid, Vector3 position)
    {
        if (oid == 0x1F9E) Remove(position);
    }

    private void Remove(Vector3 position)
    {
        var index = Items.FindIndex(t => t.Position.X == position.X && t.Position.Z == position.Z);
        if (index >= 0) Items.RemoveAt(index);
    }

    internal IEnumerable<BozjaHint> Hints(Vector3 viewer, Vector3[] party)
    {
        if (Items.Count == 0) yield break;
        var own = Items.FirstOrDefault(t => t.Inside(viewer));
        if (own != null)
        {
            var count = party.Count(own.Inside);
            if (count < own.Soakers) yield return new("Too few soakers in the tower!");
            else if (count > own.Soakers) yield return new("Too many soakers in the tower!");
            else yield return new("Soak the tower!", false);
        }
        else if (Items.Any(t => party.Count(t.Inside) < t.Soakers))
            yield return new("Soak the tower!");
    }

    internal IEnumerable<(MateusTower Tower, bool Background, bool Outline, bool Safe)> Views(Vector3 viewer, Vector3[] party)
    {
        foreach (var tower in Items)
        {
            var inside = tower.Inside(viewer);
            var count = party.Count(tower.Inside);
            var safe = count < tower.Soakers || inside && count <= tower.Soakers;
            yield return (tower, !inside && count >= tower.Soakers, safe || inside && count > tower.Soakers, safe);
        }
    }

    internal IEnumerable<BozjaZone> Navigation(Vector3 viewer, Vector3[] party)
    {
        if (Items.Count == 0) yield break;
        var join = new List<MateusTower>();
        var forbidden = new List<MateusTower>();
        var inTower = false;
        foreach (var tower in Items)
        {
            var inside = tower.Inside(viewer);
            var count = party.Count(tower.Inside);
            var correct = count == tower.Soakers;
            inTower |= inside && correct;
            if (count < tower.Soakers || inside && correct) join.Add(tower);
            else if (count > tower.Soakers || !inside && correct) forbidden.Add(tower);
        }
        // Source missingSoakers begins as !inTower and is never cleared.
        if (join.Count != 0)
            yield return new("mateus/towers/join", COMPONENT, Items[0].Activation, null, default, 0,
                Join: join.Select(t => t.Position).ToArray(), JoinRadii: join.Select(t => t.Radius).ToArray());
        else if (!inTower)
            foreach (var tower in forbidden)
                yield return new($"mateus/towers/{tower.Generation}/avoid", COMPONENT, Items[0].Activation,
                    new CircleTemplate(tower.Radius), tower.Position, 0);
    }

    internal BozjaDamage? Damage((int Slot, Vector3 Position)[] party)
    {
        if (Items.Count == 0) return null;
        var mask = 0UL;
        foreach (var (slot, position) in party)
            if (slot is >= 0 and < 64 && Items.Any(t => t.Inside(position))) mask |= 1UL << slot;
        return new(mask, Items[0].Activation, "Raidwide");
    }

    internal void Clear()
    {
        Items.Clear();
        serial = 0;
    }
}
