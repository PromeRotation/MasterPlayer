using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMenphina => Definition.Key == "A24Menphina";
    internal bool HasMenphinaDrawing => IsMenphina && Primary != null && !Completed;
    internal BozjaDelubrumTimeline? MenphinaTimeline { get; private set; }
    internal MenphinaMidnightFrost MenphinaFrost { get; private set; } = new();
    internal MenphinaWinterHalo MenphinaHalo { get; private set; } = new();
    private readonly List<BozjaRule> menphinaRules = [];
    private readonly Dictionary<string, int> menphinaCounts = [];
    private readonly Dictionary<(BozjaRule Rule, int Index), BozjaCast> menphinaViews = [];
    private List<BozjaActor>? menphinaPillars;
    internal IReadOnlyList<BozjaActor> MenphinaPillars
        => menphinaPillars ??= Actors.Values.Where(a => a.Actor.Oid == 0x3E79).ToList();
    internal IEnumerable<BozjaActor> MenphinaActivePillars
        => MenphinaPillars.Where(a => a.Actor.Targetable && !a.Actor.Dead);
    internal bool MenphinaHas(string component) => menphinaRules.Any(r => r.Component == component);
    internal int MenphinaCount(string component) => component switch
    {
        "MidnightFrostWaxingClaw" => MenphinaFrost.NumCasts,
        "WinterHalo" => MenphinaHalo.NumCasts,
        _ => menphinaCounts.GetValueOrDefault(component),
    };
    internal int MenphinaCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    private void BeginMenphina()
    {
        MenphinaTimeline = new(this);
        MenphinaTimeline.Begin();
    }

    internal void ActivateMenphina(string component)
    {
        // ActivateComponent replaces an existing instance, appends the new
        // instance and then replays current NPC casts in Actor enumeration order.
        DeactivateMenphina(component);
        var rule = Definition.Rules.Single(r => r.Component == component);
        if (component == "CeremonialPillar") _ = MenphinaPillars;
        if (component == "MidnightFrostWaxingClaw") MenphinaFrost = new();
        if (component == "WinterHalo") MenphinaHalo = new();
        menphinaRules.Add(rule);
        foreach (var actor in Actors.Values)
            if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
    }

    internal void DeactivateMenphina(string component)
    {
        var rule = menphinaRules.FirstOrDefault(r => r.Component == component);
        if (rule == null) return;
        menphinaRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        SeekerBaits.RemoveAll(b => b.Rule == rule);
        menphinaCounts.Remove(component);
        ResetStacks(rule);
        foreach (var key in menphinaViews.Keys.Where(k => k.Rule == rule).ToArray()) menphinaViews.Remove(key);
    }

    private void ClearMenphina()
    {
        MenphinaTimeline?.Stop();
        MenphinaTimeline = null;
        foreach (var rule in menphinaRules.ToArray()) DeactivateMenphina(rule.Component);
        menphinaCounts.Clear();
        menphinaViews.Clear();
        menphinaPillars = null;
        MenphinaFrost.Clear();
        MenphinaHalo.Clear();
    }

    private bool StartMenphina(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMenphina) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "MidnightFrostWaxingClaw":
                MenphinaFrost.Start(spell.ActionId, spell.Location, spell.Rotation ?? 0, Activation(actor));
                return true;
            case "WinterHalo":
                MenphinaHalo.Start(spell.ActionId, spell.Location, spell.Rotation ?? 0, Activation(actor));
                return true;
            case "LunarKiss":
            case "BlueMoon":
            case "RiseOfTheTwinMoons":
                return true;
            default:
                return false;
        }
    }

    private bool FinishMenphina(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsMenphina) return false;
        if (rule.Component == "MidnightFrostWaxingClaw")
        {
            if (actor.NativeNpc) MenphinaFrost.Finish(spell.ActionId);
            return true;
        }
        if (rule.Component == "WinterHalo")
        {
            if (actor.NativeNpc) MenphinaHalo.Finish(spell.ActionId);
            return true;
        }
        return rule.Component is "LunarKiss" or "BlueMoon" or "RiseOfTheTwinMoons";
    }

    private void MenphinaIcon(BozjaActor actor, uint icon)
    {
        if (!IsMenphina || !Active || icon != 412 || Primary == null) return;
        if (menphinaRules.FirstOrDefault(r => r.Component == "LunarKiss") is { } rule)
            SeekerBaits.Add(new(++serial, rule, Primary, actor, 0, default));
    }

    private void MenphinaEffect(uint action)
    {
        if (!IsMenphina) return;
        foreach (var rule in menphinaRules)
        {
            if (!rule.Actions.Contains(action)) continue;
            // SimpleAOEs and CastCounter count Effect, not ordinary Finish.
            if (rule.Component is not ("MidnightFrostWaxingClaw" or "WinterHalo"))
                menphinaCounts[rule.Component] = MenphinaCount(rule.Component) + 1;
            if (rule.Component == "LunarKiss") SeekerBaits.RemoveAll(b => b.Rule == rule);
        }
    }

    private IEnumerable<BozjaAoe> MenphinaVisible(BozjaRule rule)
    {
        if (!IsMenphina) yield break;
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "MidnightFrostWaxingClaw" => MenphinaFrost.Aoes,
            "WinterHalo" => MenphinaHalo.Aoes,
            _ => [],
        };
        var index = 0;
        foreach (var aoe in list)
        {
            var key = (rule, index++);
            if (!menphinaViews.TryGetValue(key, out var cast) || cast.Origin != aoe.Origin
                || cast.Rotation != aoe.Rotation || cast.Activation != aoe.Activation || cast.Shape != aoe.Shape)
                menphinaViews[key] = cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape };
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> MenphinaPriorityPlayers(BozjaActor viewer)
    {
        if (!IsMenphina || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
            var interesting = SeekerBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor));
            if (danger || interesting) yield return (member.Slot, actor, danger);
        }
    }

    internal Vector3 MenphinaMarkerPoint(Vector3 point)
    {
        var offset = point - Center;
        offset.Y = 0;
        var length = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
        return Center + (length > 25 ? offset * (25 / length) : offset);
    }

    internal IEnumerable<BozjaActor> MenphinaDrawEnemies()
    {
        if (!HasMenphinaDrawing) yield break;
        if (MenphinaHas("CeremonialPillar"))
            foreach (var pillar in MenphinaPillars)
                if (!pillar.Destroyed && !pillar.Actor.Dead && pillar.Actor.Targetable) yield return pillar;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }) yield return Primary;
    }

    private void UpdateMenphina()
    {
        if (!IsMenphina || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false;
            Completed = true;
            ClearMenphina();
            Casts.Clear();
            return;
        }
        MenphinaTimeline?.Update();
    }
}
