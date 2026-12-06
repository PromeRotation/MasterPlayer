using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsThaliak => Definition.Key == "A31Thaliak";
    internal bool HasThaliakDrawing => IsThaliak && Primary != null && !Completed;
    internal BozjaDelubrumTimeline? ThaliakTimeline { get; private set; }
    internal ThaliakTetraktys ThaliakTetraktys { get; private set; } = new();
    internal ThaliakKosmos ThaliakKosmos { get; private set; } = new();
    internal ThaliakHieroglyphika ThaliakGlyphs { get; private set; } = new();
    internal ThaliakBorder ThaliakBorder { get; private set; } = new();
    internal ThaliakRheognosisCrash ThaliakCrash { get; private set; } = new();
    internal (Vector3 Origin, float Rotation, DateTime Activation)? ThaliakKnockback { get; private set; }
    private readonly List<BozjaRule> thaliakRules = [];
    private readonly Dictionary<string, int> thaliakCounts = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> thaliakViews = new(ReferenceEqualityComparer.Instance);

    internal bool ThaliakHas(string name) => thaliakRules.Any(r => r.Component == name);
    internal int ThaliakCount(string name) => name switch
    {
        "Tetraktys" => ThaliakTetraktys.NumCasts,
        "TetraktuosKosmos" => ThaliakKosmos.NumCasts,
        "Hieroglyphika" => ThaliakGlyphs.NumCasts,
        "RheognosisCrash" => ThaliakCrash.NumCasts,
        _ => thaliakCounts.GetValueOrDefault(name),
    };

    private void BeginThaliak()
    {
        ThaliakTimeline = new(this);
        ThaliakTimeline.Begin();
    }

    internal void ActivateThaliak(string name)
    {
        DeactivateThaliak(name);
        var rule = Definition.Rules.Single(r => r.Component == name);
        switch (name)
        {
            case "Tetraktys": ThaliakTetraktys = new(); break;
            case "TetraktuosKosmos": ThaliakKosmos = new(); break;
            case "Hieroglyphika": ThaliakGlyphs = new(); break;
            case "TetraktysBorder": ThaliakBorder = new(); break;
            case "RheognosisCrash": ThaliakCrash = new(); break;
            case "RheognosisKnockback": ThaliakKnockback = null; Array.Clear(immunity); break;
        }
        thaliakRules.Add(rule);
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
            {
                if (name == "Hieroglyphika") ThaliakGlyphs.Status(status.Id);
                if (name == "RheognosisKnockback") ImmuneStatus(actor, status, true);
            }
        }
    }

    internal void DeactivateThaliak(string name)
    {
        var rule = thaliakRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        thaliakRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        SeekerBaits.RemoveAll(c => c.Rule == rule);
        thaliakCounts.Remove(name);
        ResetStacks(rule);
        foreach (var key in thaliakViews.Where(p => p.Value.Rule == rule).Select(p => p.Key).ToArray()) thaliakViews.Remove(key);
    }

    private void ClearThaliak()
    {
        ThaliakTimeline?.Stop();
        ThaliakTimeline = null;
        foreach (var rule in thaliakRules.ToArray()) DeactivateThaliak(rule.Component);
        thaliakCounts.Clear();
        thaliakViews.Clear();
        ThaliakKnockback = null;
        ThaliakTetraktys = new();
        ThaliakKosmos = new();
        ThaliakGlyphs = new();
        ThaliakBorder = new();
        ThaliakCrash = new();
    }

    private bool StartThaliak(BozjaActor actor, BozjaRule rule)
    {
        if (!IsThaliak) return false;
        var spell = actor.Cast!;
        if (rule.Component == "RheognosisKnockback" && spell.ActionId is 35012 or 35013)
            ThaliakKnockback = (Center, (spell.Rotation ?? 0) + 180f * (MathF.PI / 180f), Activation(actor, 20.3d));
        return rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter or BozjaRuleKind.SeekerIconBait;
    }

    private bool FinishThaliak(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsThaliak) return false;
        if (actor.NativeNpc)
        {
            if (rule.Component == "RheognosisKnockback" && spell.ActionId == 35015)
            {
                ThaliakKnockback = null;
                thaliakCounts[rule.Component] = ThaliakCount(rule.Component) + 1;
            }
            if (rule.Kind == BozjaRuleKind.Spread && rule.Actions.Contains(spell.ActionId))
            {
                var index = Casts.FindIndex(c => c.Rule == rule && c.Target?.Actor.Id == spell.TargetId);
                if (index >= 0)
                {
                    Casts.RemoveAt(index);
                    thaliakCounts[rule.Component] = ThaliakCount(rule.Component) + 1;
                }
            }
        }
        return rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter or BozjaRuleKind.SeekerIconBait or BozjaRuleKind.Spread;
    }

    private void ThaliakStatus(BozjaActor actor, ReplayStatus status, bool gained)
    {
        if (!IsThaliak || !Active) return;
        if (ThaliakHas("Hieroglyphika") && gained) ThaliakGlyphs.Status(status.Id);
        if (ThaliakHas("RheognosisKnockback")) ImmuneStatus(actor, status, gained);
    }

    private void ThaliakIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsThaliak || !Active) return;
        if (ThaliakHas("Hieroglyphika")) ThaliakGlyphs.Icon(icon, Center, Now);
        if (icon == 471 && Primary != null && thaliakRules.FirstOrDefault(r => r.Component == "Rhyton") is { } rule)
            SeekerBaits.Add(new(++serial, rule, Primary, Actors.GetValueOrDefault(target) ?? actor, 0, Now.AddSeconds(6d)));
    }

    private void ThaliakEffect(BozjaActor actor, uint action)
    {
        if (!IsThaliak) return;
        foreach (var rule in thaliakRules)
        {
            if (!rule.Actions.Contains(action)) continue;
            switch (rule.Component)
            {
                case "Tetraktys": ThaliakTetraktys.Effect(action); break;
                case "TetraktuosKosmos": ThaliakKosmos.Effect(action); break;
                case "Hieroglyphika": ThaliakGlyphs.Effect(action); break;
                case "RheognosisCrash": ThaliakCrash.Effect(action, actor.Actor.Id, actor.Actor.Position, Now); break;
                case "RheognosisKnockback":
                case "Hydroptosis": break;
                default: thaliakCounts[rule.Component] = ThaliakCount(rule.Component) + 1; break;
            }
            if (rule.Component == "Rhyton")
            {
                var index = SeekerBaits.FindIndex(b => b.Rule == rule);
                if (index >= 0) SeekerBaits.RemoveAt(index);
            }
        }
    }

    private void ThaliakMap(byte index, uint state)
    {
        if (!IsThaliak || !Active) return;
        foreach (var rule in thaliakRules)
        {
            switch (rule.Component)
            {
                case "TetraktysBorder":
                    ThaliakBorder.Map(index, state, Now);
                    if (ThaliakBorder.Arena is { } arena) { Arena = arena; Center = arena.Position; }
                    break;
                case "Tetraktys": ThaliakTetraktys.Map(index, state, Now); break;
                case "TetraktuosKosmos":
                    // Nullable int != 0 is true when the source Counter is absent.
                    ThaliakKosmos.Map(index, state, !ThaliakHas("TetraktuosKosmosCounter") || ThaliakCount("TetraktuosKosmosCounter") != 0, Now);
                    break;
                case "Hieroglyphika": ThaliakGlyphs.Map(index, state); break;
                case "RheognosisCrash":
                    ThaliakCrash.Map(index, state, new(0, rule, Primary!, default, 0, default), Center, Now, ref serial);
                    break;
            }
        }
    }

    private IEnumerable<BozjaAoe> ThaliakVisible(BozjaRule rule)
    {
        if (!IsThaliak) yield break;
        if (rule.Component == "RheognosisCrash")
        {
            foreach (var aoe in ThaliakCrash.Aoes) yield return aoe;
            yield break;
        }
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "TetraktysBorder" => ThaliakBorder.Aoes,
            "Tetraktys" => ThaliakTetraktys.Aoes,
            "TetraktuosKosmos" => ThaliakKosmos.Aoes,
            "Hieroglyphika" => ThaliakGlyphs.Aoes,
            _ => [],
        };
        foreach (var aoe in list)
        {
            if (!thaliakViews.TryGetValue(aoe, out var cast))
                thaliakViews[aoe] = cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape };
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ThaliakMovements(BozjaActor viewer)
    {
        if (!IsThaliak || !Active || !ThaliakHas("RheognosisKnockback") || ThaliakKnockback is not { } kb
            || WindImmune(viewer, kb.Activation)) yield break;
        var (sin, cos) = Math.SinCos(kb.Rotation);
        yield return (viewer.Actor.Position, viewer.Actor.Position + 25f * new Vector3((float)sin, 0, (float)cos));
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> ThaliakPriorityPlayers(BozjaActor viewer)
    {
        if (!IsThaliak || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
            var interesting = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor))
                || SeekerBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor));
            if (danger || interesting) yield return (member.Slot, actor, danger);
        }
    }

    internal Vector3 ThaliakMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry polygon) return polygon.MarkerPoint(point);
        var offset = point - Center;
        return Center + new Vector3(Math.Clamp(offset.X, -24, 24), offset.Y, Math.Clamp(offset.Z, -24, 24));
    }

    private void UpdateThaliak()
    {
        if (!IsThaliak || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false; Completed = true; ClearThaliak(); Casts.Clear(); return;
        }
        ThaliakTimeline?.Update();
        SeekerBaits.RemoveAll(b => b.Target.Actor.Dead);
        ThaliakCrash.Update(Now, ref serial);
    }
}
