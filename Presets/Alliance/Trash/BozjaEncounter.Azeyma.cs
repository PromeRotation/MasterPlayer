using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAzeyma => Definition.Key == "A13Azeyma";
    internal AzeymaArena AzeymaArena { get; } = new();
    internal AzeymaSolarFlair AzeymaFlair { get; private set; } = new();
    internal AzeymaRadiantFlourish AzeymaFlourish { get; private set; } = new();
    internal AzeymaRadiantRhythm AzeymaRhythm { get; private set; } = new();
    internal AzeymaDancingFlame AzeymaDancing { get; private set; } = new();
    internal BozjaDelubrumTimeline? AzeymaTimeline { get; private set; }
    private readonly List<BozjaRule> azeymaRules = [];
    private readonly Dictionary<string, int> azeymaCounts = [];
    private readonly Dictionary<(BozjaRule Rule, int Index), BozjaCast> azeymaViews = [];
    internal List<string> AzeymaDiagnostics { get; } = [];

    private void BeginAzeyma()
    {
        azeymaRules.AddRange(Definition.Rules);
        AzeymaTimeline = new(this);
        AzeymaTimeline.Begin();
    }

    private void ClearAzeyma()
    {
        AzeymaTimeline?.Stop();
        AzeymaTimeline = null;
        azeymaRules.Clear();
        azeymaCounts.Clear();
        azeymaViews.Clear();
        AzeymaDiagnostics.Clear();
        AzeymaArena.Clear();
        AzeymaFlair.Clear();
        AzeymaFlourish.Clear();
        AzeymaRhythm.Clear();
        AzeymaDancing.Clear();
    }

    private void BeginAzeymaRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc)
        {
            if (rule.Component == "SolarFlair") AzeymaFlair.Created(actor.Actor.Oid, actor.Actor.Position);
            if (actor.Cast != null) Start(actor, rule);
        }
        if (rule.Component == "WildfireWard")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    internal int AzeymaCount(string component) => azeymaCounts.GetValueOrDefault(component);
    internal int AzeymaCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    internal void ResetAzeyma(string component)
    {
        var rule = azeymaRules.Single(r => r.Component == component);
        azeymaRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        azeymaCounts.Remove(component);
        azeymaViews.Clear();
        switch (component)
        {
            case "SolarFlair": AzeymaFlair = new(); break;
            case "RadiantFlourish": AzeymaFlourish = new(); break;
            case "RadiantRhythm": AzeymaRhythm = new(); break;
            case "DancingFlame": AzeymaDancing = new(); break;
            case "WildfireWard": Array.Clear(immunity); break;
        }
        azeymaRules.Add(rule);
        foreach (var actor in Actors.Values) BeginAzeymaRule(rule, actor);
    }

    private void AzeymaCreated(BozjaActor actor)
    {
        if (IsAzeyma && Active && actor.NativeNpc) AzeymaFlair.Created(actor.Actor.Oid, actor.Actor.Position);
    }

    private bool StartAzeyma(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAzeyma || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "RadiantRhythm": AzeymaRhythm.Start(spell.ActionId, spell.Location, Center, Activation(actor)); break;
            case "DancingFlame":
                AzeymaDancing.Start(spell.ActionId, actor.Actor.Position, actor.Actor.Rotation,
                    spell.Rotation ?? 0, Activation(actor));
                break;
        }
        return true;
    }

    private bool FinishAzeyma(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsAzeyma || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (actor.NativeNpc && rule.Component == "RadiantFlourish")
            AzeymaFlourish.Finish(spell.ActionId, spell.Location, Now);
        return true;
    }

    private void AzeymaEffect(BozjaActor actor, uint action, Vector3? target)
    {
        if (!IsAzeyma) return;
        foreach (var rule in azeymaRules)
        {
            if (rule.Actions.Contains(action)) azeymaCounts[rule.Component] = AzeymaCount(rule.Component) + 1;
            switch (rule.Component)
            {
                case "SolarFlair": AzeymaFlair.Effect(action, actor.Actor.Position, target ?? default, AzeymaDiagnostics.Add); break;
                case "RadiantFlourish": AzeymaFlourish.Effect(action, AzeymaDiagnostics.Add); break;
                case "RadiantRhythm": AzeymaRhythm.Effect(action); break;
                case "DancingFlame": AzeymaDancing.Effect(action); break;
            }
        }
    }

    private void AzeymaMap(byte index, uint state)
    {
        if (!IsAzeyma || !Active) return;
        foreach (var rule in azeymaRules)
            switch (rule.Component)
            {
                case "ArenaChanges": AzeymaArena.Map(index, state, Now); break;
                case "DancingFlame": AzeymaDancing.Map(index, state, Now); break;
            }
        Arena = AzeymaArena.Geometry;
        Center = AzeymaArena.Center;
    }

    private void UpdateAzeyma()
    {
        if (!IsAzeyma || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false;
            Completed = true;
            ClearAzeyma();
            Casts.Clear();
            return;
        }
        AzeymaTimeline?.Update();
    }

    private IEnumerable<BozjaAoe> AzeymaVisible(BozjaRule rule)
    {
        if (!IsAzeyma) yield break;
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "ArenaChanges" => AzeymaArena.Aoes,
            "SolarFlair" => AzeymaFlair.Visible(),
            "RadiantFlourish" => AzeymaFlourish.Aoes,
            "RadiantRhythm" => AzeymaRhythm.Visible(),
            "DancingFlame" => AzeymaDancing.Aoes,
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            var key = (rule, index++);
            if (!azeymaViews.TryGetValue(key, out var view) || view.Origin != aoe.Origin
                || view.Rotation != aoe.Rotation || view.Activation != aoe.Activation || view.Shape != aoe.Shape)
                azeymaViews[key] = view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape };
            yield return new(view, aoe.Danger, aoe.Risky);
        }
    }

    private IEnumerable<BozjaZone> AzeymaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAzeyma) yield break;
        foreach (var aoe in AzeymaVisible(rule).Where(a => a.Risky))
            yield return new($"azeyma/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component != "WildfireWard"
            || Casts.FirstOrDefault(c => c.Rule == rule) is not { } first || WindImmune(viewer, first.Activation)) yield break;
        var x = (int)first.Origin.X;
        var position = x == -777 ? new Vector3(-750, 0, -744.5f)
            : x == -726 ? new Vector3(-745, 0, -753) : new Vector3(-755, 0, -753);
        yield return new("azeyma/wildfire", rule.Component, first.Activation,
            new AzeymaWardTemplate(position, first.Rotation + 90f * (MathF.PI / 180f)), position, 0);
    }

    internal IEnumerable<(int Slot, Vector3 Point)> AzeymaInterestingPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAzeyma || !Active || rule.Component != "WardensWarmth") yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer) && CircleBaits(rule).Any(b => ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, ((MasterPlayer.Mechanics.Dungeons.AllianceArenaGeometry)Arena).MarkerPoint(actor.Actor.Position));
    }
}
