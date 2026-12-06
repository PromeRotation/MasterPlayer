using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly FanTemplate Un2TripleTrialShape = new(18.5f, 60f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate Un2EinShape = RayRectangleTemplate.Symmetric(45f, 50f);
    private static readonly CircleTemplate Un2EinSofShape = new(10f);
    private static readonly CircleTemplate Un2YesodShape = new(4f);
    private static readonly RayRectangleTemplate Un2GevurahChesedShape = RayRectangleTemplate.Symmetric(20f, 40f);
    private static readonly FanTemplate Un2EarthshakerShape = new(60f, 30f * MathConstants.DegToRad);
    private static readonly CircleTemplate Un2PillarOfMercyShape = new(5f);

    private BozjaActor? un2BossP3;
    private readonly List<BozjaActor> un2EinSofActive = [];
    private ulong un2FiendishRageTargets;
    private ulong un2RatzonGreenTargets;
    private ulong un2RatzonPurpleTargets;

    private ulong un2PhysResistMask;
    private int un2GevurahPhysSide;
    private readonly List<BozjaActor> un2FiendishWailTowers = [];
    private ulong un2EarthshakerTargets;

    internal bool Un2EinSofActive => un2EinSofActive.Count > 0;
    internal bool Un2FiendishWailActive => un2FiendishWailTowers.Count > 0;
    internal bool Un2EarthshakerActive => un2EarthshakerTargets != 0 && EwExCount("P3Earthshaker") < 2;

    private void ClearUn2()
    {
        un2BossP3 = null;
        un2EinSofActive.Clear();
        un2FiendishRageTargets = 0;
        un2RatzonGreenTargets = 0;
        un2RatzonPurpleTargets = 0;
        un2PhysResistMask = 0;
        un2GevurahPhysSide = 0;
        un2FiendishWailTowers.Clear();
        un2EarthshakerTargets = 0;
    }

    private void ClearUn2Rule(string name)
    {
        switch (name)
        {
            case "EinSof": un2EinSofActive.Clear(); break;
            case "P1FiendishRage": un2FiendishRageTargets = 0; break;
            case "P1Ratzon": un2RatzonGreenTargets = 0; un2RatzonPurpleTargets = 0; break;
            case "P3GevurahChesed": un2PhysResistMask = 0; un2GevurahPhysSide = 0; break;
            case "P3FiendishWail": un2PhysResistMask = 0; un2FiendishWailTowers.Clear(); break;
            case "P3Earthshaker": un2EarthshakerTargets = 0; break;
        }
    }

    private void Un2ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x39DBu)
            un2BossP3 ??= actor;
    }

    private void UpdateUn2()
    {
        if (un2BossP3 == null)
            un2BossP3 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x39DBu);
        if (EndwalkerExtremePhase == 0 && (Primary == null || Primary.Destroyed || !Primary.Actor.Targetable))
            TransitionEwExPhase(1);
        else if (EndwalkerExtremePhase == 1 && (Primary == null || Primary.Destroyed || (EwExCount("P2GenesisCochma") >= 2 && EwExCount("P2GenesisBinah") >= 12)))
            TransitionEwExPhase(2);
    }

    private void Un2Animation(ulong source, uint state)
    {
        if (!EwExHas("EinSof"))
            return;
        if (Actors.GetValueOrDefault(source) is not { } actor)
            return;
        if (state == 0x00040008u)
            un2EinSofActive.Add(actor);
        else if (state == 0x00010200u)
            un2EinSofActive.Remove(actor);
    }

    private void Un2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!gain || status.Id != 1005u) return;
        var slot = SbExSlot(actor);
        if (slot < 0) return;
        if ((onlyRule == null || onlyRule.Component == "P3FiendishWail") && EwExHas("P3FiendishWail"))
            un2PhysResistMask |= 1UL << slot;
        if ((onlyRule == null || onlyRule.Component == "P3GevurahChesed") && EwExHas("P3GevurahChesed"))
            un2PhysResistMask |= 1UL << slot;
    }

    private void Un2Icon(BozjaActor actor, uint icon)
    {
        var slot = SbExSlot(actor);
        if (slot < 0) return;
        switch (icon)
        {
            case 72u:
                if (EwExHas("P1FiendishRage"))
                    un2FiendishRageTargets |= 1UL << slot;
                break;
            case 70u:
                if (EwExHas("P1Ratzon"))
                    un2RatzonGreenTargets |= 1UL << slot;
                break;
            case 71u:
                if (EwExHas("P1Ratzon"))
                    un2RatzonPurpleTargets |= 1UL << slot;
                break;
            case 40u:
                if (EwExHas("P3Earthshaker"))
                    un2EarthshakerTargets |= 1UL << slot;
                break;
        }
    }

    private void ReplayUn2Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P3GevurahChesed":
                foreach (var actor in Actors.Values)
                    if (!actor.Destroyed && actor.NativeNpc && actor.Cast is { ActionId: 30373u or 30374u } c)
                        un2GevurahPhysSide = c.ActionId == 30373u ? -1 : +1;
                break;
            case "P3FiendishWail":
                foreach (var actor in Actors.Values)
                    if (!actor.Destroyed && actor.NativeNpc && actor.Cast is { ActionId: 30371u })
                        un2FiendishWailTowers.Add(actor);
                break;
        }
    }

    private bool StartUn2Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "P1Ein": return EwUnAddSimpleCast(actor, rule, aid, 30358u, Un2EinShape);
            case "P3Yesod": return EwUnAddSimpleCast(actor, rule, aid, 30379u, Un2YesodShape);
            case "P3GevurahChesed":
                if (aid is 30373u or 30374u)
                {
                    un2GevurahPhysSide = aid == 30373u ? -1 : +1;
                    return true;
                }
                return false;
            case "P3FiendishWail":
                if (aid == 30371u)
                {
                    un2FiendishWailTowers.Add(actor);
                    return true;
                }
                return false;
            case "P3PillarOfMercyAOE": return EwUnAddSimpleCast(actor, rule, aid, 30382u, Un2PillarOfMercyShape);
            case "P3PillarOfMercyKnockback": return EwUnAddSimpleKb(actor, rule, aid, 30382u, 17f, ignoreImmunes: false);
            case "P3Malkuth": return EwUnAddSimpleKb(actor, rule, aid, 30383u, 25f, ignoreImmunes: false);
            case "P1TripleTrial":
            case "P1FiendishRage":
            case "P1Ratzon":
            case "EinSof":
            case "P2GenesisCochma":
            case "P2GenesisBinah":
            case "P3EinSofOhr":
            case "P3Daat":
            case "P3Earthshaker":
            case "P3Ascension":
            case "P3PillarOfSeverity":
                return true;
        }
        return false;
    }

    private bool FinishUn2Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "P1Ein":
            case "P3Yesod":
            case "P3PillarOfMercyAOE":
                if (rule.Actions.Contains(aid))
                {
                    Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                }
                return false;
            case "P3PillarOfMercyKnockback":
            case "P3Malkuth":
                if (rule.Actions.Contains(aid))
                {
                    ewUnSimpleKnockbacks.RemoveAll(k => k.Rule == rule && k.SourceId == actor.Actor.Id);
                    return true;
                }
                return false;
            case "P3GevurahChesed":
                if (aid is 30373u or 30374u)
                {
                    un2GevurahPhysSide = 0;
                    return true;
                }
                return false;
            case "P3FiendishWail":
                if (aid == 30371u)
                {
                    un2FiendishWailTowers.Remove(actor);
                    return true;
                }
                return false;
            default:
                return true;
        }
    }

    private void Un2Effect(uint action, ulong target)
    {
        switch (action)
        {
            case 30355u: if (EwExHas("P1TripleTrial")) IncEwExCount("P1TripleTrial"); break;
            case 30358u: if (EwExHas("P1Ein")) IncEwExCount("P1Ein"); break;
            case 30364u: if (EwExHas("EinSof")) IncEwExCount("EinSof"); break;
            case 30362u: if (EwExHas("P1FiendishRage")) IncEwExCount("P1FiendishRage"); break;
            case 30360u:
                if (EwExHas("P1Ratzon"))
                {
                    var slot = Party.FirstOrDefault(p => p.EntityId == target)?.Slot ?? -1;
                    if (slot >= 0) un2RatzonGreenTargets &= ~(1UL << slot);
                }
                break;
            case 30361u:
                if (EwExHas("P1Ratzon"))
                {
                    var slot = Party.FirstOrDefault(p => p.EntityId == target)?.Slot ?? -1;
                    if (slot >= 0) un2RatzonPurpleTargets &= ~(1UL << slot);
                }
                break;
            case 30391u: if (EwExHas("P2GenesisCochma")) IncEwExCount("P2GenesisCochma"); break;
            case 30392u: if (EwExHas("P2GenesisBinah")) IncEwExCount("P2GenesisBinah"); break;
            case 30366u: if (EwExHas("P3EinSofOhr")) IncEwExCount("P3EinSofOhr"); break;
            case 30379u: if (EwExHas("P3Yesod")) IncEwExCount("P3Yesod"); break;
            case 30375u: if (EwExHas("P3GevurahChesed")) IncEwExCount("P3GevurahChesed"); break;
            case 30371u: if (EwExHas("P3FiendishWail")) IncEwExCount("P3FiendishWail"); break;
            case 30368u: if (EwExHas("P3Daat")) IncEwExCount("P3Daat"); break;
            case 30378u: if (EwExHas("P3Earthshaker")) IncEwExCount("P3Earthshaker"); break;
            case 30382u:
                if (EwExHas("P3PillarOfMercyAOE")) IncEwExCount("P3PillarOfMercyAOE");
                if (EwExHas("P3PillarOfMercyKnockback")) IncEwExCount("P3PillarOfMercyKnockback");
                break;
            case 30383u: if (EwExHas("P3Malkuth")) IncEwExCount("P3Malkuth"); break;
            case 30385u: if (EwExHas("P3Ascension")) IncEwExCount("P3Ascension"); break;
            case 30387u: if (EwExHas("P3PillarOfSeverity")) IncEwExCount("P3PillarOfSeverity"); break;
        }
    }

    private int Un2GevurahForbiddenSide(int slot)
    {
        if (un2GevurahPhysSide == 0 || un2PhysResistMask == 0 || slot is < 0 or >= 64)
            return 0;
        return (un2PhysResistMask & (1UL << slot)) != 0 ? -un2GevurahPhysSide : +un2GevurahPhysSide;
    }

    private IEnumerable<BozjaAoe> Un2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1Ein":
            case "P3Yesod":
            case "P3PillarOfMercyAOE":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, false);
                yield break;
            case "EinSof":
                foreach (var a in un2EinSofActive)
                    yield return new(EwExMakeCast(rule, a, Un2EinSofShape, a.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P3GevurahChesed":
            {
                if (viewer == null || un2BossP3 == null) yield break;
                var slot = SbExSlot(viewer);
                var side = Un2GevurahForbiddenSide(slot);
                if (side != 0)
                    yield return new(EwExMakeCast(rule, un2BossP3, Un2GevurahChesedShape,
                        new(side * 10f, 0f, -20f), 0f, default), false);
                yield break;
            }
            case "P3Earthshaker":
                if (un2BossP3 == null) yield break;
                foreach (var (ps, p) in EwExAllSlots())
                {
                    if ((un2EarthshakerTargets & (1UL << ps)) == 0) continue;
                    var dx = p.Actor.Position.X - un2BossP3.Actor.Position.X;
                    var dz = p.Actor.Position.Z - un2BossP3.Actor.Position.Z;
                    yield return new(EwExMakeCast(rule, un2BossP3, Un2EarthshakerShape,
                        un2BossP3.Actor.Position with { Y = 0f }, SbExAngleFromDirection(dx, dz), default), false);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> Un2Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1TripleTrial":
                return EwUnCleaveHints(viewer, 0x39DAu, Un2TripleTrialShape);
            case "P1Ein":
            case "P3Yesod":
            case "P3PillarOfMercyAOE":
                foreach (var c in Casts)
                    if (c.Rule == rule && c.Contains(viewer.Actor.Position))
                        return [new("GTFO from aoe!", true)];
                return [];
            case "EinSof":
                return un2EinSofActive.Any(a => SbExInCircle(viewer.Actor.Position, a.Actor.Position, 10f))
                    ? [new("GTFO from aoe!", true)] : [];
            case "P1FiendishRage":
            {
                if (un2FiendishRageTargets == 0 || Primary == null) return [];
                var clips = 0;
                foreach (var (ps, p) in EwExAllSlots())
                    if ((un2FiendishRageTargets & (1UL << ps)) != 0 && SbExInCircle(viewer.Actor.Position, p.Actor.Position, 6f))
                        ++clips;
                if (Primary.Actor.TargetId == viewer.Actor.Id)
                    return clips > 0 ? [new("GTFO from marked players!", true)] : [];
                return clips != 1 ? [new("Stack with single group!", true)] : [];
            }
            case "P1Ratzon":
            {
                if ((un2RatzonGreenTargets | un2RatzonPurpleTargets) == 0) return [];
                var slot = SbExSlot(viewer);
                var clipped = false;
                foreach (var (ps, p) in SbExLivingParty(false))
                {
                    if (ps == slot) continue;
                    if ((un2RatzonGreenTargets & (1UL << ps)) != 0 && SbExInCircle(viewer.Actor.Position, p.Actor.Position, 5f))
                    { clipped = true; break; }
                    if ((un2RatzonPurpleTargets & (1UL << ps)) != 0 && SbExInCircle(viewer.Actor.Position, p.Actor.Position, 10f))
                    { clipped = true; break; }
                }
                var label = slot >= 0 && (un2RatzonGreenTargets & (1UL << slot)) != 0 ? "green"
                    : slot >= 0 && (un2RatzonPurpleTargets & (1UL << slot)) != 0 ? "purple" : "none";
                return [new($"Spread! (debuff: {label})", clipped)];
            }
            case "P3GevurahChesed":
            {
                var side = Un2GevurahForbiddenSide(SbExSlot(viewer));
                if (side != 0 && SbExRectCheck(viewer.Actor.Position, new(side * 10f, 0f, -20f), 0f, 1f, 40f, 0f, 10f))
                    return [new("GTFO from aoe!", true)];
                return [];
            }
            case "P3FiendishWail":
            {
                if (un2FiendishWailTowers.Count == 0) return [];
                var slot = SbExSlot(viewer);
                var wantSoak = un2PhysResistMask != 0 ? (slot >= 0 && (un2PhysResistMask & (1UL << slot)) != 0) : EwExTank(viewer);
                var soaking = un2FiendishWailTowers.Any(t => SbExInCircle(viewer.Actor.Position, t.Actor.Position, 5f));
                return wantSoak ? [new("Soak the tower!", !soaking)] : [new("GTFO from tower!", soaking)];
            }
            case "P3Daat":
                foreach (var (_, p) in SbExLivingParty(false))
                    if (!ReferenceEquals(p, viewer) && SbExInCircle(viewer.Actor.Position, p.Actor.Position, 5f))
                        return [new("Spread!", true)];
                return [];
            case "P3Earthshaker":
                if (un2BossP3 == null) return [];
                foreach (var (ps, p) in EwExAllSlots())
                {
                    if ((un2EarthshakerTargets & (1UL << ps)) == 0) continue;
                    var dx = p.Actor.Position.X - un2BossP3.Actor.Position.X;
                    var dz = p.Actor.Position.Z - un2BossP3.Actor.Position.Z;
                    if (SbExConeCheck(viewer.Actor.Position, un2BossP3.Actor.Position, 60f, SbExAngleFromDirection(dx, dz), 15f * MathConstants.DegToRad))
                        return [new("GTFO from aoe!", true)];
                }
                return [];
            case "P3PillarOfMercyKnockback":
            case "P3Malkuth":
                return EwUnSimpleKbHints(viewer, rule);
        }
        return [];
    }

    private IEnumerable<BozjaZone> Un2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1TripleTrial":
                return EwUnCleaveNavigation(viewer, rule, 0x39DAu, Un2TripleTrialShape);
            case "P1Ein":
            case "P3Yesod":
            case "P3PillarOfMercyAOE":
                return Casts.Where(c => c.Rule == rule)
                    .Select((c, i) => new BozjaZone($"ewun/{rule.Component}/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation));
            case "EinSof":
                return un2EinSofActive.Select((a, i) =>
                    new BozjaZone($"ewun/einsof/{i}", rule.Component, default, Un2EinSofShape, a.Actor.Position with { Y = 0f }, 0f));
            case "P3Earthshaker":
                if (un2BossP3 == null) return [];
                return EwExAllSlots().Where(p => (un2EarthshakerTargets & (1UL << p.Slot)) != 0).Select((p, i) =>
                {
                    var dx = p.Actor.Actor.Position.X - un2BossP3.Actor.Position.X;
                    var dz = p.Actor.Actor.Position.Z - un2BossP3.Actor.Position.Z;
                    return new BozjaZone($"ewun/earthshaker/{i}", rule.Component, default, Un2EarthshakerShape,
                        un2BossP3.Actor.Position with { Y = 0f }, SbExAngleFromDirection(dx, dz));
                });
        }
        return [];
    }

    private IEnumerable<BozjaDamage> Un2Damage(BozjaRule rule) => [];

    private IEnumerable<(Vector3 From, Vector3 To)> Un2Movements(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "P3PillarOfMercyKnockback" or "P3Malkuth" => EwUnSimpleKbMovements(viewer, rule),
        _ => [],
    };

    private IEnumerable<(BozjaCast Cast, bool Safe)> Un2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1TripleTrial":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x39DAu))
                    yield return (EwExMakeCast(rule, origin, Un2TripleTrialShape, SbExQuantized(origin.Actor.Position), angle, default), false);
                yield break;
            case "P1FiendishRage":
                if (Primary != null)
                    foreach (var (ps, p) in EwExAllSlots())
                        if ((un2FiendishRageTargets & (1UL << ps)) != 0)
                            yield return (EwExMakeCast(rule, Primary, new CircleTemplate(6f), p.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P1Ratzon":
                if (Primary != null)
                {
                    foreach (var (ps, p) in SbExLivingParty(false))
                        if ((un2RatzonGreenTargets & (1UL << ps)) != 0)
                            yield return (EwExMakeCast(rule, Primary, new CircleTemplate(5f), p.Actor.Position with { Y = 0f }, 0f, default), true);
                    foreach (var (ps, p) in SbExLivingParty(false))
                        if ((un2RatzonPurpleTargets & (1UL << ps)) != 0)
                            yield return (EwExMakeCast(rule, Primary, new CircleTemplate(10f), p.Actor.Position with { Y = 0f }, 0f, default), false);
                }
                yield break;
            case "P3FiendishWail":
                foreach (var t in un2FiendishWailTowers)
                    yield return (EwExMakeCast(rule, t, new CircleTemplate(5f), t.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P3Daat":
                yield return (EwExMakeCast(rule, viewer, new CircleTemplate(5f), viewer.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Un2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1FiendishRage":
                foreach (var (ps, p) in SbExLivingParty(false))
                    if (!ReferenceEquals(p, viewer) && (un2FiendishRageTargets & (1UL << ps)) != 0)
                        yield return (p, true, null);
                yield break;
            case "P1Ratzon":
                foreach (var (ps, p) in SbExLivingParty(false))
                    if (!ReferenceEquals(p, viewer) && ((un2RatzonGreenTargets | un2RatzonPurpleTargets) & (1UL << ps)) != 0)
                        yield return (p, false, null);
                yield break;
            case "P3Earthshaker":
                foreach (var (ps, p) in SbExLivingParty(false))
                    if (!ReferenceEquals(p, viewer) && (un2EarthshakerTargets & (1UL << ps)) != 0)
                        yield return (p, false, null);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Un2DrawEnemies()
    {
        if (EndwalkerExtremePhase <= 0 && Primary != null)
            yield return (Primary, false, true);
        else if (EndwalkerExtremePhase == 2 && un2BossP3 != null)
            yield return (un2BossP3, false, true);
    }
}
