using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCompanyOfStone => Definition.Key == "CE109CompanyOfStone";
    internal bool IsFlameOfDusk => Definition.Key == "CE110FlameOfDusk";
    internal bool IsSharkAttack => Definition.Key == "CE111SharkAttack";
    internal bool IsEternalWatch => Definition.Key == "CE112EternalWatch";
    internal CrescentCompany CrescentKnights { get; private set; } = new();
    internal CrescentMolt CrescentMolt { get; private set; } = new();
    internal CrescentShark CrescentShark { get; private set; } = new();
    internal CrescentSpheres CrescentSpheres { get; private set; } = new();
    internal BozjaActor? CrescentMegaloknight { get; private set; }

    private void ClearCrescentProjections()
    {
        CrescentKnights = new();
        CrescentMolt = new();
        CrescentShark = new();
        CrescentSpheres = new();
        CrescentMegaloknight = null;
    }

    private void BeginCrescentProjectionRule(BozjaRule rule, BozjaActor actor)
    {
        if (rule.Component != "WindStoneLightSurge") return;
        if (actor.NativeNpc) CrescentSpheres.Created(actor);
    }

    private void BeginCrescentProjectionStatuses(BozjaRule rule, BozjaActor actor)
    {
        foreach (var status in actor.Statuses)
        {
            if (status == null) continue;
            if (rule.Component == "WindStoneLightSurge") CrescentProjectionStatus(actor, status);
            if (rule.Component is "BlastKnuckles" or "MoltKB") ImmuneStatus(actor, status, true);
        }
    }

    private void CrescentProjectionStatus(BozjaActor actor, ReplayStatus status)
    {
        if (!IsEternalWatch || status.Id != 2536) return;
        CrescentSpheres.Status(actor, (ushort)status.Param,
            Casts.FirstOrDefault(c => c.Rule.Component == "AncientHoly")?.Activation);
    }

    private void StartCrescentProjection(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var action = cast.ActionId;
        var remaining = Total(cast) + .3f - actor.Elapsed;
        if (IsCompanyOfStone) CrescentKnights.Start(actor, rule, Center, Now, remaining, ref serial);
        if (IsFlameOfDusk && rule.Component == "MoltAOEs")
            CrescentMolt.Start(action, actor.Actor.Position, cast.Location, cast.Rotation ?? 0, Now, remaining);
        if (IsSharkAttack && rule.Component is "TidalGuillotine" or "OpenWaterInside")
            CrescentShark.Start(action, actor, Now, remaining);
        if (IsEternalWatch && rule.Component == "WindStoneLightSurge")
            CrescentSpheres.Start(action, cast.Location, cast.Rotation ?? 0, Activation(actor), Activation(actor, 2.4d));
        if (rule.Component is "KnuckleDown" or "Lamplight" or "MarineMayhem" or "RadiantWave"
            && action == rule.Actions[0])
            CrescentRaidwides[rule] = Activation(actor, rule.Component == "KnuckleDown" ? .9d
                : rule.Component == "Lamplight" ? .9f : 1.2f);
    }

    private void FinishCrescentProjection(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsCompanyOfStone)
            CrescentKnights.Finish(cast.ActionId, actor.Actor.Id, cast.Location, cast.Rotation ?? 0, Center, Now);
        if (IsFlameOfDusk) CrescentMolt.Finish(cast.ActionId);
        if (IsSharkAttack && rule.Component == "TidalGuillotine") CrescentShark.Finish(cast.ActionId);
        if (IsEternalWatch && rule.Component == "WindStoneLightSurge")
            CrescentSpheres.Finish(cast.ActionId, actor.Actor.Id);
    }

    private void CrescentProjectionEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (IsCompanyOfStone) CrescentKnights.Effect(action, caster.Actor.Position, position ?? default, Now);
        if (IsFlameOfDusk && action == 41371)
            CrescentMolt.Activate(caster.Actor.Position, Actors.GetValueOrDefault(target), CrescentEnemies(0x46D2));
        if (IsSharkAttack && action == 41682) CrescentShark.Teleport(position ?? default, Now);
        if (IsSharkAttack && action == 43151) CrescentShark.Effect(caster.Actor.Position);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentProjectionVisible(BozjaRule rule)
        => rule.Component switch
        {
            "LineOfFireSpiritSlingCageOfFire" => CrescentKnights.Rects.Visible,
            "KnuckleCrusher" => CrescentKnights.VisibleCrushers,
            "SpinningSiege" => CrescentKnights.Rotations,
            "DualfistFlurry" => CrescentKnights.Exaflares,
            "MoltAOEs" => CrescentMolt.Aoes.Take(1).Where(a => a.Shape != null),
            "TidalGuillotine" or "OpenWaterInside" or "OpenWaterOutside" => CrescentShark.Visible(rule.Component),
            "WindStoneLightSurge" => CrescentSpheres.Visible,
            _ => [],
        };

    private IEnumerable<BozjaZone> CrescentProjectionNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (IsCompanyOfStone && rule.Component == "KnuckleCrusher" && CrescentKnights.CrusherMidpoint != default
            && CrescentKnights.CrusherCasts < 2 && CrescentKnights.Crushers.Pending.Count != 0)
            yield return new("crescent/knights/crusher-safe", rule.Component, CrescentKnights.Crushers.Pending[^1].Aoe.Activation,
                null, default, 0, [CrescentKnights.CrusherMidpoint], JoinRadius: 3);
        if (IsCompanyOfStone && rule.Component == "SpinningSiege" && CrescentKnights.Sequences.Count == 4 && CrescentKnights.SiegeCasts < 20)
            yield return new("crescent/knights/siege-safe", rule.Component, CrescentKnights.Sequences[0].Activation,
                null, default, 0, [CrescentKnights.SiegeMidpoint], JoinRadius: 5);
        var kb = rule.Component == "BlastKnuckles" ? CrescentKnights.Knockback
            : rule.Component == "MoltKB" ? CrescentMolt.Knockback : null;
        if (kb is not { } knockback || WindImmune(viewer, knockback.Activation)) yield break;
        var rects = rule.Component == "BlastKnuckles"
            ? CrescentKnights.Rects.Pending.Take(5).Select(p => (p.Aoe.Origin, p.Aoe.Rotation)).ToArray() : [];
        yield return new("crescent/kb/" + rule.Component, rule.Component, knockback.Activation,
            new CrescentKnockbackTemplate(Center, knockback.Origin, rule.Component == "BlastKnuckles" ? 15 : 20,
                rule.Component == "BlastKnuckles" ? 20 : 18, rects), Center, 0);
    }

    private IEnumerable<BozjaHint> CrescentProjectionHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsCompanyOfStone && rule.Component == "KnuckleCrusher" && CrescentKnights.CrusherMidpoint != default && CrescentKnights.CrusherCasts < 2)
            yield return new("Stay near dodge spot!", DistanceSquared(viewer.Actor.Position, CrescentKnights.CrusherMidpoint) > 9);
        if (IsCompanyOfStone && rule.Component == "SpinningSiege" && CrescentKnights.Sequences.Count == 4 && CrescentKnights.SiegeCasts < 20)
            yield return new("Stay in safe area!", DistanceSquared(viewer.Actor.Position, CrescentKnights.SiegeMidpoint) > 25);
        var kb = rule.Component == "BlastKnuckles" ? CrescentKnights.Knockback
            : rule.Component == "MoltKB" ? CrescentMolt.Knockback : null;
        if (kb is not { } knockback || WindImmune(viewer, knockback.Activation)) yield break;
        if (viewer.Actor.Position.X == knockback.Origin.X && viewer.Actor.Position.Z == knockback.Origin.Z) yield break;
        var movement = new CrescentKnockbackTemplate(Center, knockback.Origin, rule.Component == "BlastKnuckles" ? 15 : 20,
            20, []);
        var destination = movement.Project(viewer.Actor.Position);
        if (!Arena.Contains(destination, 0) || rule.Component == "BlastKnuckles"
            && CrescentKnights.Rects.Visible.Any(a => new BozjaZone("", "", a.Activation, a.Shape, a.Origin, a.Rotation)
                .Distance(destination.X, destination.Z) <= 0))
            yield return new("About to be knocked into danger!");
    }

    internal IEnumerable<(Vector3 Origin, float Radius)> CrescentProjectionSafespots(BozjaRule rule)
    {
        if (!Active || !IsCompanyOfStone) yield break;
        if (rule.Component == "KnuckleCrusher" && CrescentKnights.CrusherMidpoint != default && CrescentKnights.CrusherCasts < 2)
            yield return (CrescentKnights.CrusherMidpoint, 2);
        if (rule.Component == "SpinningSiege" && CrescentKnights.Sequences.Count == 4 && CrescentKnights.SiegeCasts < 20)
            yield return (CrescentKnights.SiegeMidpoint, 4);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> CrescentProjectionMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active) yield break;
        if (IsCompanyOfStone && rule.Component == "KnuckleCrusher"
            && CrescentKnights.CrusherMidpoint != default && CrescentKnights.CrusherCasts < 2)
            yield return (viewer.Actor.Position, CrescentKnights.CrusherMidpoint);
        var kb = rule.Component == "BlastKnuckles" ? CrescentKnights.Knockback
            : rule.Component == "MoltKB" ? CrescentMolt.Knockback : null;
        if (kb is not { } knockback || WindImmune(viewer, knockback.Activation)
            || viewer.Actor.Position.X == knockback.Origin.X && viewer.Actor.Position.Z == knockback.Origin.Z) yield break;
        var movement = new CrescentKnockbackTemplate(Center, knockback.Origin, rule.Component == "BlastKnuckles" ? 15 : 20, 20, []);
        yield return (viewer.Actor.Position, movement.Project(viewer.Actor.Position));
    }
}
