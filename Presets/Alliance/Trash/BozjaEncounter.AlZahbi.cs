using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAlZahbi => Definition.Key == "A31AlZahbi";
    internal bool HasAlZahbiDrawing => IsAlZahbi && Primary != null && !Completed;
    internal readonly List<BozjaExaflare> AlZahbiExaflares = [];
    private readonly List<BozjaAoe> alZahbiExaflareViews = [];
    private int alZahbiExaflareVersion;
    private int alZahbiPublishedVersion;
    private int alZahbiPublishedCount;

    private void ClearAlZahbi()
    {
        AlZahbiExaflares.Clear();
        alZahbiExaflareViews.Clear();
        alZahbiExaflareVersion = alZahbiPublishedVersion = alZahbiPublishedCount = 0;
    }

    private bool StartAlZahbi(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAlZahbi || rule.Component != "DanceToDust") return false;
        if (actor.Cast!.ActionId != 50096) return true;
        var rotation = actor.Actor.Rotation;
        var advance = new Vector3(MathF.Sin(rotation), 0, MathF.Cos(rotation)) * 8;
        var count = AlZahbiNear(rotation, 0) || AlZahbiNear(rotation, MathF.PI) ? 2 : 3;
        AlZahbiExaflares.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, Activation(actor)),
            advance, count, 3, 2d));
        return true;
    }

    private static bool AlZahbiNear(float left, float right)
    {
        var delta = left - right;
        while (delta < -MathF.PI) delta += 2 * MathF.PI;
        while (delta > MathF.PI) delta -= 2 * MathF.PI;
        return MathF.Abs(delta) <= .1f;
    }

    private void AlZahbiEffect(BozjaActor actor, uint action)
    {
        if (!IsAlZahbi || action is not (50096 or 50097)) return;
        var point = actor.Actor.Position with { Y = 0 };
        var line = AlZahbiExaflares.FirstOrDefault(l => MathF.Abs(l.Cast.Origin.X - point.X) <= 1
            && MathF.Abs(l.Cast.Origin.Z - point.Z) <= 1);
        if (line == null) return;
        line.Cast = line.Cast with { Origin = point + line.Advance, Activation = Now.AddSeconds(2d) };
        --line.Left;
        ++alZahbiExaflareVersion;
        // The source keeps exhausted lines; they still participate in first-match searches.
    }

    private void UpdateAlZahbi()
    {
        if (!IsAlZahbi || alZahbiPublishedCount == AlZahbiExaflares.Count
            && alZahbiPublishedVersion == alZahbiExaflareVersion) return;
        alZahbiPublishedCount = AlZahbiExaflares.Count;
        alZahbiPublishedVersion = alZahbiExaflareVersion;
        alZahbiExaflareViews.Clear();
        BozjaExaflarePublication.Publish(AlZahbiExaflares, Now, alZahbiExaflareViews, ref serial);
        // Exaflare.ImminentAOEs allocates one slot per line. A zero-left line
        // leaves the tuple at default rather than removing its published entry.
        var firstImminent = alZahbiExaflareViews.Count - AlZahbiExaflares.Count;
        for (var i = 0; i < AlZahbiExaflares.Count; ++i)
            if (AlZahbiExaflares[i].Left == 0)
            {
                var aoe = alZahbiExaflareViews[firstImminent + i];
                alZahbiExaflareViews[firstImminent + i] = aoe with
                {
                    Cast = aoe.Cast with { Origin = default, Rotation = 0, Activation = default },
                };
            }
    }

    private IEnumerable<BozjaAoe> AlZahbiVisible(BozjaRule rule)
        => IsAlZahbi && rule.Component == "DanceToDust" ? alZahbiExaflareViews : [];

    internal IEnumerable<(int Slot, BozjaActor Actor)> AlZahbiPriorityPlayers(BozjaActor viewer)
    {
        if (!IsAlZahbi || !Active) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            if (Casts.Any(c => c.Rule.Component == "PinningShot" && !c.Source.Actor.Dead
                && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
        }
    }

    internal IEnumerable<BozjaActor> AlZahbiDrawEnemies()
    {
        if (!HasAlZahbiDrawing) yield break;
        // AddsMulti foreground and module DrawEnemies each traverse the same OID lists.
        var passes = Active ? 2 : 1;
        for (var pass = 0; pass < passes; ++pass)
            foreach (var oid in AlZahbiCatalog.EnemyOids)
                foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == oid))
                    if (!actor.Destroyed && !actor.Actor.Dead && actor.Actor.Targetable)
                        yield return actor;
    }
}
