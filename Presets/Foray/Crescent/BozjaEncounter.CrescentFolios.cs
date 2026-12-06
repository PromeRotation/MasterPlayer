using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentFolios => Definition.Key == "CE214ForbiddenFolios";
    internal CrescentFoliosCovers CrescentCovers { get; private set; } = new();
    internal CrescentFoliosLines CrescentWriting { get; private set; } = new();
    internal CrescentFoliosSectors CrescentKnowledge { get; private set; } = new();
    private CrescentValidatedAoes crescentFoliosBasic = new();
    private CrescentValidatedAoes crescentFoliosThunder = new();
    private readonly List<BozjaCast> crescentBookPending = [];
    private readonly List<BozjaCast> crescentBookVisible = [];
    private Random crescentBookRandom = new();
    private bool crescentBlotFullSet;

    private void ClearCrescentFolios()
    {
        CrescentCovers = new();
        CrescentWriting = new();
        CrescentKnowledge = new();
        crescentFoliosBasic = new();
        crescentFoliosThunder = new();
        crescentBookPending.Clear();
        crescentBookVisible.Clear();
        crescentBookRandom = new();
        crescentBlotFullSet = false;
    }

    private void StartCrescentFolios(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCrescentFolios) return;
        var cast = actor.Cast!;
        var activation = Activation(actor);
        if (rule.Component == "BasicAOEs" && CrescentFoliosCatalog.BasicShape(cast.ActionId) is { } shape)
            crescentFoliosBasic.Start(cast.ActionId, actor.Actor.Id, shape,
                cast.ActionId is 0xB8C5 or 0xB8C9 ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, activation, cast.EffectSeen, Now);
        if (rule.Component == "CoverToCoverSequence") CrescentCovers.Start(actor, activation);
        if (rule.Component == "ThunderII")
            crescentFoliosThunder.Start(cast.ActionId, actor.Actor.Id, RayRectangleTemplate.Symmetric(5, 50),
                actor.Actor.Position, cast.Rotation ?? 0, activation, cast.EffectSeen, Now);
        if (rule.Component == "HorizontalRule") CrescentWriting.Start(actor, activation, Now);
        if (rule.Component == "KnowledgeSectors") CrescentKnowledge.Start(actor, activation, Now);
        if (rule.Component != "BookDropTower") return;
        var tower = new BozjaCast(++serial, rule, actor, cast.Location with { Y = 0 }, 0, activation);
        crescentBookPending.Add(tower);
        crescentBookVisible.Add(tower);
        if (crescentBookPending.Count < 5) return;
        var index = crescentBookRandom.Next(crescentBookPending.Count);
        Casts.Add(crescentBookPending[index]);
        crescentBookPending.RemoveAt(index);
        crescentBookPending.Clear();
    }

    private void FinishCrescentFolios(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsCrescentFolios) return;
        if (rule.Component == "BasicAOEs")
            crescentFoliosBasic.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "CoverToCoverSequence") CrescentCovers.Finish(actor, cast, Now);
        if (rule.Component == "ThunderII")
            crescentFoliosThunder.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "HorizontalRule") CrescentWriting.Finish(actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "KnowledgeSectors") CrescentKnowledge.Remove(actor.Actor.Id);
        if (rule.Component != "BookDropTower") return;
        Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
        crescentBookVisible.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
        crescentBookPending.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
    }

    private void CrescentFoliosEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsCrescentFolios) return;
        if (CrescentFoliosCatalog.BasicShape(action) != null)
            crescentFoliosBasic.Effect(action, actor.Actor.Id, sequence, Now);
        if (action == 0xB8DC) crescentFoliosThunder.Effect(action, actor.Actor.Id, sequence, Now);
        if (action == 0xB8CA) CrescentWriting.Effect(actor.Actor.Id, sequence, Now);
        if (CrescentFoliosSectors.Config(action) != null) CrescentKnowledge.Effect(actor.Actor.Id, sequence);
    }

    private void UpdateCrescentFolios()
    {
        if (!IsCrescentFolios) return;
        crescentFoliosBasic.Prune(Now);
        crescentFoliosThunder.Prune(Now);
        CrescentCovers.Update(Now);
        CrescentWriting.Update(Now);
        CrescentKnowledge.Update(Now);
        crescentBookPending.RemoveAll(c => Now > c.Activation.AddSeconds(2d));
        crescentBookVisible.RemoveAll(c => Now > c.Activation.AddSeconds(2d));
        Casts.RemoveAll(c => c.Rule.Component == "BookDropTower" && Now > c.Activation.AddSeconds(2d));
    }

    private void CrescentFoliosDeath(ulong id, bool destroyed)
    {
        if (!IsCrescentFolios) return;
        crescentFoliosBasic.RemoveActor(id);
        crescentFoliosThunder.RemoveActor(id);
        CrescentWriting.Remove(id);
        CrescentKnowledge.Remove(id);
        if (destroyed) CrescentCovers.Destroy(id);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentFoliosVisible(BozjaRule rule, BozjaActor? viewer)
    {
        if (!IsCrescentFolios) return [];
        return rule.Component switch
        {
            "BasicAOEs" => crescentFoliosBasic.Visible(Now, 2.25d),
            "CoverToCoverSequence" => CrescentCovers.Visible(Now),
            "ThunderII" => CrescentFoliosThunderViews(),
            "HorizontalRule" => CrescentWriting.Visible(Now),
            "KnowledgeSectors" when viewer != null => CrescentKnowledge.Visible(Center,
                viewer.Actor.ForayLevel ?? 0, CrescentFoliosSectors.Correction(viewer), Now),
            _ => [],
        };
    }

    private IEnumerable<SuperiorFlightAoe> CrescentFoliosThunderViews()
    {
        var values = crescentFoliosThunder.Visible(Now, .25d).ToArray();
        if (values.Length == 0) yield break;
        var reference = values[0].Activation;
        if (crescentFoliosBasic.Pending.FirstOrDefault().Aoe is { } first && first.Activation < reference)
            reference = first.Activation;
        var deadline = reference.AddSeconds(.25d);
        foreach (var view in values)
        {
            view.Risky = view.Activation <= deadline;
            view.Danger = view.Risky;
            yield return view;
        }
    }

    private IEnumerable<BozjaZone> CrescentFoliosBasicNavigation(BozjaRule rule)
    {
        if (!IsCrescentFolios || rule.Component != "BasicAOEs") yield break;
        // Source ActiveAOEs grades copies. Its custom AI deliberately reads
        // the original pending Risky values, including distant visible rows.
        var views = CrescentCEVisible(rule).ToArray();
        var blot = crescentFoliosBasic.Pending.Where(p => p.Action == 0xB8C5).ToList();
        foreach (var pending in crescentFoliosBasic.Pending.Where(p => p.Action != 0xB8C5))
        {
            var view = views.First(a => a.Cast.Origin == pending.Aoe.Origin
                && a.Cast.Activation == pending.Aoe.Activation && ReferenceEquals(a.Cast.Shape, pending.Aoe.Shape));
            if (pending.Aoe.Risky) yield return new($"crescent/folios/basic/{view.Cast.Generation}", rule.Component,
                view.Cast.Activation, view.Cast.Shape, view.Cast.Origin, view.Cast.Rotation);
        }
        if (blot.Count == 0)
        {
            crescentBlotFullSet = false;
            yield break;
        }
        blot.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
        var groups = new List<List<SuperiorFlightAoe>>();
        foreach (var p in blot)
        {
            if (groups.Count == 0 || Math.Abs((p.Aoe.Activation - groups[^1][0].Activation).TotalSeconds) > 1d)
                groups.Add([p.Aoe]);
            else groups[^1].Add(p.Aoe);
        }
        if (groups.Count >= 3) crescentBlotFullSet = true;
        var hideThird = groups.Count == 3 && Now < groups[0][0].Activation;
        for (var i = 0; i < groups.Count; ++i)
        {
            var activation = groups[i][0].Activation;
            if (activation <= Now) continue;
            var second = false;
            if (groups.Count == 3) second = i == 1;
            else if (groups.Count == 2 && crescentBlotFullSet) second = i == 0;
            else if (groups.Count == 2) second = i == 1;
            var third = groups.Count == 3 && i == 2 || groups.Count == 2 && crescentBlotFullSet && i == 1;
            if (third && hideThird) continue;
            foreach (var aoe in groups[i])
            {
                var view = views.First(a => a.Cast.Origin == aoe.Origin && a.Cast.Activation == aoe.Activation
                    && ReferenceEquals(a.Cast.Shape, aoe.Shape));
                if (aoe.Risky) yield return new($"crescent/folios/blot/{view.Cast.Generation}", rule.Component,
                    second ? Now : activation, view.Cast.Shape, view.Cast.Origin, view.Cast.Rotation);
            }
        }
    }

    private IEnumerable<BozjaHint> CrescentFoliosHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentFolios || rule.Component != "KnowledgeSectors" || !CrescentKnowledge.HasPending) yield break;
        var correction = CrescentFoliosSectors.Correction(viewer);
        var level = viewer.Actor.ForayLevel ?? 0;
        if (level <= 0 || correction == 0)
            yield return new("Knowledge level unavailable - all sectors marked dangerous");
        else
            yield return new($"Knowledge level {level + correction} (base {level} + {correction})");
    }
}
