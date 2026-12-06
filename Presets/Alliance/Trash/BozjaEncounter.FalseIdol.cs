using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFalseIdol => Definition.Key == "A35FalseIdol";
    internal bool HasFalseIdolDrawing => IsFalseIdol && Primary != null && !Completed;
    internal BozjaActor? FalseIdolBoss { get; private set; }
    internal FalseIdolInterference FalseInterference { get; } = new();
    internal FalseIdolLighterNote FalseLighter { get; } = new();
    internal FalseIdolArena FalseArena { get; } = new();
    internal FalseIdolDistortion FalseDistortion { get; } = new();
    internal FalseIdolUnevenFooting FalseUneven { get; } = new();
    internal FalseIdolCrash FalseCrash { get; } = new();
    internal FalseIdolShockwave FalseShockwave { get; } = new();
    internal FalseIdolTowerfall FalseTowerfall { get; } = new();
    private readonly FalseIdolActorMotion falseMotion = new();
    private List<BozjaActor>? falseBosses;
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> falseViews = new(ReferenceEqualityComparer.Instance);
    private IEnumerable<BozjaRule> FalseIdolRules => AlliancePhase == 0 ? Definition.Rules.Take(7)
        : new[] { Definition.Rules[4], Definition.Rules[6] }.Concat(Definition.Rules.Take(3)).Concat(Definition.Rules.Skip(7));

    private void ClearFalseIdol()
    {
        FalseIdolBoss = null;
        falseBosses = null;
        FalseInterference.Clear();
        FalseLighter.Clear();
        FalseArena.Clear();
        FalseDistortion.Clear();
        FalseUneven.Clear();
        FalseCrash.Clear();
        FalseShockwave.Clear();
        FalseTowerfall.Clear();
        falseViews.Clear();
        falseMotion.Clear();
    }

    private void FalseIdolCreated(BozjaActor actor)
    {
        if (!IsFalseIdol) return;
        falseMotion.Created(actor);
        if (actor.Actor.Oid == 0x3190) falseBosses?.Add(actor);
        if (!Active || !actor.NativeNpc) return;
        foreach (var rule in ActiveRules) FalseIdolCreatedForRule(actor, rule);
    }

    private void FalseIdolCreatedForRule(BozjaActor actor, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "LighterNoteBait": FalseLighter.Created(actor, Now); break;
            case "UnevenFooting": FalseUneven.Created(actor.Actor.Oid, actor.Actor.Position, actor.Actor.Rotation, Now); break;
            case "Towerfall": FalseTowerfall.Created(actor.Actor.Oid, actor.Actor.Position, actor.Actor.Rotation, Now); break;
        }
    }

    private void BeginFalseIdolRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc)
        {
            FalseIdolCreatedForRule(actor, rule);
            if (actor.Cast != null) Start(actor, rule);
        }
        if (rule.Component == "ShockwaveKB")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        // Model state, EAnim, Timeline and Icon are hot callbacks only.
    }

    private void UpdateFalseIdol()
    {
        if (!IsFalseIdol || !Active || Primary == null) return;
        if (AlliancePhase == 0 && PrimaryPhaseComplete(Primary))
        {
            // KeepOnPhaseChange preserves these exact lists and their order.
            Casts.RemoveAll(c => c.Rule != Definition.Rules[4] && c.Rule != Definition.Rules[6]);
            FalseInterference.Clear();
            FalseLighter.Clear();
            falseViews.Clear();
            AlliancePhase = 1;
            FalseArena.EnterPhaseTwo();
            SyncFalseIdolArena();
            Array.Clear(immunity);
            foreach (var rule in FalseIdolRules.Skip(2))
                foreach (var actor in Actors.Values) BeginFalseIdolRule(rule, actor);
        }
        // StateMachine.Update can leave P1 and complete P2 in the same Update,
        // before UpdateModule gets a chance to discover the second actor.
        if (AlliancePhase == 1 && (FalseIdolBoss == null || FalseIdolBoss.Destroyed || FalseIdolBoss.Actor.Dead))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            HeavyEnergy.Clear();
            return;
        }
        falseBosses ??= Actors.Values.Where(a => a.Actor.Oid == 0x3190).ToList();
        FalseIdolBoss ??= falseBosses.FirstOrDefault();
        FalseLighter.Update(Now, falseMotion.Stationary, Center);
    }

    private void SyncFalseIdolArena()
    {
        Arena = FalseArena.Geometry;
        Center = FalseArena.Center;
    }

    private bool StartFalseIdol(BozjaActor actor, BozjaRule rule)
    {
        if (!IsFalseIdol || rule.Kind != BozjaRuleKind.Artillery) return false;
        var cast = actor.Cast!;
        if (rule.Component == "ArenaChanges") FalseArena.Start(cast.ActionId, cast.Location, Activation(actor));
        if (rule.Component == "ShockwaveKB")
            FalseShockwave.Start(cast.ActionId, cast.Location, actor.Actor.Position, Center, Activation(actor));
        return true;
    }

    private void FinishFalseIdol(BozjaActor actor, ReplayCast cast)
    {
        if (!IsFalseIdol || AlliancePhase != 1) return;
        FalseArena.Finish(cast.ActionId, actor.Actor.Position);
        FalseUneven.Finish(cast.ActionId);
        FalseShockwave.Finish(cast.ActionId);
        FalseTowerfall.Finish(cast.ActionId);
        SyncFalseIdolArena();
    }

    private void FalseIdolEffect(BozjaActor actor, uint action, Vector3? position)
    {
        if (!IsFalseIdol) return;
        FalseInterference.Effect(action);
        if (position != null) FalseLighter.Effect(action, position.Value, Now);
        if (AlliancePhase != 1) return;
        FalseCrash.Effect(action);
        FalseDistortion.Effect(action);
        FalseShockwave.Effect(action);
        if (action == 23528) HeavyEnergy.Remove(actor);
    }

    private void FalseIdolAnimation(ulong source, uint state)
    {
        if (!IsFalseIdol || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        FalseInterference.Animation(actor.Actor.Oid, state, actor.Actor.Position, actor.Actor.Rotation, Now);
        if (AlliancePhase != 1) return;
        FalseDistortion.Animation(actor.Actor.Oid, state, actor.Actor.Position, Now);
        FalseUneven.Animation(actor.Actor.Oid, state);
    }

    private void FalseIdolMap(byte index, uint state)
    {
        if (!IsFalseIdol || !Active || AlliancePhase != 1) return;
        FalseArena.Map(index, state, Now);
        FalseCrash.Map(index, state, Now);
        SyncFalseIdolArena();
    }

    private IEnumerable<BozjaAoe> FalseIdolVisible(BozjaRule rule)
    {
        if (!IsFalseIdol) yield break;
        IReadOnlyList<SuperiorFlightAoe> list = rule.Component switch
        {
            "MagicalInterference" => FalseInterference.Visible(),
            "LighterNoteExaflare" => FalseLighter.Aoes,
            "ArenaChanges" => FalseArena.Aoes,
            "UnevenFooting" => FalseUneven.Aoes,
            "Crash" => FalseCrash.Aoes,
            "Towerfall" => FalseTowerfall.Visible(),
            _ => [],
        };
        foreach (var aoe in list)
        {
            if (!falseViews.TryGetValue(aoe, out var view))
                falseViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> FalseIdolMovements(BozjaActor viewer)
    {
        if (!IsFalseIdol || !Active || FalseShockwave.Casts.FirstOrDefault() is not { } kb || WindImmune(viewer, kb.Activation)) yield break;
        if (kb.Landing(viewer.Actor.Position, viewer.Actor.HitboxRadius, FalseIdolArenaRay) is { } destination)
            yield return (viewer.Actor.Position with { Y = 0 }, destination);
    }

    private float FalseIdolArenaRay(Vector3 start, Vector3 direction)
    {
        // Preserve each source Bounds algorithm and its local subtraction.
        return Arena is AllianceArenaGeometry polygon ? polygon.Raycast(start, direction)
            : AllianceRectangleRay((RectangleGeometry)Arena, start, direction);
    }

    private IEnumerable<BozjaHint> FalseIdolHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFalseIdol) yield break;
        if (rule.Component == "LighterNoteBait" && ViewerSlot(viewer) is >= 0 and < 64 && (FalseLighter.Targets & (1UL << ViewerSlot(viewer))) != 0)
            yield return new("Bait exaflare away from raid!");
        if (rule.Component == "Distortion" && FalseDistortion.Hint(viewer.Actor) is { } hint) yield return hint;
        if (rule.Component == "ShockwaveKB" && FalseIdolMovements(viewer).Any(m => !Arena.Contains(m.To, 0)
            || FalseArena.Aoes.Any(a => a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(m.To, 0))))
            yield return new("About to be knocked into danger!");
    }

    private IEnumerable<BozjaZone> FalseIdolNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFalseIdol) yield break;
        foreach (var aoe in FalseIdolVisible(rule).Where(a => a.Risky))
            yield return new($"falseidol/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "LighterNoteBait")
        {
            for (var i = 0; i < FalseLighter.BaitCasters.Count; ++i)
                yield return new($"falseidol/bait/{i}", rule.Component, FalseLighter.BaitActivation,
                    new CircleTemplate(6), FalseLighter.BaitCasters[i].Actor.Actor.Position, 0);
            var slot = ViewerSlot(viewer);
            if (slot is >= 0 and < 64 && (FalseLighter.Targets & (1UL << slot)) != 0)
                yield return new("falseidol/bait/edge", rule.Component, FalseLighter.BaitActivation, new CircleTemplate(24.5f), Center, 0);
        }
        if (rule.Component == "ShockwaveKB" && FalseShockwave.Casts.FirstOrDefault() is { } kb && !WindImmune(viewer, kb.Activation)
            && FalseShockwave.Navigation(Center) is { } projection)
            yield return new("falseidol/knockback", rule.Component, kb.Activation, projection, default, 0);
    }

    internal Vector3 FalseIdolMarkerPoint(Vector3 point)
        => Arena is AllianceArenaGeometry custom ? custom.MarkerPoint(point)
            : new(Math.Clamp(point.X, Center.X - SampleRadius, Center.X + SampleRadius),
                point.Y, Math.Clamp(point.Z, Center.Z - SampleRadius, Center.Z + SampleRadius));

    internal IEnumerable<BozjaActor> FalseIdolDrawEnemies()
    {
        if (!HasFalseIdolDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary) yield return primary;
        if (FalseIdolBoss is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } second) yield return second;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> FalseIdolPriorityPlayers(BozjaActor viewer)
    {
        if (!IsFalseIdol || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer) && Casts.Any(c => c.Rule.Component == "DarkerNote"
                    && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
    }

    internal static Vector3[] FalseIdolEyeArc(BozjaEye eye, ReplayActorState viewer)
    {
        var min = viewer.Rotation + eye.Forward + (eye.Inverted ? 90f : -90f) * (MathF.PI / 180f);
        var max = min + MathF.PI;
        return Enumerable.Range(0, 25).Select(i =>
        {
            var (sin, cos) = Math.SinCos(min + (max - min) * i / 24);
            return viewer.Position + new Vector3((float)sin, 0, (float)cos);
        }).ToArray();
    }
}
