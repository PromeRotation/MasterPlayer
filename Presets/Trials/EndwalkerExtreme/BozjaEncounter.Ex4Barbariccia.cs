using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ex4SavageAoes = [];
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ex4HairAoes = [];
    private readonly List<EwExStackEntry> ex4HairSprayStacks = [];
    private readonly List<EwExSpreadEntry> ex4HairSpraySpreads = [];
    private readonly List<EwExStackEntry> ex4HairFlayStacks = [];
    private readonly List<EwExSpreadEntry> ex4HairFlaySpreads = [];
    private readonly List<EwExSpreadEntry> ex4BrittleSpreads = [];
    private readonly List<EwExStackEntry> ex4BoldStacks = [];
    private readonly List<EwExSpreadEntry> ex4BoldSpreads = [];
    private readonly BozjaActor?[] ex4TangleTethers = new BozjaActor?[64];
    private int ex4TangleTetherCount;
    private ulong ex4PendingRushes;
    private readonly List<(BozjaActor Caster, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ex4WindingCharges = [];
    private (BozjaActor Source, BozjaActor Target, DateTime Activation)? ex4BoulderBreak;

    internal bool Ex4HasPendingRushes => ex4PendingRushes != 0;
    internal int Ex4TangleTethers => ex4TangleTetherCount;
    internal int Ex4WindingChargeCount => ex4WindingCharges.Count;
    internal bool Ex4BoulderBreakActive => ex4BoulderBreak != null;
    internal bool Ex4HairSprayActive => ex4HairSprayStacks.Count > 0 || ex4HairSpraySpreads.Count > 0;
    internal bool Ex4HairFlayActive => ex4HairFlayStacks.Count > 0 || ex4HairFlaySpreads.Count > 0;
    internal int Ex4BoldStackCount => ex4BoldStacks.Count;
    internal int Ex4BoldSpreadCount => ex4BoldSpreads.Count;
    internal int Ex4BrittleSpreadsCount => ex4BrittleSpreads.Count;
    internal int Ex4ActiveCastCount(string component) => Casts.Count(c => c.Rule.Component == component);

    internal int Ex4SavageCount => ex4SavageAoes.Count;
    internal int Ex4HairCount => ex4HairAoes.Count;

    private static readonly GeometryTemplate Ex4SavageDonut = new DonutTemplate(6f, 20f);
    private static readonly GeometryTemplate Ex4SavageRect = RayRectangleTemplate.Symmetric(12f, 40f);
    private static readonly GeometryTemplate Ex4SavageCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Ex4HairCone = new FanTemplate(40f, 120f * (MathF.PI / 180f));
    private static readonly GeometryTemplate Ex4WindingSector = new PtDonutSectorTemplate(9f, 11f, 180f * (MathF.PI / 180f));

    private void ClearEwEx4()
    {
        ex4SavageAoes.Clear();
        ex4HairAoes.Clear();
        ex4HairSprayStacks.Clear();
        ex4HairSpraySpreads.Clear();
        ex4HairFlayStacks.Clear();
        ex4HairFlaySpreads.Clear();
        ex4BrittleSpreads.Clear();
        ex4BoldStacks.Clear();
        ex4BoldSpreads.Clear();
        Array.Clear(ex4TangleTethers);
        ex4TangleTetherCount = 0;
        ex4PendingRushes = 0;
        ex4WindingCharges.Clear();
        ex4BoulderBreak = null;
    }

    private void ClearEwEx4Rule(string name)
    {
        switch (name)
        {
            case "SavageBarbery": ex4SavageAoes.Clear(); break;
            case "HairRaid": ex4HairAoes.Clear(); break;
            case "HairSprayDeadlyTwist": ex4HairSprayStacks.Clear(); ex4HairSpraySpreads.Clear(); break;
            case "HairFlayUpbraid": ex4HairFlayStacks.Clear(); ex4HairFlaySpreads.Clear(); break;
            case "BrittleBoulder": ex4BrittleSpreads.Clear(); break;
            case "BoldBoulderTrample": ex4BoldStacks.Clear(); ex4BoldSpreads.Clear(); break;
            case "Tangle": Array.Clear(ex4TangleTethers); ex4TangleTetherCount = 0; break;
            case "BrutalRush": ex4PendingRushes = 0; break;
            case "WindingGaleCharge": ex4WindingCharges.Clear(); break;
            case "BoulderBreak": ex4BoulderBreak = null; break;
        }
    }

    private void UpdateEwEx4() { }

    private void EwEx4ActorCreated(BozjaActor actor) { }

    private void ReplayEwEx4Rule(BozjaRule rule)
    {
        if (rule.Component == "BoulderBreak")
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.NativeNpc && actor.Cast is { ActionId: 29571u } cast
                    && Actors.GetValueOrDefault(cast.TargetId) is { Destroyed: false } target)
                {
                    ex4BoulderBreak = (actor, target, AllianceRaidwideActivation(actor));
                    break;
                }
            }
        }
        else if (rule.Component == "BrutalRush")
        {
            foreach (var actor in Actors.Values)
                if (actor.ObservedTether.Id == 17u)
                    EwEx4Tether(actor, actor.ObservedTether, false, rule);
        }
        else if (rule.Component == "Tangle")
        {
            foreach (var actor in Actors.Values)
                if (actor.ObservedTether.Id == 199u)
                    EwEx4Tether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void EwEx4Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (tether.Id == 17u && (onlyRule == null || onlyRule.Component == "BrutalRush") && EwExHas("BrutalRush"))
        {
            var slot = SbExSlot(source);
            if (slot >= 0)
            {
                if (lost) ex4PendingRushes &= ~(1UL << slot);
                else ex4PendingRushes |= 1UL << slot;
            }
        }
        else if (tether.Id == 199u && (onlyRule == null || onlyRule.Component == "Tangle") && EwExHas("Tangle"))
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64)
            {
                if (lost)
                {
                    if (ex4TangleTethers[slot] != null)
                    {
                        ex4TangleTethers[slot] = null;
                        --ex4TangleTetherCount;
                    }
                }
                else if (Actors.GetValueOrDefault(tether.Target) is { } target)
                {
                    if (ex4TangleTethers[slot] == null) ++ex4TangleTetherCount;
                    ex4TangleTethers[slot] = target;
                }
            }
        }
    }

    private void EwEx4Icon(BozjaActor actor, uint icon)
    {
        if (icon == 100u && EwExHas("BoldBoulderTrample"))
            ex4BoldStacks.Add(new(actor, 6f, default, 6, 6, 0));
    }

    private bool StartEwEx4Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "SavageBarbery":
            {
                GeometryTemplate? shape = cast.ActionId switch
                {
                    30068u => Ex4SavageDonut,
                    30074u => Ex4SavageRect,
                    30069u or 30075u => Ex4SavageCircle,
                    _ => null,
                };
                if (shape != null)
                    ex4SavageAoes.Add((shape, cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            }
            case "HairRaid":
            {
                GeometryTemplate? shape = cast.ActionId switch
                {
                    30077u => Ex4HairCone,
                    30079u => Ex4SavageDonut,
                    _ => null,
                };
                if (shape != null)
                    ex4HairAoes.Add((shape, cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            }
            case "HairSprayDeadlyTwist":
            {
                var act = AllianceRaidwideActivation(actor);
                if (cast.ActionId == 30119u && Actors.GetValueOrDefault(cast.TargetId) is { } hsStack)
                    ex4HairSprayStacks.Add(new(hsStack, 6f, act, 4, int.MaxValue, 0));
                else if (cast.ActionId == 30118u && Actors.GetValueOrDefault(cast.TargetId) is { } hsSpread)
                    ex4HairSpraySpreads.Add(new(hsSpread, 5f, act));
                return true;
            }
            case "HairFlayUpbraid":
            {
                var act = AllianceRaidwideActivation(actor);
                if (cast.ActionId == 30120u && Actors.GetValueOrDefault(cast.TargetId) is { } hfStack)
                    ex4HairFlayStacks.Add(new(hfStack, 3f, act, 2, 2, 0));
                else if (cast.ActionId == 29715u && Actors.GetValueOrDefault(cast.TargetId) is { } hfSpread)
                    ex4HairFlaySpreads.Add(new(hfSpread, 10f, act));
                return true;
            }
            case "BoldBoulderTrample":
                if (cast.ActionId == 30107u && Actors.GetValueOrDefault(cast.TargetId) is { } bbTarget)
                    ex4BoldSpreads.Add(new(bbTarget, 20f, default));
                return true;
            case "BrittleBoulder":
                if (cast.ActionId == 30110u && Actors.GetValueOrDefault(cast.TargetId) is { } brTarget)
                    ex4BrittleSpreads.Add(new(brTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "BoulderBreak":
                if (cast.ActionId == 29571u)
                {
                    var target = Actors.GetValueOrDefault(cast.TargetId) ?? actor;
                    ex4BoulderBreak = (actor, target, AllianceRaidwideActivation(actor));
                }
                return true;
            case "WindingGaleCharge":
                if (cast.ActionId == 30089u)
                {
                    var dx = cast.Location.X - actor.Actor.Position.X;
                    var dz = cast.Location.Z - actor.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var shape = RayRectangleTemplate.Symmetric(4f, len);
                    ex4WindingCharges.Add((actor, shape, SbExQuantized(actor.Actor.Position), SbExAngleFromDirection(dx, dz), AllianceRaidwideActivation(actor)));
                }
                return true;
            case "WindingGale":
                if (cast.ActionId == 29830u)
                {
                    var (sin, cos) = EwExDir(actor.Actor.Rotation);
                    var origin = actor.Actor.Position + new Vector3(11f * sin, 0f, 11f * cos);
                    Casts.Add(EwExMakeCast(rule, actor, Ex4WindingSector, origin, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                }
                return true;
            case "Tangle":
            case "SecretBreezeCones":
            case "BrutalRush":
            case "WarningGale":
            case "Boulder":
            case "TornadoChainInner":
            case "TornadoChainOuter":
            case "BlowAwayPuddle":
            case "ImpactAOE":
            case "BlusteryRuler":
            case "DryBlowsPuddle":
            {
                var shape = Ex4SimpleShape(cast.ActionId);
                if (shape != null)
                {
                    var origin = cast.ActionId is 30085u ? actor.Actor.Position : cast.Location;
                    Casts.Add(EwExMakeCast(rule, actor, shape, origin, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                }
                return true;
            }
            case "ImpactKnockback":
                if (cast.ActionId == 30113u)
                    Casts.Add(EwExMakeCast(rule, actor, new CircleTemplate(20f), cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
        }
        return false;
    }

    private static GeometryTemplate? Ex4SimpleShape(uint aid) => aid switch
    {
        30123u => new CircleTemplate(6f),
        29717u => new FanTemplate(40f, 45f * (MathF.PI / 180f)),
        30085u => RayRectangleTemplate.Symmetric(4f, 40f),
        30087u => new CircleTemplate(6f),
        30109u => new CircleTemplate(10f),
        30092u => new CircleTemplate(11f),
        30093u => new DonutTemplate(11f, 20f),
        30102u => new CircleTemplate(6f),
        30112u => new CircleTemplate(6f),
        30096u => new CircleTemplate(6f),
        30100u => new CircleTemplate(3f),
        _ => null,
    };

    private bool FinishEwEx4Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "SavageBarbery":
                if (ex4SavageAoes.Count > 0) ex4SavageAoes.RemoveAt(0);
                return true;
            case "HairRaid":
                if (ex4HairAoes.Count > 0) ex4HairAoes.RemoveAt(0);
                return true;
            case "HairSprayDeadlyTwist":
                if (spell.ActionId == 30119u) ex4HairSprayStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                else if (spell.ActionId == 30118u) ex4HairSpraySpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "HairFlayUpbraid":
                if (spell.ActionId == 30120u) ex4HairFlayStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                else if (spell.ActionId == 29715u) ex4HairFlaySpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "BoldBoulderTrample":
                if (spell.ActionId == 30107u) ex4BoldSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "BrittleBoulder":
                if (spell.ActionId == 30110u) ex4BrittleSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "BoulderBreak":
                if (spell.ActionId == 29571u) ex4BoulderBreak = null;
                return true;
            case "WindingGaleCharge":
                ex4WindingCharges.RemoveAll(c => c.Caster.Actor.Id == actor.Actor.Id);
                return true;
            case "ImpactKnockback":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
        }
        return false;
    }

    private void EwEx4Effect(BozjaActor caster, uint action, ulong target)
    {
        switch (action)
        {
            case 30065u when EwExHas("VoidAeroTankbuster"): IncEwExCount("VoidAeroTankbuster"); break;
            case 30066u when EwExHas("RagingStorm"): IncEwExCount("RagingStorm"); break;
            case 30123u when EwExHas("Tangle"): IncEwExCount("Tangle"); break;
            case 29717u when EwExHas("SecretBreezeCones"): IncEwExCount("SecretBreezeCones"); break;
            case 30081u when EwExHas("SecretBreezeProteans"): IncEwExCount("SecretBreezeProteans"); break;
            case 30131u when EwExHas("CurlingIron"): IncEwExCount("CurlingIron"); break;
            case 30070u when EwExHas("Catabasis"): IncEwExCount("Catabasis"); break;
            case 30085u when EwExHas("BrutalRush"): IncEwExCount("BrutalRush"); break;
            case 30087u when EwExHas("WarningGale"): IncEwExCount("WarningGale"); break;
            case 29830u when EwExHas("WindingGale"): IncEwExCount("WindingGale"); break;
            case 29571u when EwExHas("BoulderBreak"): IncEwExCount("BoulderBreak"); break;
            case 30109u when EwExHas("Boulder"): IncEwExCount("Boulder"); break;
            case 30110u when EwExHas("BrittleBoulder"): IncEwExCount("BrittleBoulder"); break;
            case 30092u when EwExHas("TornadoChainInner"): IncEwExCount("TornadoChainInner"); break;
            case 30093u when EwExHas("TornadoChainOuter"): IncEwExCount("TornadoChainOuter"); break;
            case 30104u when EwExHas("KnuckleDrum"): IncEwExCount("KnuckleDrum"); break;
            case 30105u when EwExHas("KnuckleDrumLast"): IncEwExCount("KnuckleDrumLast"); break;
            case 30101u when EwExHas("BlowAwayRaidwide"): IncEwExCount("BlowAwayRaidwide"); break;
            case 30112u when EwExHas("ImpactAOE"): IncEwExCount("ImpactAOE"); break;
            case 30113u when EwExHas("ImpactKnockback"): IncEwExCount("ImpactKnockback"); break;
            case 30096u when EwExHas("BlusteryRuler"): IncEwExCount("BlusteryRuler"); break;
            case 30099u when EwExHas("DryBlowsRaidwide"): IncEwExCount("DryBlowsRaidwide"); break;
            case 29781u when EwExHas("IronOut"): IncEwExCount("IronOut"); break;
            case 30114u when EwExHas("BoldBoulderTrample"):
                ex4BoldStacks.RemoveAll(s => s.Target.Actor.Id == target);
                break;
        }
    }

    private IEnumerable<(BozjaActor Origin, BozjaActor Target)> Ex4VoidAeroOrigins()
    {
        if (Primary != null && !Primary.Destroyed && !Primary.Actor.Dead && Primary.Actor.Targetable
            && Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false } t)
            yield return (Primary, t);
    }

    private IEnumerable<BozjaAoe> EwEx4Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StiffBreeze":
                foreach (var z in Actors.Values.OrderBy(a => a.BirthOrder))
                    if (!z.Destroyed && z.Actor.Oid == 0x39D0u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, new CircleTemplate(1f), z.Actor.Position, 0f, default), false);
                yield break;
            case "SavageBarbery":
                if (ex4SavageAoes.Count > 0 && Primary != null)
                {
                    foreach (var a in ex4SavageAoes)
                        yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                }
                yield break;
            case "HairRaid":
                if (ex4HairAoes.Count > 0 && Primary != null)
                {
                    foreach (var a in ex4HairAoes)
                        yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                }
                yield break;
            case "WindingGaleCharge":
                for (var i = 0; i < ex4WindingCharges.Count; ++i)
                {
                    var c = ex4WindingCharges[i];
                    yield return new(EwExMakeCast(rule, c.Caster, c.Shape, c.Origin, c.Rotation, c.Activation), false);
                }
                yield break;
            case "SecretBreezeProteans":
                if (viewer != null && Primary != null)
                {
                    var half = 22.5f * (MathF.PI / 180f);
                    var shape = new FanTemplate(40f, half * 2f);
                    var sPos = Primary.Actor.Position;
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (ReferenceEquals(p, viewer) || SbExConeCheck(viewer.Actor.Position, sPos, 40f, ang, half))
                            yield return new(EwExMakeCast(rule, Primary, shape, sPos, ang, default), false);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> EwEx4Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VoidAeroTankbuster":
            {
                var vPos = SbExQuantized(viewer.Actor.Position);
                foreach (var (_, t) in Ex4VoidAeroOrigins())
                    if (!ReferenceEquals(viewer, t) && SbExInCircle(vPos, t.Actor.Position, 5f))
                        yield return new("GTFO from cleave!", true);
                yield break;
            }
            case "HairSprayDeadlyTwist":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex4HairSprayStacks, ex4HairSpraySpreads))
                    yield return h;
                yield break;
            case "HairFlayUpbraid":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex4HairFlayStacks, ex4HairFlaySpreads))
                    yield return h;
                yield break;
            case "BoldBoulderTrample":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex4BoldStacks, ex4BoldSpreads))
                    yield return h;
                yield break;
            case "BrittleBoulder":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex4BrittleSpreads))
                    yield return h;
                yield break;
            case "SecretBreezeProteans":
                if (Primary != null)
                {
                    var sPos = Primary.Actor.Position;
                    var half = 22.5f * (MathF.PI / 180f);
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (SbExConeCheck(viewer.Actor.Position, sPos, 40f, ang, half))
                        {
                            yield return new("GTFO from protean!", true);
                            yield break;
                        }
                    }
                }
                yield break;
            case "BoulderBreak":
                if (ex4BoulderBreak is { Target: var bt })
                {
                    if (ReferenceEquals(viewer, bt))
                    {
                        var otherTankIn = SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer)
                            && EwExTank(p.Actor) && SbExInCircle(p.Actor.Actor.Position, bt.Actor.Position, 5f));
                        yield return new("Stack with other tanks or press invuln!", !otherTankIn);
                    }
                    else if (EwExTank(viewer))
                        yield return new("Stack with tank!", !SbExInCircle(viewer.Actor.Position, bt.Actor.Position, 5f));
                    else if (SbExInCircle(viewer.Actor.Position, bt.Actor.Position, 5f))
                        yield return new("GTFO from tank!", true);
                }
                yield break;
            case "ImpactKnockback":
                foreach (var c in Casts)
                {
                    if (c.Rule != rule || EwExIsKnockbackImmune(viewer, c.Activation)) continue;
                    var dx = viewer.Actor.Position.X - c.Origin.X;
                    var dz = viewer.Actor.Position.Z - c.Origin.Z;
                    var dist = MathF.Sqrt(dx * dx + dz * dz);
                    if (dist > 0f)
                    {
                        var px = viewer.Actor.Position.X + 6f * (dx / dist) - EndwalkerExtremeCatalog.ArenaCenter.X;
                        var pz = viewer.Actor.Position.Z + 6f * (dz / dist) - EndwalkerExtremeCatalog.ArenaCenter.Z;
                        if (px * px + pz * pz > 400f)
                            yield return new("About to be knocked into danger!", true);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<string> EwEx4GlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> EwEx4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StiffBreeze":
                foreach (var z in Actors.Values.OrderBy(a => a.BirthOrder))
                    if (!z.Destroyed && z.Actor.Oid == 0x39D0u && z.Actor.EventState != 7)
                        yield return new($"ewex/stiffbreeze/{z.BirthOrder}", rule.Component, default,
                            new CircleTemplate(1f), z.Actor.Position with { Y = 0f }, 0f, Obstacle: true);
                yield break;
            case "VoidAeroTankbuster":
                foreach (var (_, t) in Ex4VoidAeroOrigins())
                {
                    if (!ReferenceEquals(viewer, t))
                        yield return new($"ewex/voidaero/{t.BirthOrder}", rule.Component, default,
                            new CircleTemplate(5f), SbExQuantized(t.Actor.Position), 0f);
                    else
                    {
                        foreach (var (_, a) in SbExLivingParty())
                            if (!ReferenceEquals(a, viewer))
                                yield return new($"ewex/voidaero/self/{a.BirthOrder}", rule.Component, default,
                                    new CircleTemplate(5f), SbExQuantized(a.Actor.Position), 0f);
                    }
                }
                yield break;
            case "SavageBarbery":
                for (var i = 0; i < ex4SavageAoes.Count; ++i)
                {
                    var a = ex4SavageAoes[i];
                    yield return new($"ewex/savage/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "HairRaid":
                for (var i = 0; i < ex4HairAoes.Count; ++i)
                {
                    var a = ex4HairAoes[i];
                    yield return new($"ewex/hair/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "HairSprayDeadlyTwist":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex4HairSprayStacks, ex4HairSpraySpreads))
                    yield return z;
                yield break;
            case "HairFlayUpbraid":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex4HairFlayStacks, ex4HairFlaySpreads))
                    yield return z;
                yield break;
            case "BoldBoulderTrample":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex4BoldStacks, ex4BoldSpreads))
                    yield return z;
                yield break;
            case "BrittleBoulder":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex4BrittleSpreads))
                    yield return z;
                yield break;
            case "BoulderBreak":
                if (ex4BoulderBreak is { Target: var bt, Activation: var act })
                {
                    if (!ReferenceEquals(viewer, bt))
                    {
                        if (EwExTank(viewer))
                            yield return new("ewex/boulderbreak/tank", rule.Component, act,
                                new SbExInvertedCircleSdfTemplate(bt.Actor.Position with { Y = 0f }, 5f), bt.Actor.Position with { Y = 0f }, 0f);
                        else
                            yield return new("ewex/boulderbreak/other", rule.Component, act,
                                new CircleTemplate(5f), bt.Actor.Position with { Y = 0f }, 0f);
                    }
                    else
                    {
                        foreach (var (_, p) in SbExLivingParty())
                            if (!EwExTank(p) && !ReferenceEquals(p, bt))
                                yield return new($"ewex/boulderbreak/self/{p.BirthOrder}", rule.Component, act,
                                    new CircleTemplate(5f), p.Actor.Position with { Y = 0f }, 0f);
                    }
                }
                yield break;
            case "WindingGaleCharge":
                for (var i = 0; i < ex4WindingCharges.Count; ++i)
                {
                    var c = ex4WindingCharges[i];
                    yield return new($"ewex/wgcharge/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> EwEx4Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BoldBoulderTrample":
                foreach (var d in EwExUniformStackSpreadDamage(ex4BoldStacks, ex4BoldSpreads)) yield return d;
                yield break;
            case "BoulderBreak":
                if (ex4BoulderBreak is { Activation: var act })
                {
                    ulong mask = 0;
                    foreach (var (s, p) in SbExLivingParty(true))
                        if (EwExTank(p))
                            mask |= 1UL << s;
                    if (mask != 0)
                        yield return new(mask, act, "Tankbuster");
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwEx4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VoidAeroTankbuster":
                foreach (var (_, t) in Ex4VoidAeroOrigins())
                    yield return (EwExMakeCast(rule, t, new CircleTemplate(5f), SbExQuantized(t.Actor.Position), 0f, default), false);
                yield break;
            case "HairSprayDeadlyTwist":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex4HairSprayStacks, ex4HairSpraySpreads)) yield return o;
                yield break;
            case "HairFlayUpbraid":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex4HairFlayStacks, ex4HairFlaySpreads)) yield return o;
                yield break;
            case "BoldBoulderTrample":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex4BoldStacks, ex4BoldSpreads)) yield return o;
                yield break;
            case "BrittleBoulder":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex4BrittleSpreads)) yield return o;
                yield break;
            case "Tangle":
            {
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && ex4TangleTethers[slot] is { Destroyed: false } tether)
                    yield return (EwExMakeCast(rule, tether, new CircleTemplate(8f), tether.Actor.Position, 0f, default), true);
                yield break;
            }
            case "BoulderBreak":
                if (ex4BoulderBreak is { Target: var bt, Activation: var act } && EwExTank(viewer))
                    yield return (EwExMakeCast(rule, bt, new CircleTemplate(5f), bt.Actor.Position, 0f, act), !ReferenceEquals(viewer, bt));
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwEx4ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HairSprayDeadlyTwist":
                foreach (var s in ex4HairSpraySpreads) yield return (s.Target, true, null);
                foreach (var s in ex4HairSprayStacks) yield return (s.Target, false, null);
                yield break;
            case "HairFlayUpbraid":
                foreach (var s in ex4HairFlaySpreads) yield return (s.Target, true, null);
                foreach (var s in ex4HairFlayStacks) yield return (s.Target, false, null);
                yield break;
            case "BoldBoulderTrample":
                foreach (var s in ex4BoldSpreads) yield return (s.Target, true, null);
                foreach (var s in ex4BoldStacks) yield return (s.Target, false, null);
                yield break;
            case "BrittleBoulder":
                foreach (var s in ex4BrittleSpreads) yield return (s.Target, true, null);
                yield break;
            case "BoulderBreak":
                if (ex4BoulderBreak is { Target: var bt })
                    yield return (bt, false, null);
                yield break;
            case "SecretBreezeProteans":
                if (Primary != null)
                {
                    var sPos = Primary.Actor.Position;
                    var half = 22.5f * (MathF.PI / 180f);
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (SbExConeCheck(viewer.Actor.Position, sPos, 40f, ang, half))
                            yield return (p, true, null);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwEx4Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ImpactKnockback")
        {
            foreach (var c in Casts)
            {
                if (c.Rule != rule || EwExIsKnockbackImmune(viewer, c.Activation))
                    continue;
                var from = viewer.Actor.Position;
                if (from.X == c.Origin.X && from.Z == c.Origin.Z)
                    continue;
                yield return (from, Ex3AwayFromSource(from, c.Origin, 6f));
            }
        }
    }
}
