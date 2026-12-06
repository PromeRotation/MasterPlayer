using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentWeb => Definition.Key == "CE213WebOfTerror";
    internal CrescentWebPath CrescentWebPath { get; private set; } = new();
    internal List<(BozjaActor Source, BozjaActor Target)> CrescentWebLinks { get; } = [];
    internal HashSet<ulong> CrescentWebSeenSources { get; } = [];
    private CrescentValidatedAoes crescentConformity = new();
    private CrescentValidatedAoes crescentBedrock = new();
    private SuperiorFlightAoe[]? crescentWebBoundary;

    private void ClearCrescentWeb()
    {
        CrescentWebPath = new();
        CrescentWebLinks.Clear();
        CrescentWebSeenSources.Clear();
        crescentConformity = new();
        crescentBedrock = new();
        crescentWebBoundary = null;
    }

    private void StartCrescentWeb(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentWeb) return;
        var cast = actor.Cast!;
        if (rule.Component == "ArachnidFunnelPath" && cast.ActionId == 0xC4C3)
            CrescentWebPath.Start(actor, CrescentEnemies(0x4DFB), Actors, Now, Activation(actor));
        if (CrescentWebCatalog.ShapeFor(cast.ActionId) is not { } shape) return;
        var state = rule.Component == "Conformity" ? crescentConformity : crescentBedrock;
        state.Start(cast.ActionId, actor.Actor.Id, shape, actor.Actor.Position,
            cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
    }

    private void FinishCrescentWeb(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsCrescentWeb) return;
        if (rule.Component == "ArachnidFunnelPath" && cast.ActionId == 0xC4C3) CrescentWebPath.Finish(Actors);
        if (CrescentWebCatalog.ShapeFor(cast.ActionId) != null)
            (rule.Component == "Conformity" ? crescentConformity : crescentBedrock)
                .Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
    }

    private void CrescentWebEffect(BozjaActor actor, uint action, ulong target, uint sequence)
    {
        if (!IsCrescentWeb) return;
        CrescentWebPath.Effect(actor, action, target, Actors);
        if (CrescentWebCatalog.ShapeFor(action) != null)
            (action is 0xC4C8 or 0xC4C9 ? crescentConformity : crescentBedrock)
                .Effect(action, actor.Actor.Id, sequence, Now);
    }

    private void UpdateCrescentWeb()
    {
        if (!IsCrescentWeb) return;
        crescentConformity.Prune(Now);
        crescentBedrock.Prune(Now);
        CrescentWebPath.Update(Actors, Center, Now);
    }

    private void CrescentWebDeath(ulong id, bool destroyed)
    {
        if (!IsCrescentWeb) return;
        crescentConformity.RemoveActor(id);
        crescentBedrock.RemoveActor(id);
        if (!destroyed) return;
        CrescentWebPath.Destroy(id);
        CrescentWebLinks.RemoveAll(p => p.Source.Actor.Id == id || p.Target.Actor.Id == id);
        CrescentWebSeenSources.Remove(id);
    }

    private void CrescentWebTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!Active || !IsCrescentWeb) return;
        if (!remove && (tether.Id is not (0x1A4 or 0x198) || !Actors.ContainsKey(tether.Target))) return;
        CrescentWebLinks.RemoveAll(p => p.Source.Actor.Id == source.Actor.Id && p.Target.Actor.Id == tether.Target
            || p.Target.Actor.Id == source.Actor.Id && p.Source.Actor.Id == tether.Target);
        if (remove) return;
        CrescentWebLinks.Add((source, Actors[tether.Target]));
        CrescentWebSeenSources.Add(source.Actor.Id);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentWebVisible(BozjaRule rule)
    {
        if (!IsCrescentWeb) return [];
        return rule.Component switch
        {
            "LethalBoundary" => crescentWebBoundary ??= [new(new DonutTemplate(19.5f, 30), Center, 0, default)],
            "Conformity" => crescentConformity.Visible(Now, double.PositiveInfinity),
            "BedrockUplift" => crescentBedrock.Visible(Now, .25d).Take(6),
            "ArachnidFunnelPath" => CrescentWebPath.Visible(Now),
            _ => [],
        };
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> CrescentWebLines()
    {
        if (!Active || !IsCrescentWeb) yield break;
        foreach (var (source, target) in CrescentWebLinks)
            if (!source.Destroyed && !source.Actor.Dead && !target.Destroyed && !target.Actor.Dead)
                yield return (source.Actor.Position, target.Actor.Position);
    }
}
