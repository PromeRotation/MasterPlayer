using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAlthyk => Definition.Key == "A22AlthykNymeia";
    internal bool HasAlthykDrawing => IsAlthyk && Primary != null && !Completed;
    internal BozjaDelubrumTimeline? AlthykTimeline { get; private set; }
    internal BozjaActor? AlthykNymeia { get; private set; }
    internal AlthykAxioma AlthykAxioma { get; private set; } = new();
    internal AlthykHydrorythmos AlthykHydrorythmos { get; private set; } = new();
    internal AlthykHydrostasis AlthykHydrostasis { get; private set; } = new();
    internal AlthykSpinnersWheel AlthykSelection { get; private set; } = new();
    internal AlthykSpinnersWheel AlthykStayMove { get; private set; } = new();
    internal AlthykPetrai AlthykPetrai { get; private set; } = new();
    private readonly List<BozjaRule> althykRules = [];
    private readonly Dictionary<string, AlthykSpinnersWheel> althykGazes = [];
    private readonly Dictionary<string, int> althykCounts = [];
    private readonly Dictionary<(BozjaRule Rule, int Index), long> althykViewIds = [];
    private readonly Dictionary<BozjaActor, Vector3> althykPreviousPositions = new(ReferenceEqualityComparer.Instance);
    internal bool AlthykHas(string name) => althykRules.Any(r => r.Component == name);
    internal int AlthykCount(string name) => name == "Petrai" ? AlthykPetrai.NumCasts : althykCounts.GetValueOrDefault(name);
    internal (string Mode, DateTime Activation)? AlthykSpecialMode(BozjaActor viewer)
        => IsAlthyk && Active && AlthykHas("SpinnersWheelStayMove") ? AlthykStayMove.SpecialMode(ViewerSlot(viewer)) : null;
    internal static bool AlthykTank(BozjaActor actor) => JobRoleHelper.IsTank(actor.Actor.ClassJob);
    internal Vector3 AlthykMarkerPoint(Vector3 point)
        => new(Math.Clamp(point.X, Center.X - 25, Center.X + 25), point.Y, Math.Clamp(point.Z, Center.Z - 25, Center.Z + 25));

    private void BeginAlthyk()
    {
        ActivateAlthyk("Axioma");
        AlthykTimeline = new(this);
        AlthykTimeline.Begin();
    }

    internal void ActivateAlthyk(string name)
    {
        DeactivateAlthyk(name);
        var rule = Definition.Rules.Single(r => r.Component == name);
        switch (name)
        {
            case "Axioma": AlthykAxioma = new(); break;
            case "Hydrorythmos": AlthykHydrorythmos = new(); break;
            case "Hydrostasis": AlthykHydrostasis = new(); Array.Clear(immunity); break;
            case "Petrai": AlthykPetrai = new(); break;
            case "SpinnersWheelSelect": AlthykSelection = new(); break;
            case "SpinnersWheelStayMove": AlthykStayMove = new(); break;
            case "SpinnersWheelArcaneAttraction":
            case "SpinnersWheelAttractionReversed":
                althykGazes[name] = new(Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x3CE0 && !a.Destroyed),
                    name == "SpinnersWheelArcaneAttraction" ? 3385u : 3386u, name == "SpinnersWheelAttractionReversed");
                break;
        }
        althykRules.Add(rule);
        // The source replays one actor's current cast/tether/statuses before
        // moving to the next actor, including raw nonparty statuses.
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
            if (name == "Hydrostasis" && actor.Tether is { TargetId: not (0 or 0xE0000000) } tether)
                AlthykHydrostasis.Tether(tether.Id, actor.Actor.Position, Now);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
            {
                AlthykRuleStatus(actor, rule, status, true);
                if (name == "Hydrostasis") ImmuneStatus(actor, status, true);
            }
        }
    }

    internal void DeactivateAlthyk(string name)
    {
        var rule = althykRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        althykRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        if (name == "Hydrostasis") Array.Clear(immunity);
        althykGazes.Remove(name);
        althykCounts.Remove(name);
        foreach (var key in althykViewIds.Keys.Where(k => k.Rule == rule).ToArray()) althykViewIds.Remove(key);
    }

    private void ClearAlthyk()
    {
        AlthykTimeline?.Stop();
        AlthykTimeline = null;
        foreach (var rule in althykRules.ToArray()) DeactivateAlthyk(rule.Component);
        AlthykNymeia = null;
        AlthykAxioma = new();
        AlthykHydrorythmos = new();
        AlthykHydrostasis = new();
        AlthykSelection = new();
        AlthykStayMove = new();
        AlthykPetrai = new();
        althykPreviousPositions.Clear();
    }

    private bool StartAlthyk(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAlthyk) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "Axioma": AlthykAxioma.Start(spell.ActionId, Activation(actor)); break;
            case "Hydrorythmos": AlthykHydrorythmos.Start(spell.ActionId, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)); break;
            case "Hydrostasis": AlthykHydrostasis.Start(spell.ActionId, actor.Actor.Position, Activation(actor)); break;
            case "Petrai":
                AlthykPetrai.Start(actor, spell.ActionId, Actors.GetValueOrDefault(spell.TargetId), Activation(actor, 1));
                break;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private bool FinishAlthyk(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsAlthyk) return false;
        if (actor.NativeNpc)
        {
            if (rule.Component == "Axioma") AlthykAxioma.Finish(spell.ActionId);
            if (rule.Component == "Hydrostasis") AlthykHydrostasis.Finish(spell.ActionId);
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void AlthykRuleStatus(BozjaActor actor, BozjaRule rule, ReplayStatus status, bool gain)
    {
        var slot = ViewerSlot(actor);
        switch (rule.Component)
        {
            case "SpinnersWheelSelect": AlthykSelection.Status(slot, status, gain); break;
            case "SpinnersWheelStayMove": AlthykStayMove.Status(slot, status, gain); break;
            case "SpinnersWheelArcaneAttraction":
            case "SpinnersWheelAttractionReversed": althykGazes[rule.Component].Status(slot, status, gain); break;
        }
    }

    private void AlthykStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (IsAlthyk && Active)
            foreach (var rule in althykRules) AlthykRuleStatus(actor, rule, status, gain);
    }

    private void AlthykEffect(uint action)
    {
        if (!IsAlthyk || !Active) return;
        foreach (var rule in althykRules)
        {
            if (rule.Component == "Hydrorythmos") AlthykHydrorythmos.Effect(action, Now);
            if (rule.Component == "Petrai") AlthykPetrai.Effect(action);
            if (rule.Actions.Contains(action)) althykCounts[rule.Component] = AlthykCount(rule.Component) + 1;
        }
    }

    private void AlthykMap(byte index, uint state)
    {
        if (IsAlthyk && Active && AlthykHas("Axioma")) AlthykAxioma.Map(index, state, Center);
    }

    private void UpdateAlthyk()
    {
        if (!IsAlthyk || !Active) return;
        // Phase end precedes the module's lazy Nymeia lookup.
        if ((Primary == null || Primary.Destroyed || Primary.Actor.Dead)
            && (AlthykNymeia == null || AlthykNymeia.Destroyed || AlthykNymeia.Actor.Dead))
        {
            Active = false; Completed = true; ClearAlthyk(); Casts.Clear(); return;
        }
        AlthykTimeline?.Update();
        AlthykNymeia ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x3CE0 && !a.Destroyed);
    }

    private IEnumerable<BozjaAoe> AlthykVisible(BozjaRule rule)
    {
        if (!IsAlthyk) yield break;
        var views = rule.Component == "Hydrorythmos" ? AlthykHydrorythmos.Visible(Center)
            : rule.Component == "Axioma" && AlthykAxioma.Visible is { } rift ? [rift] : Enumerable.Empty<SuperiorFlightAoe>();
        var index = 0;
        foreach (var view in views)
        {
            var key = (rule, index++);
            if (!althykViewIds.TryGetValue(key, out var generation)) althykViewIds.Add(key, generation = ++serial);
            yield return new(new(generation, rule, Primary!, view.Origin, view.Rotation, view.Activation)
                { ShapeOverride = view.Shape }, view.Danger, view.Risky,
                rule.Component == "Axioma" && AlthykAxioma.ShouldBeInZone);
        }
    }

    private IEnumerable<BozjaEye> AlthykEyes(BozjaActor viewer)
    {
        if (!IsAlthyk || !Active) yield break;
        foreach (var (name, gaze) in althykGazes)
            if (gaze.Eye(ViewerSlot(viewer)) is { } eye)
                yield return eye with { Rule = althykRules.Single(r => r.Component == name) };
    }

    private IReadOnlyList<(int Slot, BozjaActor Actor)> AlthykMembers()
        => Party.Where(p => p.Slot is >= 0 and < 64 && Actors.ContainsKey(p.EntityId))
            .Select(p => (p.Slot, Actors[p.EntityId])).ToArray();

    private IEnumerable<BozjaHint> AlthykHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAlthyk) yield break;
        if (althykGazes.TryGetValue(rule.Component, out var gaze) && gaze.Eye(ViewerSlot(viewer)) is { } eye
            && DistanceSquared(eye.Position, viewer.Actor.Position) <= eye.Range * eye.Range && EyeDanger(eye, viewer.Actor))
            yield return new(eye.Inverted ? "Face the eye!" : "Turn away from gaze!");
        if (rule.Component == "Axioma" && AlthykAxioma.Hint(viewer.Actor.Position) is { } rift) yield return rift;
        if (rule.Component == "SpinnersWheelStayMove" && AlthykStayMove.Hint(ViewerSlot(viewer), viewer.Actor,
            althykPreviousPositions.GetValueOrDefault(viewer, viewer.Actor.Position), Now) is { } stay) yield return stay;
        if (rule.Component == "Petrai")
            foreach (var hint in AlthykPetrai.Hints(viewer, AlthykMembers())) yield return hint;
        if (rule.Component == "Hydrostasis" && AlthykMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
    }

    internal IEnumerable<(Vector3 From, Vector3 To, DateTime Activation)> AlthykMovements(BozjaActor viewer)
        => IsAlthyk && Active && AlthykHas("Hydrostasis") ? AlthykHydrostasis.Movements(viewer.Actor.Position,
            activation => WindImmune(viewer, activation)) : [];

    private IEnumerable<BozjaZone> AlthykNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAlthyk) yield break;
        if (rule.Component == "Petrai")
            foreach (var zone in AlthykPetrai.Navigation(viewer, AlthykMembers())) yield return zone;
        if (rule.Component is "Axioma" or "Hydrorythmos")
            foreach (var aoe in AlthykVisible(rule))
                yield return new($"althyk/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
    }
}
