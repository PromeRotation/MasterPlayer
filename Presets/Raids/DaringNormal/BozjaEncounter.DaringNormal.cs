using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDaringNormal => Definition == DaringNormalCatalog.Definition;
    internal bool HasDaringDrawing => IsDaringNormal && !Completed && Primary != null;

    private BozjaActor? daringDeepBlue;

    private BozjaActor? daringTankSource, daringTankTarget;
    private DateTime daringTankActivation;

    private readonly List<BozjaCast> daringDeepImpacts = [];
    private readonly List<BozjaCast> daringCutbackBaits = [];
    private readonly List<BozjaCast> daringCutbackPuddles = [];
    private readonly List<BozjaCast> daringInfernoPuddles = [];
    private readonly List<(BozjaCast Cast, uint Action)> daringMaelstroms = [];
    private readonly List<BozjaCast> daringHotPuddles = [];
    private readonly List<BozjaCast> daringSickSwells = [];
    private BozjaActor? daringPyroTarget;
    private readonly List<BozjaCast> daringPyroPuddles = [];
    private DateTime daringXtremeActivation;
    private readonly List<(ulong OriginId, ulong TargetId, uint Icon)> daringSnapPairs = [];
    private readonly List<BozjaCast> daringSnapPuddles = [];

    private static readonly FanTemplate DaringCutbackShape = new(60f, 60f * (MathF.PI / 180f));
    private static readonly FanTemplate DaringMaelstrom30Shape = new(60f, 30f * (MathF.PI / 180f));
    private static readonly FanTemplate DaringMaelstrom15Shape = new(60f, 15f * (MathF.PI / 180f));
    private static readonly FanTemplate DaringSnapShape = new(60f, 40f * (MathF.PI / 180f));

    private BozjaRule DaringRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearDaringNormal()
    {
        daringDeepBlue = null;
        daringTankSource = daringTankTarget = null;
        daringTankActivation = default;
        daringDeepImpacts.Clear();
        daringCutbackBaits.Clear();
        daringCutbackPuddles.Clear();
        daringInfernoPuddles.Clear();
        daringMaelstroms.Clear();
        daringHotPuddles.Clear();
        daringSickSwells.Clear();
        daringPyroTarget = null;
        daringPyroPuddles.Clear();
        daringXtremeActivation = default;
        daringSnapPairs.Clear();
        daringSnapPuddles.Clear();
    }

    private void DaringDestroyed(BozjaActor actor)
    {
        if (!IsDaringNormal) return;
        var id = actor.Actor.Id;
        daringCutbackPuddles.RemoveAll(a => a.Source.Actor.Id == id);
        daringMaelstroms.RemoveAll(t => t.Cast.Source.Actor.Id == id);
        daringSnapPuddles.RemoveAll(a => a.Source.Actor.Id == id);
    }

    private bool StartDaringNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDaringNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "HotImpact":
                daringTankSource = actor;
                daringTankTarget = Actors.GetValueOrDefault(spell.TargetId);
                daringTankActivation = Activation(actor);
                break;
            case "DeepImpact":
                if (Actors.GetValueOrDefault(spell.TargetId) is { } target)
                    daringDeepImpacts.Add(new(++serial, rule, actor, default, 0, Activation(actor))
                    {
                        Target = target,
                        ShapeOverride = new CircleTemplate(6f),
                    });
                break;
            case "AlleyOopMaelstromSequential" when spell.ActionId is 46495 or 46496:
                var shape = spell.ActionId == 46495 ? DaringMaelstrom30Shape : DaringMaelstrom15Shape;
                daringMaelstroms.Add((new(++serial, rule, actor, actor.Actor.Position,
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
                {
                    ShapeOverride = shape,
                }, spell.ActionId));
                break;
            case "SickSwellKB":
                daringSickSwells.Add(new(++serial, rule, actor, spell.Location,
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                break;
            case "XtremeSpectacularRaidwide":
                daringXtremeActivation = Activation(actor);
                break;
        }
        return true;
    }

    private bool FinishDaringNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDaringNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "HotImpact" when ReferenceEquals(actor, daringTankSource):
                daringTankSource = daringTankTarget = null;
                break;
            case "AlleyOopMaelstromSequential" when spell.ActionId is 46495 or 46496:
                daringMaelstroms.RemoveAll(t => t.Cast.Source.Actor.Id == actor.Actor.Id && t.Action == spell.ActionId);
                break;
            case "SickSwellKB":
                var kbIdx = daringSickSwells.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
                if (kbIdx >= 0) daringSickSwells.RemoveAt(kbIdx);
                break;
        }
        return true;
    }

    private void DaringIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsDaringNormal || !Active || Primary == null) return;
        switch (icon)
        {
            case 664:
                daringCutbackBaits.Add(new(++serial, DaringRule("CutbackBlazeBait"), Primary, default, 0, Now.AddSeconds(5d))
                {
                    Target = Actors.GetValueOrDefault(targetId) ?? actor,
                    ShapeOverride = DaringCutbackShape,
                });
                break;
            case 659:
                Casts.Add(new(++serial, DaringRule("PyrotationStack"), actor, actor.Actor.Position, 0, Now.AddSeconds(5f))
                {
                    Target = actor,
                });
                daringPyroTarget = actor;
                break;
            case 651 or 665 when actor.Actor.Oid == 0x4AE7:
                if (Actors.GetValueOrDefault(targetId) is not { } snapTarget) return;
                var requiredStatus = icon == 651 ? 4975u : 4974u;
                if (!snapTarget.Statuses.Any(s => s?.Id == requiredStatus)) return;
                daringSnapPairs.Add((actor.Actor.Id, targetId, icon));
                break;
        }
    }

    private void DaringEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        if (!IsDaringNormal || !Active) return;
        switch (action)
        {
            case 46465:
                var diIdx = daringDeepImpacts.FindIndex(b => b.Source.Actor.Id == caster.Actor.Id);
                if (diIdx >= 0) daringDeepImpacts.RemoveAt(diIdx);
                break;
            case 46479:
                if (daringCutbackBaits.Count != 0) daringCutbackBaits.RemoveAt(0);
                daringCutbackPuddles.Add(new(++serial, DaringRule("CutbackBlazePersistent"), caster,
                    caster.Actor.Position, caster.Actor.Rotation, Now)
                {
                    ShapeOverride = DaringCutbackShape,
                });
                break;
            case 46471:
                var ruleInferno = DaringRule("AlleyOopInfernoPuddles");
                if (targets != null)
                    foreach (var tid in targets)
                    {
                        if (Actors.GetValueOrDefault(tid) is { } t)
                            daringInfernoPuddles.Add(new(++serial, ruleInferno, caster, t.Actor.Position, 0, Now)
                            {
                                ShapeOverride = new CircleTemplate(5f),
                            });
                    }
                else if (target != 0 && Actors.GetValueOrDefault(target) is { } singleT)
                    daringInfernoPuddles.Add(new(++serial, ruleInferno, caster, singleT.Actor.Position, 0, Now)
                    {
                        ShapeOverride = new CircleTemplate(5f),
                    });
                break;
            case 46495 or 46496:
                daringMaelstroms.RemoveAll(t => t.Cast.Source.Actor.Id == caster.Actor.Id && t.Action == action);
                break;
            case 46475:
                daringHotPuddles.Add(new(++serial, DaringRule("HotAerialFirePuddles"), caster,
                    (position ?? default) with { Y = 0 }, 0, Now.AddSeconds(1.5f))
                {
                    ShapeOverride = new CircleTemplate(6f),
                });
                break;
            case 46473:
                var pyroRule = DaringRule("PyrotationStack");
                var pyroIdx = Casts.FindIndex(c => c.Rule == pyroRule && c.Target?.Actor.Id == target);
                if (pyroIdx < 0) pyroIdx = Casts.FindIndex(c => c.Rule == pyroRule);
                if (pyroIdx >= 0)
                {
                    Casts.RemoveAt(pyroIdx);
                    ++NumFinishedStacks;
                    finishedStacks[pyroRule] = FinishedStacks(pyroRule) + 1;
                }
                if (daringPyroTarget != null)
                {
                    daringPyroPuddles.Add(new(++serial, DaringRule("PyrotationPuddles"), caster,
                        daringPyroTarget.Actor.Position, 0, Now)
                    {
                        ShapeOverride = new CircleTemplate(6f),
                    });
                    daringPyroTarget = null;
                }
                break;
            case 46555 or 47049:
                daringXtremeActivation = default;
                break;
            case 46506:
                daringSnapPairs.RemoveAll(p => p.Icon == 651);
                break;
            case 46505:
                daringSnapPairs.RemoveAll(p => p.Icon == 665);
                daringSnapPuddles.Add(new(++serial, DaringRule("BlastingSnapPersistent"), caster,
                    caster.Actor.Position, caster.Actor.Rotation, Now)
                {
                    ShapeOverride = DaringSnapShape,
                });
                break;
            case 46466 or 46467:
                daringCutbackPuddles.Clear();
                daringInfernoPuddles.Clear();
                daringHotPuddles.Clear();
                daringPyroPuddles.Clear();
                daringPyroTarget = null;
                daringSnapPairs.Clear();
                daringSnapPuddles.Clear();
                break;
        }
    }

    private void UpdateDaringNormal()
    {
        if (!IsDaringNormal) return;
        daringDeepBlue ??= Actors.Values.Where(a => a.Actor.Oid == 0x4B54 && !a.Destroyed)
            .OrderBy(a => a.BirthOrder).FirstOrDefault();
        daringDeepImpacts.RemoveAll(b => b.Source.Destroyed || b.Source.Actor.Dead || b.Target!.Actor.Dead);
        daringCutbackBaits.RemoveAll(b => b.Target!.Actor.Dead);
    }

    internal BozjaActor? DaringTankTarget => IsDaringNormal && Active ? daringTankTarget : null;
    internal BozjaCast? DaringTankArea => IsDaringNormal && Active && daringTankSource != null && daringTankTarget != null
        ? new(-1, DaringRule("HotImpact"), daringTankSource, daringTankTarget.Actor.Position, 0, daringTankActivation)
        {
            ShapeOverride = new CircleTemplate(6f),
        }
        : null;

    internal IEnumerable<BozjaActor> DaringEnemies()
    {
        if (!HasDaringDrawing) yield break;
        if (daringDeepBlue != null) yield return daringDeepBlue;
        if (Primary != null) yield return Primary;
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DaringMovements(BozjaActor viewer)
    {
        if (!IsDaringNormal || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var kb in daringSickSwells)
        {
            if (WindImmune(viewer, kb.Activation)) continue;
            var (sin, cos) = Math.SinCos(kb.Rotation);
            var to = from + 10f * new Vector3((float)sin, 0, (float)cos);
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaAoe> DaringVisible(BozjaRule rule)
    {
        if (!IsDaringNormal) yield break;
        switch (rule.Component)
        {
            case "CutbackBlazePersistent":
                foreach (var c in daringCutbackPuddles) yield return new(c, false, true);
                break;
            case "AlleyOopInfernoPuddles":
                foreach (var c in daringInfernoPuddles) yield return new(c, false, true);
                break;
            case "AlleyOopMaelstromSequential":
                var wantAction = daringMaelstroms.Any(t => t.Action == 46495) ? 46495u : 46496u;
                foreach (var t in daringMaelstroms)
                    if (t.Action == wantAction) yield return new(t.Cast, false, true);
                break;
            case "HotAerialFirePuddles":
                foreach (var c in daringHotPuddles)
                    if (Now >= c.Activation) yield return new(c, false, true);
                break;
            case "PyrotationPuddles":
                foreach (var c in daringPyroPuddles) yield return new(c, false, true);
                break;
            case "InsaneAirSnaps":
                var snapRule = DaringRule("InsaneAirSnaps");
                foreach (var (originId, targetId, _) in daringSnapPairs)
                {
                    if (Actors.GetValueOrDefault(originId) is not { } origin
                        || Actors.GetValueOrDefault(targetId) is not { } target) continue;
                    var dx = target.Actor.Position.X - origin.Actor.Position.X;
                    var dz = target.Actor.Position.Z - origin.Actor.Position.Z;
                    yield return new(new(-origin.BirthOrder, snapRule, origin, origin.Actor.Position,
                        MathF.Atan2(dx, dz), Now)
                    {
                        ShapeOverride = DaringSnapShape,
                    }, false, true);
                }
                break;
            case "BlastingSnapPersistent":
                foreach (var c in daringSnapPuddles) yield return new(c, false, true);
                break;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> DaringBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDaringNormal || !Active) yield break;
        if (rule.Component == "DeepImpact")
        {
            foreach (var bait in daringDeepImpacts)
            {
                var isTarget = bait.Target!.Actor.Id == viewer.Actor.Id;
                if (isTarget)
                    yield return (bait with { Origin = bait.Target.Actor.Position }, true);
                else if (!bait.Source.Actor.Dead && DistanceSquared(viewer.Actor.Position, bait.Target.Actor.Position) <= 36f)
                    yield return (bait with { Origin = bait.Target.Actor.Position }, false);
            }
        }
        else if (rule.Component == "CutbackBlazeBait")
        {
            foreach (var bait in daringCutbackBaits)
            {
                var isTarget = bait.Target!.Actor.Id == viewer.Actor.Id;
                var dx = bait.Target.Actor.Position.X - bait.Source.Actor.Position.X;
                var dz = bait.Target.Actor.Position.Z - bait.Source.Actor.Position.Z;
                var rot = MathF.Atan2(dx, dz);
                if (isTarget)
                    yield return (bait with { Origin = bait.Source.Actor.Position, Rotation = rot }, true);
                else if (!bait.Source.Actor.Dead && DungeonSourceGeometry.Contains(
                    DaringCutbackShape, bait.Source.Actor.Position, rot, viewer.Actor.Position))
                    yield return (bait with { Origin = bait.Source.Actor.Position, Rotation = rot }, false);
            }
        }
    }

    private IEnumerable<BozjaHint> DaringHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDaringNormal) yield break;
        if (rule.Component == "HotImpact" && daringTankTarget != null)
        {
            bool Inside(BozjaActor actor) => DistanceSquared(actor.Actor.Position, daringTankTarget.Actor.Position) <= 36f;
            if (ReferenceEquals(viewer, daringTankTarget))
                yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p =>
                    !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
            else if (AlthykTank(viewer))
                yield return new("Stack with tank!", !Inside(viewer));
            else
                yield return new("GTFO from tank!", Inside(viewer));
        }
        else if (rule.Component == "DeepImpact")
        {
            var members = Members();
            if (daringDeepImpacts.Any(b => b.Target!.Actor.Id == viewer.Actor.Id
                && members.Any(m => !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, b.Target.Actor.Position) <= 36f)))
                yield return new("Bait away from raid!");
            if (daringDeepImpacts.Any(b => b.Target!.Actor.Id != viewer.Actor.Id
                && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 36f))
                yield return new("GTFO from baited aoe!");
        }
        else if (rule.Component == "CutbackBlazeBait")
        {
            var members = Members();
            if (daringCutbackBaits.Any(b => b.Target!.Actor.Id == viewer.Actor.Id
                && members.Any(m => !ReferenceEquals(m, viewer) && DungeonSourceGeometry.Contains(
                    DaringCutbackShape, b.Source.Actor.Position,
                    MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X,
                        b.Target.Actor.Position.Z - b.Source.Actor.Position.Z), m.Actor.Position))))
                yield return new("Bait away from raid!");
            if (daringCutbackBaits.Any(b => b.Target!.Actor.Id != viewer.Actor.Id && DungeonSourceGeometry.Contains(
                DaringCutbackShape, b.Source.Actor.Position,
                MathF.Atan2(b.Target.Actor.Position.X - b.Source.Actor.Position.X,
                    b.Target.Actor.Position.Z - b.Source.Actor.Position.Z), viewer.Actor.Position)))
                yield return new("GTFO from baited aoe!");
        }
        else if (rule.Component == "SickSwellKB" && DaringMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
        {
            yield return new("About to be knocked into danger!");
        }
    }

    private IEnumerable<string> DaringGlobalHints(BozjaRule rule)
    {
        if (!IsDaringNormal) yield break;
        if (rule.Component == "DeepImpact" && daringDeepImpacts.Count != 0)
            yield return "Tankbuster cleave";
        if (rule.Component == "XtremeSpectacularRaidwide" && daringXtremeActivation != default)
            yield return "Raidwide damage - Healer intensive! Use cooldowns!";
    }

    private IEnumerable<BozjaZone> DaringNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDaringNormal) yield break;
        switch (rule.Component)
        {
            case "HotImpact" when daringTankSource != null && daringTankTarget != null:
                if (!ReferenceEquals(viewer, daringTankTarget))
                    yield return AlthykTank(viewer)
                        ? new("daring/tank/join", rule.Component, daringTankActivation, null, default, 0, Join: [daringTankTarget.Actor.Position])
                        : new("daring/tank/avoid", rule.Component, daringTankActivation, new CircleTemplate(6f), daringTankTarget.Actor.Position, 0);
                else
                    foreach (var (_, member) in AlthykMembers().Where(p => !p.Actor.Actor.Dead
                        && !ReferenceEquals(p.Actor, daringTankTarget) && !AlthykTank(p.Actor)))
                        yield return new($"daring/tank/own/{member.BirthOrder}", rule.Component, daringTankActivation,
                            new CircleTemplate(6f), member.Actor.Position, 0);
                break;
            case "DeepImpact":
                foreach (var bait in daringDeepImpacts)
                {
                    if (!ReferenceEquals(bait.Target, viewer))
                        yield return new($"daring/deepimpact/other/{bait.Generation}", rule.Component, bait.Activation,
                            bait.Shape, bait.Target!.Actor.Position, 0);
                    else if (!ReferenceEquals(bait.Source, viewer))
                        foreach (var member in Members().Where(m => !ReferenceEquals(m, viewer)))
                            yield return new($"daring/deepimpact/own/{bait.Generation}/{member.BirthOrder}", rule.Component, bait.Activation,
                                bait.Shape, member.Actor.Position, 0);
                }
                break;
            case "CutbackBlazeBait":
                foreach (var bait in daringCutbackBaits)
                {
                    if (!ReferenceEquals(bait.Target, viewer))
                    {
                        var dx = bait.Target!.Actor.Position.X - bait.Source.Actor.Position.X;
                        var dz = bait.Target.Actor.Position.Z - bait.Source.Actor.Position.Z;
                        yield return new($"daring/cutback/other/{bait.Generation}", rule.Component, bait.Activation,
                            bait.Shape, bait.Source.Actor.Position, MathF.Atan2(dx, dz));
                    }
                    else if (!ReferenceEquals(bait.Source, viewer))
                    {
                        foreach (var member in Members().Where(m => !ReferenceEquals(m, viewer)))
                        {
                            var dx = member.Actor.Position.X - bait.Source.Actor.Position.X;
                            var dz = member.Actor.Position.Z - bait.Source.Actor.Position.Z;
                            yield return new($"daring/cutback/own/{bait.Generation}/{member.BirthOrder}", rule.Component, bait.Activation,
                                new FanTemplate(100f, 60f * (MathF.PI / 180f)), bait.Source.Actor.Position, MathF.Atan2(dx, dz));
                        }
                    }
                }
                break;
            case "SickSwellKB" when daringSickSwells.Count != 0:
                var kb = daringSickSwells[0];
                if (!WindImmune(viewer, kb.Activation))
                {
                    var (sin, cos) = Math.SinCos(kb.Rotation);
                    var dir = 15f * new Vector3((float)sin, 0, (float)cos);
                    var origins = new List<Vector3>(32);
                    foreach (var p in daringHotPuddles)
                        if (Now >= p.Activation && p.Activation <= kb.Activation) origins.Add(p.Origin);
                    foreach (var p in daringPyroPuddles)
                        if (p.Activation <= kb.Activation) origins.Add(p.Origin);
                    foreach (var p in daringInfernoPuddles)
                        if (p.Activation <= kb.Activation) origins.Add(p.Origin);
                    yield return new("daring/sickswell", rule.Component, kb.Activation,
                        new DaringKnockbackTemplate(Center, dir, 20f, [.. origins], 9f), Center, 0);
                }
                break;
            case "CutbackBlazePersistent" or "AlleyOopInfernoPuddles" or "AlleyOopMaelstromSequential"
                or "HotAerialFirePuddles" or "PyrotationPuddles" or "InsaneAirSnaps" or "BlastingSnapPersistent":
                foreach (var aoe in DaringVisible(rule))
                    yield return new($"daring/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
        }
    }

    private IEnumerable<BozjaDamage> DaringDamage(BozjaRule rule)
    {
        if (!IsDaringNormal) yield break;
        if (rule.Component == "HotImpact" && daringTankSource != null)
        {
            var mask = PartyMask(AlthykTank);
            if (mask != 0) yield return new(mask, daringTankActivation, "Tankbuster");
        }
        else if (rule.Component == "DeepImpact" && daringDeepImpacts.Count != 0)
        {
            var mask = PartyMask(a => daringDeepImpacts.Any(b => b.Target?.Actor.Id == a.Actor.Id));
            if (mask != 0) yield return new(mask, daringDeepImpacts[0].Activation, "Tankbuster");
        }
        else if (rule.Component == "CutbackBlazeBait" && daringCutbackBaits.Count != 0)
        {
            var mask = PartyMask(a => daringCutbackBaits.Any(b => b.Target?.Actor.Id == a.Actor.Id));
            if (mask != 0) yield return new(mask, daringCutbackBaits[0].Activation, "Raidwide");
        }
        else if (rule.Component == "XtremeSpectacularRaidwide" && daringXtremeActivation != default)
        {
            yield return new(PartyMask(_ => true), daringXtremeActivation, "Raidwide");
        }
    }
}
