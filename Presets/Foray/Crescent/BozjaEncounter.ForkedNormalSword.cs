using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedNormalSword => Definition.Key == "FTMN2SwordDancer";
    internal bool HasForkedNormalSwordDrawing => IsForkedNormalSword && Primary != null && !Completed;
    private bool forkedSwordLoaded;
    private bool forkedSwordOrdinary;
    private bool forkedSwordWaitingEnd;
    private int forkedSwordPair;
    private int forkedSwordPhase;
    private ForkedCycloswords forkedCycloswords = new();
    private ForkedThrownSwords forkedThrownSwords = new();
    private ForkedSwordDance forkedSwordDance = new();
    private ForkedSwordTurn forkedSwordTurn = new();
    private ForkedSwordspear forkedSwordspear = new();
    internal Dictionary<BozjaActor, ForkedSwordConstruction> ForkedSwordConstructions { get; } = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> forkedSwordViews = [];
    private IEnumerable<BozjaRule> ForkedSwordRules => !forkedSwordLoaded ? []
        : Definition.Rules.Take(forkedSwordOrdinary ? Definition.Rules.Length : 2);

    private void ClearForkedNormalSword()
    {
        forkedSwordLoaded = false;
        forkedSwordOrdinary = false;
        forkedSwordWaitingEnd = false;
        forkedSwordPhase = forkedSwordPair = 0;
        forkedCycloswords = new();
        forkedThrownSwords = new();
        ClearForkedSwordOrdinary();
        forkedSwordViews.Clear();
    }

    private void ClearForkedSwordOrdinary()
    {
        forkedSwordOrdinary = false;
        forkedSwordDance = new();
        forkedSwordTurn = new();
        forkedSwordspear = new();
        Casts.Clear();
    }

    private IEnumerable<(ulong Actor, Vector3 Position, byte Model)> ForkedCycleSwords()
        => CrescentEnemies(0x4D79).Where(a => !a.Destroyed)
            .Select(a => (a.Actor.Id, a.Actor.Position with { Y = 0 }, a.Actor.ModelState));
    private IEnumerable<(ulong Actor, Vector3 Position, bool Dead)> ForkedFlyingSwords()
        => CrescentEnemies(0x4D77).Select(a => (a.Actor.Id, a.Actor.Position with { Y = 0 }, a.Actor.Dead || a.Destroyed));

    private void LoadForkedSword()
    {
        if (!IsForkedNormalSword) return;
        ConstructForkedSword(Primary!);
        var construction = ForkedSwordConstructions[Primary!];
        forkedCycloswords = construction.Cycloswords;
        forkedThrownSwords = construction.ThrownSwords;
        forkedSwordLoaded = true;
    }

    private void ConstructForkedSword(BozjaActor primary)
    {
        if (!IsForkedNormalSword || primary.Actor.Oid != Definition.PrimaryOid
            || ForkedSwordConstructions.ContainsKey(primary)) return;
        if (Primary is { Destroyed: true } old && old.Actor.Id == primary.Actor.Id
            && ForkedSwordConstructions.Remove(old, out var existing))
        {
            ForkedSwordConstructions[primary] = existing;
            return;
        }
        var construction = new ForkedSwordConstruction();
        ForkedSwordConstructions.Add(primary, construction);
        // Source construction precedes pending/range checks. Each component
        // replays only the actors already observed at that construction point.
        foreach (var rule in Definition.Rules.Take(2))
            foreach (var actor in Actors.Values)
                ForkedSwordStartKeep(actor, construction, rule.Component);
    }

    private void ForkedSwordStartKeep(BozjaActor actor, ForkedSwordConstruction construction, string component)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast) return;
        if (component == "CycloswordsPreview")
            construction.Cycloswords.Start(actor.Actor.Id, cast.ActionId, ForkedCycleSwords());
        else
            construction.ThrownSwords.Start(actor.Actor.Id, cast.ActionId, actor.Actor.Position with { Y = 0 },
                cast.Location, Activation(actor));
    }

    internal void ForkedSwordStart(BozjaActor actor)
    {
        if (!IsForkedNormalSword) return;
        foreach (var construction in ForkedSwordConstructions.Values)
        {
            ForkedSwordStartKeep(actor, construction, "CycloswordsPreview");
            ForkedSwordStartKeep(actor, construction, "ThrownSwords");
        }
        if (!forkedSwordLoaded || Completed || !forkedSwordOrdinary) return;
        foreach (var rule in Definition.Rules.Skip(2)) ForkedSwordStartRule(actor, rule);
    }

    private void ForkedSwordStartRule(BozjaActor actor, BozjaRule rule)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast || !rule.Actions.Contains(cast.ActionId)) return;
        var point = actor.Actor.Position with { Y = 0 };
        switch (rule.Component)
        {
            case "CycloswordsPreview":
                forkedCycloswords.Start(actor.Actor.Id, cast.ActionId, ForkedCycleSwords());
                break;
            case "ThrownSwords":
                forkedThrownSwords.Start(actor.Actor.Id, cast.ActionId, point, cast.Location, Activation(actor));
                break;
            case "SwordDance":
                forkedSwordDance.Start(cast.ActionId, point, cast.Rotation ?? 0, Activation(actor));
                break;
            case "Turn":
                forkedSwordTurn.Start(actor.Actor.Id, cast.ActionId, point, cast.Location, Activation(actor), Center);
                break;
            case "Swordspear":
                forkedSwordspear.Start(actor.Actor.Id, cast.ActionId, point, Activation(actor));
                break;
            default:
                Casts.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? 0, Activation(actor))
                    { ShapeOverride = rule.Shape, Action = cast.ActionId });
                if (rule.Component == "SpinRing" && Casts.Count(c => c.Rule == rule) >= 99)
                {
                    var sorted = Casts.Where(c => c.Rule == rule).ToArray();
                    SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
                    var index = 0;
                    for (var i = 0; i < Casts.Count; ++i)
                        if (Casts[i].Rule == rule) Casts[i] = sorted[index++];
                }
                break;
        }
    }

    private void ForkedSwordFinish(BozjaActor actor, ReplayCast cast)
    {
        if (!IsForkedNormalSword || !actor.NativeNpc) return;
        var action = cast.ActionId;
        foreach (var construction in ForkedSwordConstructions.Values)
        {
            construction.Cycloswords.Finish(actor.Actor.Id, action);
            construction.ThrownSwords.Finish(actor.Actor.Id, action);
        }
        if (!forkedSwordLoaded || Completed || !forkedSwordOrdinary) return;
        forkedSwordDance.Finish(action);
        forkedSwordTurn.Resolve(actor.Actor.Id, action, Now, ForkedFlyingSwords());
        forkedSwordspear.Finish(actor.Actor.Id, action);
        foreach (var rule in ForkedSwordRules.Where(r => r.Shape != null || r.Kind == BozjaRuleKind.Raidwide))
        {
            if (rule.Component != "SpinRing" && !rule.Actions.Contains(action)) continue;
            var index = Casts.FindIndex(c => c.Rule == rule && c.Source == actor);
            if (index >= 0) Casts.RemoveAt(index);
        }
    }

    private void ForkedSwordEffect(BozjaActor actor, uint action, Vector3? location)
    {
        if (!IsForkedNormalSword || !forkedSwordOrdinary) return;
        forkedSwordTurn.Effect(actor.Actor.Id, action, Now, ForkedFlyingSwords());
        forkedSwordspear.Effect(action, location ?? default);
    }

    private void ForkedSwordAnimation(ulong id, uint state)
    {
        if (!IsForkedNormalSword || !forkedSwordOrdinary || Actors.GetValueOrDefault(id) is not { } actor) return;
        forkedSwordDance.Animation(id, actor.Actor.Oid, actor.Actor.Position with { Y = 0 },
            actor.Actor.Rotation, state, Now, Center);
    }

    private void UpdateForkedSword()
    {
        if (!IsForkedNormalSword || !Active || Primary is not { } primary) return;
        // Phase transitions precede state transitions in the source.
        if (forkedSwordPhase == 0 && primary.Cast?.ActionId != 49617)
        {
            forkedSwordPhase = 1;
            forkedSwordPair = 0;
            forkedSwordWaitingEnd = false;
            ClearForkedSwordOrdinary();
        }
        // Actual p1 states end at ID 0x111; the source's >0x260 p2 test
        // cannot succeed. Preserve this rather than correcting its comment.
        if (!forkedSwordWaitingEnd && primary.Cast != null)
        {
            forkedSwordWaitingEnd = true;
            if (forkedSwordPair == 0 && !forkedSwordOrdinary)
            {
                forkedSwordOrdinary = true;
                foreach (var rule in Definition.Rules.Skip(2))
                    foreach (var actor in Actors.Values) ForkedSwordStartRule(actor, rule);
            }
        }
        else if (forkedSwordWaitingEnd && primary.Cast == null
            && forkedSwordPair < (forkedSwordPhase == 0 ? 0 : 17))
        {
            ++forkedSwordPair;
            forkedSwordWaitingEnd = false;
        }
        if (primary.Destroyed || primary.Actor.Dead)
        {
            ClearForkedSwordOrdinary();
            Active = false;
            Completed = true;
            return;
        }
        if (!forkedSwordOrdinary) return;
        forkedSwordDance.Update(Center);
        forkedSwordTurn.Update(Now, ForkedFlyingSwords());
        var live = ForkedSwordRules.SelectMany(r => ForkedSwordCustomAoes(r)).ToHashSet();
        foreach (var old in forkedSwordViews.Keys.Where(a => !live.Contains(a)).ToArray())
            forkedSwordViews.Remove(old);
    }

    private IEnumerable<SuperiorFlightAoe> ForkedSwordCustomAoes(BozjaRule rule, bool navigation = false)
        => rule.Component switch
        {
            "CycloswordsPreview" => forkedCycloswords.Displayed,
            "ThrownSwords" => navigation ? forkedThrownSwords.Navigation : forkedThrownSwords.Displayed,
            "SwordDance" => navigation ? forkedSwordDance.Navigation : forkedSwordDance.Displayed,
            "Turn" => forkedSwordTurn.Displayed,
            _ => [],
        };

    private IEnumerable<BozjaAoe> ForkedSwordVisible()
    {
        if (!HasForkedNormalSwordDrawing) yield break;
        foreach (var rule in ForkedSwordRules)
        {
            foreach (var aoe in ForkedSwordCustomAoes(rule))
            {
                if (!forkedSwordViews.TryGetValue(aoe, out var cast))
                    forkedSwordViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                        { ShapeOverride = aoe.Shape });
                yield return new(cast, aoe.Danger, aoe.Risky);
            }
            if (rule.Shape != null)
                foreach (var cast in Casts.Where(c => c.Rule == rule).Take(rule.MaxCasts))
                    yield return new(cast, false, true);
        }
    }

    private IEnumerable<BozjaHint> ForkedSwordHints(BozjaActor viewer)
    {
        if (!HasForkedNormalSwordDrawing) yield break;
        var visible = ForkedSwordVisible().ToArray();
        foreach (var rule in ForkedSwordRules)
        {
            if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                && DungeonSourceGeometry.Contains(a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
                yield return new(rule.Component == "Turn" ? "躲避回旋环扇" : "GTFO from aoe!");
        }
    }

    private IEnumerable<BozjaZone> ForkedSwordNavigation()
    {
        if (!HasForkedNormalSwordDrawing) yield break;
        foreach (var rule in ForkedSwordRules)
        {
            var index = 0;
            foreach (var aoe in ForkedSwordCustomAoes(rule, true).Where(a => a.Risky))
                yield return new($"forkedsword/{rule.Component}/{index++}", rule.Component, aoe.Activation,
                    aoe.Shape, aoe.Origin, aoe.Rotation);
            if (rule.Shape != null)
                foreach (var cast in Casts.Where(c => c.Rule == rule).Take(rule.MaxCasts))
                    yield return new($"forkedsword/simple/{cast.Generation}", rule.Component, cast.Activation,
                        cast.Shape, cast.Origin, cast.Rotation);
            if (rule.Component == "Swordspear" && forkedSwordspear.Guide(Center) is { } guide)
                yield return new("forkedsword/spear", rule.Component, guide.Activation,
                    null, guide.Center, 0, Join: [guide.Center], JoinRadius: 6);
        }
        if (forkedSwordOrdinary)
        {
            var guide = forkedSwordspear.Guide(Center);
            yield return new("forkedsword/goals", "CenterGoal", default,
                new ForkedSwordGoalTemplate(Center, forkedSwordDance.FirstActive,
                    guide is { } g ? (g.Center, g.Rotation) : null), Center, 0, Goal: true);
        }
    }

    internal (Vector3 Center, float Rotation, DateTime Activation)? ForkedSwordGuide
        => HasForkedNormalSwordDrawing && forkedSwordOrdinary ? forkedSwordspear.Guide(Center) : null;

    internal IEnumerable<(Vector3 From, Vector3 To)> ForkedSwordMovements(BozjaActor viewer)
        => !HasForkedNormalSwordDrawing || !forkedSwordOrdinary ? []
            : forkedSwordspear.Movements(viewer.Actor.Position with { Y = 0 });

    internal Vector3? ForkedSwordProjectedMarker(Vector3 from, Vector3 to)
    {
        if (Arena.Contains(to, 0)) return to;
        var direction = to - from;
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (length == 0) return null;
        direction /= length;
        var offset = from - Center;
        var halfB = offset.X * direction.X + offset.Z * direction.Z;
        var halfDSquared = halfB * halfB - (offset.X * offset.X + offset.Z * offset.Z) + 23.7f * 23.7f;
        if (halfDSquared < 0) return null;
        var t = -halfB + MathF.Sqrt(halfDSquared);
        return t >= 0 && t <= length ? from + t * direction : null;
    }
}
