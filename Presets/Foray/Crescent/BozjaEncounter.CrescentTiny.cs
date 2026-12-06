using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentTiny => Definition.Key == "CE202TinyTerror";
    internal CrescentTinyGrowable CrescentTinyHoly { get; private set; } = new(true);
    internal CrescentTinyGrowable CrescentTinyFlare { get; private set; } = new(false);
    internal CrescentTinyPairs CrescentTinyPairs { get; private set; } = new();
    internal CrescentTinyComets CrescentTinyComets { get; private set; } = new();
    private readonly Dictionary<string, CrescentValidatedAoes> crescentTinyAoes = [];
    private readonly Dictionary<(string Component, object Key), BozjaCast> crescentTinyViews = [];

    private void ClearCrescentTiny()
    {
        CrescentTinyHoly = new(true);
        CrescentTinyFlare = new(false);
        CrescentTinyPairs = new();
        CrescentTinyComets = new();
        crescentTinyAoes.Clear();
        crescentTinyViews.Clear();
    }

    private void BeginCrescentTinyRule(BozjaRule rule, BozjaActor actor)
    {
        switch (rule.Component)
        {
            case "HolyGrowable":
                foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
                CrescentTinyHoly.Created(actor, Center, Now);
                break;
            case "HolyCombo":
                foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
                break;
            case "FlareGrowable":
                CrescentTinyFlare.Created(actor, Center, Now);
                break;
            case "Comet":
                CrescentTinyComets.Created(actor);
                break;
        }
        if (actor.Cast != null) Start(actor, rule);
        if (actor.Actor.Dead)
        {
            if (rule.Component == "HolyGrowable") CrescentTinyHoly.Removed(actor.Actor.Id, Now);
            if (rule.Component == "FlareGrowable") CrescentTinyFlare.Removed(actor.Actor.Id, Now);
            if (rule.Component == "Comet") CrescentTinyComets.Removed(actor.Actor.Id);
            if (rule.Component == "OrbPairTimeline") CrescentTinyPairs.Removed(actor.Actor.Id);
            if (crescentTinyAoes.TryGetValue(rule.Component, out var queue)) queue.RemoveActor(actor.Actor.Id);
        }
        if (actor.ObservedTether.Id == 0) return;
        if (rule.Component == "Comet")
            CrescentTinyComets.Tether(actor, actor.ObservedTether.Id, actor.ObservedTether.Target, false);
        if (rule.Component == "OrbPairTimeline")
            CrescentTinyPairs.Tether(actor, actor.ObservedTether.Id, actor.ObservedTether.Target, Actors);
    }

    private void CrescentTinyCreated(BozjaActor actor)
    {
        if (!Active || !IsCrescentTiny) return;
        CrescentTinyComets.Created(actor);
        CrescentTinyHoly.Created(actor, Center, Now);
        CrescentTinyFlare.Created(actor, Center, Now);
    }

    private void StartCrescentTiny(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentTiny) return;
        if (rule.Component is "TinyQuake" or "DiminutiveDualcast" or "TinyMeteor"
            && CrescentTinyCatalog.Shape(actor.Cast!.ActionId) is { } shape)
        {
            if (!crescentTinyAoes.TryGetValue(rule.Component, out var queue))
                crescentTinyAoes[rule.Component] = queue = new();
            var cast = actor.Cast!;
            queue.Start(cast.ActionId, actor.Actor.Id, shape, cast.ActionId == 48321 ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        }
        if (rule.Component == "HolyGrowable") CrescentTinyHoly.Start(actor, Activation(actor));
        if (rule.Component == "FlareGrowable") CrescentTinyFlare.Start(actor, Activation(actor));
        if (rule.Component == "OrbPairTimeline") CrescentTinyPairs.Start(actor, Activation(actor));
    }

    private void FinishCrescentTiny(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCrescentTiny && crescentTinyAoes.TryGetValue(rule.Component, out var queue))
            queue.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentTinyEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsCrescentTiny) return;
        foreach (var rule in ActiveRules.Where(r => r.Actions.Contains(action)))
            if (crescentTinyAoes.TryGetValue(rule.Component, out var queue)) queue.Effect(action, actor.Actor.Id, sequence, Now);
        CrescentTinyHoly.Effect(action, Now);
        CrescentTinyFlare.Effect(action, Now);
        CrescentTinyPairs.Effect(actor, action, sequence, Now);
    }

    private void CrescentTinyTether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsCrescentTiny) return;
        CrescentTinyComets.Tether(actor, tether.Id, tether.Target, remove);
        if (!remove) CrescentTinyPairs.Tether(actor, tether.Id, tether.Target, Actors);
    }

    private void CrescentTinyRemoved(ulong id)
    {
        if (!IsCrescentTiny) return;
        foreach (var queue in crescentTinyAoes.Values) queue.RemoveActor(id);
        CrescentTinyComets.Removed(id);
        CrescentTinyHoly.Removed(id, Now);
        CrescentTinyFlare.Removed(id, Now);
        CrescentTinyPairs.Removed(id);
    }

    private void UpdateCrescentTiny()
    {
        if (!IsCrescentTiny) return;
        foreach (var queue in crescentTinyAoes.Values) queue.Prune(Now);
        CrescentTinyHoly.Update(Actors.Values, Center, Now);
        CrescentTinyFlare.Update(Actors.Values, Center, Now);
        CrescentTinyPairs.Update(Now);
    }

    private BozjaCast TinyView(BozjaRule rule, object key, GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
    {
        var id = (rule.Component, key);
        if (!crescentTinyViews.TryGetValue(id, out var cast))
            cast = new(++serial, rule, Primary!, origin, rotation, activation) { ShapeOverride = shape };
        else if (cast.Origin != origin || cast.Rotation != rotation || cast.Activation != activation || !Equals(cast.Shape, shape))
            cast = cast with { Origin = origin, Rotation = rotation, Activation = activation, ShapeOverride = shape };
        crescentTinyViews[id] = cast;
        return cast;
    }

    private IEnumerable<BozjaAoe> CrescentTinyVisible(BozjaRule rule)
    {
        if (!IsCrescentTiny) yield break;
        if (rule.Component == "ElectricBoundary")
            yield return new(TinyView(rule, 0, new DonutTemplate(18, 25), Center, 0, default), false, true);
        if (crescentTinyAoes.TryGetValue(rule.Component, out var queue))
        {
            var max = rule.Component == "TinyQuake" ? 2 : rule.Component == "DiminutiveDualcast" ? 7 : int.MaxValue;
            var risk = rule.Component == "DiminutiveDualcast" ? 2.5d : rule.Component == "TinyMeteor" ? .8d : double.PositiveInfinity;
            var index = 0;
            foreach (var aoe in queue.Visible(Now, risk).Take(max))
            {
                var risky = rule.Component == "TinyQuake" ? index == 0 : aoe.Risky;
                yield return new(TinyView(rule, queue.Pending[index].Aoe, aoe.Shape, aoe.Origin, aoe.Rotation, aoe.Activation), risky, risky);
                ++index;
            }
        }
        if (rule.Component == "FlareGrowable" && CrescentTinyFlare.Target(Actors.Values, Center, Now) is { } target)
            yield return new(TinyView(rule, 0, new CircleTemplate(18), target, 0, CrescentTinyFlare.Activation), false, true);
        if (rule.Component == "FlareCombo")
        {
            foreach (var entry in CrescentTinyPairs.Retained(Now))
                yield return new(TinyView(rule, entry, new CircleTemplate(18), entry.Origin, 0, entry.Activation), true, true);
            var upcoming = CrescentTinyPairs.Upcoming(Now, 2).ToArray();
            foreach (var entry in upcoming.Where(e => !e.Holy))
            {
                var risky = entry.Activation <= upcoming[0].Activation.AddSeconds(1d);
                yield return new(TinyView(rule, entry, new CircleTemplate(18), entry.Origin, 0, entry.Activation), risky, risky);
            }
        }
    }

    private IEnumerable<BozjaZone> CrescentTinyNavigation(BozjaRule rule)
    {
        if (!IsCrescentTiny) yield break;
        if (rule.Component == "DiminutiveDualcast")
        {
            var aoes = CrescentTinyVisible(rule).ToArray();
            foreach (var aoe in aoes.Where(a => a.Risky))
                yield return new("crescent/tiny/dual/" + aoe.Cast.Generation, rule.Component,
                    aoe.Cast.Shape is CircleTemplate ? Now : aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            yield return new("crescent/tiny/dual/goal", rule.Component, default,
                new CrescentPreferenceTemplate(Center, 20, [],
                    aoes.Select(a => new BozjaZone("", "", default, a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation)).ToArray(), null),
                Center, 0, Goal: true, GoalPriority: 5);
        }
        var source = CrescentTinyKnockback(rule);
        if (source is not { } kb || kb.Activation - Now > TimeSpan.FromSeconds(4)) yield break;
        var flares = rule.Component == "HolyCombo"
            ? CrescentTinyPairs.Upcoming(Now, 4).Where(e => !e.Holy && e.Activation > kb.Activation).Select(e => e.Origin).ToArray() : [];
        yield return new("crescent/tiny/holy/" + rule.Component, rule.Component, kb.Activation,
            new CrescentKnockbackTemplate(Center, kb.Origin, 15, 19, [], flares), Center, 0);
        if (rule.Component == "HolyGrowable")
            yield return new("crescent/tiny/holy/goal", rule.Component, default,
                new CrescentTinyHolyGoalTemplate(Center, kb.Origin), Center, 0, Goal: true, GoalPriority: 10);
    }

    private CrescentDisplacement? CrescentTinyKnockback(BozjaRule rule)
    {
        if (!IsCrescentTiny) return null;
        if (rule.Component == "HolyGrowable" && CrescentTinyHoly.Target(Actors.Values, Center, Now) is { } target)
            return new(target, 15, CrescentTinyHoly.Activation, new CircleTemplate(float.MaxValue), 0, 0);
        if (rule.Component == "HolyCombo" && CrescentTinyPairs.Holy(Now) is { } entry)
            return new(entry.Origin, 15, entry.Activation, new CircleTemplate(float.MaxValue), 0, entry.ActorId);
        return null;
    }

    internal ulong CrescentTinyForcedTarget(BozjaActor viewer)
        => CrescentTinyComets.PotentialFocus
            .OrderBy(a => (a.Actor.Position.X - viewer.Actor.Position.X) * (a.Actor.Position.X - viewer.Actor.Position.X)
                + (a.Actor.Position.Z - viewer.Actor.Position.Z) * (a.Actor.Position.Z - viewer.Actor.Position.Z))
            .Select(a => a.Actor.Id).FirstOrDefault();

    private IEnumerable<BozjaHint> CrescentTinyHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentTiny) yield break;
        if (rule.Component == "Comet" && CrescentTinyComets.Maximum > 0)
            yield return new("Attack a comet with a green circle around it!");
    }
}
