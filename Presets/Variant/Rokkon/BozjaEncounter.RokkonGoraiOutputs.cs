using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private int GoraiTowerCount(RokkonGoraiTower tower) => Members().Count(a => tower.Inside(a.Actor.Position));

    internal IEnumerable<(RokkonGoraiTower Tower, bool Background, bool Outline, bool Safe)> GoraiTowerViews(BozjaActor viewer)
    {
        if (!IsRokkonGorai || !Active) yield break;
        foreach (var tower in GoraiTowers)
        {
            var inside = tower.Inside(viewer.Actor.Position);
            var count = GoraiTowerCount(tower);
            var safe = count < tower.Max || inside && count <= tower.Max;
            yield return (tower, !inside && count >= tower.Max, safe || inside && count > tower.Max, safe);
        }
    }

    private IEnumerable<BozjaHint> GoraiHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonGorai || rule.Component != "MalformedPrayer" || GoraiTowers.Count == 0) yield break;
        var own = GoraiTowers.FirstOrDefault(t => t.Inside(viewer.Actor.Position));
        if (own != null)
        {
            var count = GoraiTowerCount(own);
            if (count < own.Min) yield return new("Too few soakers in the tower!");
            else if (count > own.Max) yield return new("Too many soakers in the tower!");
            else yield return new("Soak the tower!", false);
        }
        else if (GoraiTowers.Any(t => GoraiTowerCount(t) < t.Max))
            yield return new("Soak the tower!");
    }

    private bool GoraiTowerCenterOnly(BozjaActor viewer)
        => GoraiTowers.Count != 0 && Casts.Any(c => c.Rule.Component == "ImpurePurgation")
            && !GoraiTowers[0].Inside(viewer.Actor.Position);

    private IEnumerable<BozjaZone> GoraiNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonGorai) yield break;
        foreach (var aoe in GoraiVisible(rule))
        {
            var cast = aoe.Cast;
            yield return new($"gorai/{rule.Component}/{cast.Generation}", rule.Component, cast.Activation,
                cast.Shape, cast.Origin, cast.Rotation);
        }
        if (rule.Component != "MalformedPrayer" || GoraiTowers.Count == 0) yield break;
        if (GoraiTowerCenterOnly(viewer))
        {
            yield return new("gorai/towers/center", rule.Component, default, null, default, 0, Join: [Center], JoinRadii: [3]);
            yield break;
        }
        var joins = new List<RokkonGoraiTower>();
        var avoids = new List<RokkonGoraiTower>();
        var inTower = false;
        foreach (var tower in GoraiTowers)
        {
            var inside = tower.Inside(viewer.Actor.Position);
            var count = GoraiTowerCount(tower);
            var correct = count >= tower.Min && count <= tower.Max;
            inTower |= inside && correct;
            if (count < tower.Max || inside && correct) joins.Add(tower);
            else if (count > tower.Max || !inside && correct) avoids.Add(tower);
        }
        if (joins.Count != 0)
            yield return new("gorai/towers/join", rule.Component, GoraiTowers[0].Activation, null, default, 0,
                Join: joins.Select(t => t.Position).ToArray(), JoinRadii: joins.Select(_ => 4f).ToArray());
        else if (!inTower)
            foreach (var tower in avoids)
                yield return new($"gorai/towers/{tower.Generation}/avoid", rule.Component,
                    GoraiTowers[0].Activation, new CircleTemplate(4), tower.Position, 0);
    }

    private IEnumerable<BozjaDamage> GoraiDamage(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonGorai) yield break;
        if (rule.Component == "Unenlightenment" && goraiRaidwide != default)
            yield return new(PartyMask(_ => true), goraiRaidwide, "Raidwide");
        if (rule.Component != "MalformedPrayer" || GoraiTowers.Count == 0 || GoraiTowerCenterOnly(viewer)) yield break;
        yield return new(PartyMask(a => GoraiTowers.Any(t => t.Inside(a.Actor.Position))), GoraiTowers[0].Activation, "Raidwide");
    }
}
