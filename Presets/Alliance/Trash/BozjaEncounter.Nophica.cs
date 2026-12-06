using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsNophica => Definition.Key == "A21Nophica";
    internal bool HasNophicaDrawing => IsNophica && Primary != null && !Completed;
    internal BozjaDelubrumTimeline? NophicaTimeline { get; private set; }
    internal NophicaArena NophicaArena { get; private set; } = new(NophicaCatalog.Center);
    internal NophicaMatronsBreath? NophicaBreath { get; private set; }
    internal NophicaSowingCircle NophicaSowing { get; private set; } = new();
    internal NophicaFloralHaze NophicaFloral { get; private set; } = new();
    private readonly List<BozjaRule> nophicaRules = [];
    private readonly Dictionary<string, int> nophicaCounts = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> nophicaViews = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<uint, List<BozjaActor>> nophicaSafeActors = [];

    internal bool NophicaHas(string component) => nophicaRules.Any(r => r.Component == component);
    internal int NophicaCount(string component) => component switch
    {
        "MatronsBreath" => NophicaBreath?.NumCasts ?? 0,
        "SowingCircle" => NophicaSowing.NumCasts,
        _ => nophicaCounts.GetValueOrDefault(component),
    };
    internal int NophicaCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    private List<BozjaActor> NophicaSafe(uint oid)
    {
        if (!nophicaSafeActors.TryGetValue(oid, out var list))
            nophicaSafeActors.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    private void BeginNophica()
    {
        ActivateNophica("ArenaBounds");
        NophicaTimeline = new(this);
        NophicaTimeline.Begin();
    }

    internal void ActivateNophica(string component)
    {
        DeactivateNophica(component);
        var rule = Definition.Rules.Single(r => r.Component == component);
        switch (component)
        {
            case "ArenaBounds": NophicaArena = new(Center); break;
            case "FloralHaze": NophicaFloral = new(); break;
            case "MatronsBreath":
                // Resolve both complete lazy lists before replaying any Created.
                NophicaBreath = new(NophicaSafe(0x1EB845), NophicaSafe(0x1EB846));
                break;
            case "SowingCircle": NophicaSowing = new(); break;
        }
        nophicaRules.Add(rule);
        foreach (var actor in Actors.Values)
        {
            if (component == "MatronsBreath" && actor.NativeNpc) NophicaBreath!.Created(actor, Now);
            if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
            if (component == "FloralHaze")
                foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                    NophicaFloral.Status(actor.Actor.Id, status.Id, true, status.ExpiresAt);
        }
    }

    internal void DeactivateNophica(string component)
    {
        var rule = nophicaRules.FirstOrDefault(r => r.Component == component);
        if (rule == null) return;
        nophicaRules.Remove(rule);
        if (component == "MatronsBreath") NophicaBreath = null;
        if (component == "SowingCircle") NophicaSowing = new();
        if (component == "FloralHaze") NophicaFloral = new();
        Casts.RemoveAll(c => c.Rule == rule);
        nophicaCounts.Remove(component);
        ResetStacks(rule);
        foreach (var key in nophicaViews.Where(p => p.Value.Rule == rule).Select(p => p.Key).ToArray()) nophicaViews.Remove(key);
    }

    private void ClearNophica()
    {
        NophicaTimeline?.Stop();
        NophicaTimeline = null;
        foreach (var rule in nophicaRules.ToArray()) DeactivateNophica(rule.Component);
        nophicaCounts.Clear();
        nophicaViews.Clear();
        nophicaSafeActors.Clear();
        NophicaBreath = null;
        NophicaArena = new(NophicaCatalog.Center);
        NophicaSowing = new();
        NophicaFloral = new();
    }

    private void NophicaCreated(BozjaActor actor)
    {
        if (!IsNophica) return;
        nophicaSafeActors.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        if (Active && actor.NativeNpc && NophicaHas("MatronsBreath")) NophicaBreath!.Created(actor, Now);
    }

    private bool StartNophica(BozjaActor actor, BozjaRule rule)
    {
        if (!IsNophica) return false;
        if (rule.Component == "SowingCircle")
            NophicaSowing.Start(new(++serial, rule, actor, default, 0, Activation(actor)),
                actor.Cast!, actor.Actor.Rotation, Activation(actor));
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private bool FinishNophica(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsNophica) return false;
        if (actor.NativeNpc && rule.Component == "SowingCircle") NophicaSowing.Finish(actor.Actor.Id, spell, Now);
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void NophicaEffect(uint action)
    {
        if (!IsNophica) return;
        foreach (var rule in nophicaRules.Where(r => r.Actions.Contains(action)))
        {
            if (rule.Component == "MatronsBreath") NophicaBreath!.Effect(action);
            else if (rule.Component != "SowingCircle")
                nophicaCounts[rule.Component] = NophicaCount(rule.Component) + 1;
        }
    }

    private void NophicaStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (IsNophica && Active && NophicaHas("FloralHaze"))
            NophicaFloral.Status(actor.Actor.Id, status.Id, gain, status.ExpiresAt);
    }

    private void NophicaMap(byte index, uint state)
    {
        if (!IsNophica || !Active || !NophicaHas("ArenaBounds")) return;
        NophicaArena.Map(index, state, Center, Now);
        Arena = NophicaArena.Bounds;
    }

    private IEnumerable<BozjaAoe> NophicaVisible(BozjaRule rule)
    {
        if (!IsNophica) yield break;
        if (rule.Component == "SowingCircle")
        {
            foreach (var aoe in NophicaSowing.Aoes) yield return aoe;
            yield break;
        }
        var list = rule.Component switch
        {
            "ArenaBounds" => NophicaArena.Aoes.AsEnumerable(),
            "MatronsBreath" => NophicaBreath!.Visible,
            _ => [],
        };
        foreach (var aoe in list)
        {
            if (!nophicaViews.TryGetValue(aoe, out var cast))
                nophicaViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> NophicaMovements(BozjaActor viewer)
        => IsNophica && Active && NophicaHas("FloralHaze")
            ? NophicaFloral.Movements(viewer.Actor.Id, viewer.Actor.Position, viewer.Actor.Rotation, Now) : [];

    private bool NophicaMarchUnsafe(BozjaActor viewer)
    {
        var movements = NophicaMovements(viewer).ToArray();
        return movements.Length != 0 && movements[^1].From != movements[^1].To && !Arena.Contains(movements[^1].To, 0);
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> NophicaPriorityPlayers(BozjaActor viewer)
    {
        if (!IsNophica || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            if (Casts.Any(c => ReferenceEquals(c.Target, actor) && (c.Rule.Kind == BozjaRuleKind.Stack
                || c.Rule.Kind == BozjaRuleKind.CircleBait && !c.Source.Actor.Dead)))
                yield return (member.Slot, actor);
        }
    }

    internal Vector3 NophicaMarkerPoint(Vector3 point)
    {
        var offset = point - Center;
        offset.Y = 0;
        var length = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
        return Center + (length > SampleRadius ? offset * (SampleRadius / length) : offset);
    }

    private void UpdateNophica()
    {
        if (!IsNophica || !Active) return;
        if (Primary == null || PrimaryPhaseComplete(Primary))
        {
            Active = false; Completed = true; ClearNophica(); Casts.Clear(); return;
        }
        NophicaTimeline?.Update();
        if (NophicaHas("SowingCircle")) NophicaSowing.Update(Now, ref serial);
    }
}
