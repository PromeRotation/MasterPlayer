using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsByregot => Definition.Key == "A11Byregot";
    internal ByregotArena ByregotArena { get; } = new();
    internal ByregotHammerCells? ByregotCells { get; private set; }
    internal ByregotSpire? ByregotSpire { get; private set; }
    internal ByregotStrikeCones ByregotCones { get; private set; } = new();
    internal ByregotReproduce ByregotReproduce { get; private set; } = new();
    internal BozjaDelubrumTimeline? ByregotTimeline { get; private set; }
    private readonly List<BozjaRule> byregotRules = [];
    private readonly Dictionary<string, int> byregotCounts = [];
    private readonly Dictionary<(BozjaRule Rule, int Index), BozjaCast> byregotViews = [];
    internal List<string> ByregotDiagnostics { get; } = [];

    private void BeginByregot()
    {
        ByregotCells = new(ByregotArena);
        ByregotSpire = new(ByregotCells);
        byregotRules.AddRange(Definition.Rules);
        ByregotTimeline = new(this);
        ByregotTimeline.Begin();
    }

    private void ClearByregot()
    {
        // Stop can run an exit ResetComp. Clear after it has run.
        ByregotTimeline?.Stop();
        ByregotTimeline = null;
        byregotRules.Clear();
        byregotCounts.Clear();
        byregotViews.Clear();
        ByregotDiagnostics.Clear();
        ByregotSpire?.Clear();
        ByregotSpire = null;
        ByregotCells?.Clear();
        ByregotCells = null;
        ByregotCones.Clear();
        ByregotReproduce.Clear();
        ByregotArena.Clear();
        if (IsByregot) DahuBaits.Clear();
    }

    private void BeginByregotRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
        // Cold immunity callbacks include pets; ordinary hot callbacks do not.
        if (rule.Component == "ByregotStrikeKnockback")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    internal int ByregotCount(string component) => byregotCounts.GetValueOrDefault(component);
    internal int ByregotCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    internal void ResetByregot(string component)
    {
        var rule = byregotRules.Single(r => r.Component == component);
        byregotRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        byregotCounts.Remove(component);
        byregotViews.Clear();
        switch (component)
        {
            case "ByregotWard": DahuBaits.Clear(); break;
            case "ByregotStrikeKnockback": Array.Clear(immunity); break;
            case "ByregotStrikeCone": ByregotCones = new(); break;
            case "Reproduce": ByregotReproduce = new(); break;
            case "HammersCells": ByregotCells = new(ByregotArena); break;
            case "HammersSpire": ByregotSpire = new(ByregotCells!); break;
        }
        byregotRules.Add(rule);
        foreach (var actor in Actors.Values) BeginByregotRule(rule, actor);
        SyncByregotArena();
    }

    private bool StartByregot(BozjaActor actor, BozjaRule rule)
    {
        if (!IsByregot || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "ArenaChanges": ByregotArena.Start(spell.ActionId, Activation(actor)); break;
            case "HammersCells": ByregotCells!.Start(spell.ActionId); break;
            case "HammersSpire":
                ByregotSpire!.Start(actor.Actor.Id, spell.ActionId, spell.Location, spell.Rotation ?? 0,
                    Activation(actor), Primary!.Actor.Position);
                break;
            case "ByregotStrikeCone":
                ByregotCones.Start(spell.ActionId, Primary!.Statuses.OfType<ReplayStatus>().Any(s => s.Id == 2056),
                    spell.Location, spell.Rotation ?? 0, Activation(actor));
                break;
            case "Reproduce": ByregotReproduce.Start(spell.ActionId, actor, rule, Activation(actor)); break;
        }
        return true;
    }

    private bool FinishByregot(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsByregot) return false;
        if (rule.Component == "ByregotWard")
        {
            if (spell.ActionId == 29045)
            {
                var index = DahuBaits.FindIndex(b => b.Source.Actor.Id == actor.Actor.Id);
                if (index >= 0) DahuBaits.RemoveAt(index);
            }
            return true;
        }
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "HammersCells") ByregotCells!.Finish(spell.ActionId);
        if (rule.Component == "HammersSpire") ByregotSpire!.Finish(actor.Actor.Id, spell.ActionId);
        SyncByregotArena();
        return true;
    }

    private void ByregotEffect(BozjaActor actor, uint action)
    {
        if (!IsByregot) return;
        foreach (var rule in byregotRules)
        {
            if (rule.Actions.Contains(action))
                byregotCounts[rule.Component] = ByregotCount(rule.Component) + 1;
            switch (rule.Component)
            {
                case "HammersCells": ByregotCells!.Effect(action); break;
                case "HammersSpire": ByregotSpire!.Effect(action); break;
                case "ByregotStrikeCone": ByregotCones.Effect(action); break;
                case "Reproduce":
                    ByregotReproduce.Effect(action, actor.Actor.Id, actor.Actor.Position, Now, ByregotDiagnostics.Add);
                    break;
            }
        }
    }

    private void ByregotMap(byte index, uint state)
    {
        if (!IsByregot || !Active) return;
        // Recreated components are appended, so Map callbacks retain that order.
        foreach (var rule in byregotRules)
            switch (rule.Component)
            {
                case "ArenaChanges": ByregotArena.Map(index, state, Now); break;
                case "HammersCells": ByregotCells!.Map(index, state, Now); break;
                case "HammersSpire": ByregotSpire!.Map(); break;
            }
        SyncByregotArena();
    }

    private void SyncByregotArena()
    {
        Arena = ByregotArena.Geometry;
        Center = ByregotArena.Center;
    }

    private void UpdateByregot()
    {
        if (!IsByregot || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false;
            Completed = true;
            ClearByregot();
            Casts.Clear();
            return;
        }
        ByregotTimeline?.Update();
        ByregotReproduce.Update(Now);
    }

    private IEnumerable<BozjaAoe> ByregotVisible(BozjaRule rule)
    {
        if (!IsByregot) yield break;
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "ArenaChanges" => ByregotArena.Aoes,
            "HammersCells" => ByregotCells?.Visible() ?? [],
            "HammersSpire" => ByregotSpire?.Visible() ?? [],
            "ByregotStrikeCone" => ByregotCones.Aoes,
            "Reproduce" => ByregotReproduce.Aoes.Select(a => new SuperiorFlightAoe(a.Cast.Shape, a.Cast.Origin,
                a.Cast.Rotation, a.Cast.Activation, a.Risky) { Danger = a.Danger }),
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            var key = (rule, index++);
            if (!byregotViews.TryGetValue(key, out var view) || view.Origin != aoe.Origin
                || view.Rotation != aoe.Rotation || view.Activation != aoe.Activation || view.Shape != aoe.Shape)
                byregotViews[key] = view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape };
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> ByregotInterestingPlayers(BozjaActor viewer)
    {
        if (!IsByregot || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer)
                && DahuBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, actor);
    }

    internal Vector3 ByregotMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry polygon) return polygon.MarkerPoint(point);
        var rectangle = (RectangleGeometry)Arena;
        return new(Math.Clamp(point.X, Center.X - rectangle.Width * .5f, Center.X + rectangle.Width * .5f),
            point.Y, Math.Clamp(point.Z, Center.Z - rectangle.Length * .5f, Center.Z + rectangle.Length * .5f));
    }

    private IEnumerable<BozjaZone> ByregotNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsByregot) yield break;
        foreach (var aoe in ByregotVisible(rule).Where(a => a.Risky))
            yield return new($"byregot/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "ByregotStrikeKnockback"
            && Casts.FirstOrDefault(c => c.Rule == rule) is { } first && !WindImmune(viewer, first.Activation))
            yield return new("byregot/knockback", rule.Component, first.Activation,
                new CompoundKnockbackTemplate(Center, first.Origin, 18, 23), default, 0);
        if (rule.Component == "HammersSpire" && ByregotSpire?.Safespot is { } spot)
            yield return new("byregot/spire/goal", rule.Component, default, new RectangleTemplate(10, 10), spot, 0,
                Goal: true, GoalPriority: 10);
    }
}
