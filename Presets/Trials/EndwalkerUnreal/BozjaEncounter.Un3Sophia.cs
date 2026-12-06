using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly DonutTemplate Un3DonutShape = new(5f, 20f);
    private static readonly CircleTemplate Un3AeroShape = new(10f);
    private static readonly FanTemplate Un3ConeShape = new(20f, 90f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate Un3LightDewShape = RayRectangleTemplate.Symmetric(18f, 55f);
    private static readonly RayRectangleTemplate Un3OnrushShape = RayRectangleTemplate.Symmetric(16f, 55f);
    private static readonly CircleTemplate Un3QuasarProxShape = new(15f);
    private static readonly FanTemplate Un3GnosticRantShape = new(40f, 270f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate Un3GnosticSpearShape = RayRectangleTemplate.Symmetric(4f, 20.75f);
    private static readonly CircleTemplate Un3RingOfPainShape = new(5f);

    private BozjaActor? un3ArmsCaster;
    private DateTime un3ArmsActivation;

    // DirectionalParry states: active | (imminent << 4); 1=Front, 2=Back, 4=Left, 8=Right
    private readonly Dictionary<ulong, int> un3DemiurgeParryStates = [];
    private readonly List<(BozjaActor Caster, DateTime Activation)> un3RingCastPred = [];
    private readonly List<(Vector3 Pos, DateTime Activation)> un3RingEventPred = [];

    private ulong un3Pairs1;
    private ulong un3Pairs2;
    private DateTime un3PairsActivation;

    private float un3ScalesDist;
    private float un3ScalesDir;
    private DateTime un3ScalesAct;
    private int un3ScalesNumCasts;
    private bool un3ScalesRaidwideDone;

    private float un3QuasarDist;
    private float un3QuasarDir;
    private DateTime un3QuasarAct;
    private int un3QuasarWeightLeft;
    private int un3QuasarWeightRight;

    internal bool Un3DemiurgesActive => Actors.Values.Any(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid is 0x3E17u or 0x3E18u or 0x3E19u);
    internal bool Un3ScalesRaidwideDone => un3ScalesRaidwideDone;
    internal float Un3ScalesDistance => un3ScalesDist;
    internal int Un3ScalesNumCasts => un3ScalesNumCasts;
    internal bool Un3PairsActive => (un3Pairs1 | un3Pairs2) != 0;
    internal int Un3QuasarWeightSum => un3QuasarWeightLeft + un3QuasarWeightRight;
    internal int Un3QuasarNumCasts => EwExCount("Quasar");

    private void ClearUn3()
    {
        un3ArmsCaster = null;
        un3ArmsActivation = default;
        un3DemiurgeParryStates.Clear();
        un3RingCastPred.Clear();
        un3RingEventPred.Clear();
        un3Pairs1 = 0;
        un3Pairs2 = 0;
        un3PairsActivation = default;
        un3ScalesDist = 0;
        un3ScalesDir = 0;
        un3ScalesAct = default;
        un3ScalesNumCasts = 0;
        un3ScalesRaidwideDone = false;
        un3QuasarDist = 0;
        un3QuasarDir = 0;
        un3QuasarAct = default;
        un3QuasarWeightLeft = 0;
        un3QuasarWeightRight = 0;
    }

    private void ClearUn3Rule(string name)
    {
        switch (name)
        {
            case "ArmsOfWisdom": un3ArmsCaster = null; un3ArmsActivation = default; break;
            case "Demiurges": un3DemiurgeParryStates.Clear(); break;
            case "DivineSpark": Eyes.RemoveAll(e => e.Rule?.Component == "DivineSpark"); break;
            case "RingOfPain": un3RingCastPred.Clear(); un3RingEventPred.Clear(); break;
            case "Pairs": un3Pairs1 = 0; un3Pairs2 = 0; un3PairsActivation = default; break;
            case "ScalesOfWisdom":
                un3ScalesDist = 0; un3ScalesDir = 0; un3ScalesAct = default;
                un3ScalesNumCasts = 0; un3ScalesRaidwideDone = false; break;
            case "Quasar":
                un3QuasarDist = 0; un3QuasarDir = 0; un3QuasarAct = default;
                un3QuasarWeightLeft = 0; un3QuasarWeightRight = 0; break;
        }
    }

    private void UpdateUn3()
    {
        if (EndwalkerExtremePhase == 0 && (Primary == null || Primary.Destroyed || !Primary.Actor.Targetable))
        {
            TransitionEwExPhase(1);
            return;
        }
        if (EndwalkerExtremePhase == 1 && (Primary == null || Primary.Destroyed || Primary.Actor.Cast?.ActionId == 32170u))
        {
            TransitionEwExPhase(2);
            return;
        }
        if (EndwalkerExtremePhase == 2 && (Primary == null || Primary.Destroyed || Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3E15u)))
        {
            TransitionEwExPhase(3);
            return;
        }
        if (EwExHas("RingOfPain") && un3RingEventPred.Count != 0)
        {
            foreach (var z in Actors.Values)
            {
                if (z.Destroyed || z.Actor.Oid != 0x1EA199u || z.Actor.EventState == 7) continue;
                for (var i = 0; i < un3RingEventPred.Count; ++i)
                {
                    if (SbExInCircle(un3RingEventPred[i].Pos, z.Actor.Position, 2f))
                    {
                        un3RingEventPred.RemoveAt(i);
                        break;
                    }
                }
            }
        }
        if (EwExHas("Pairs") && Now > un3PairsActivation && (un3Pairs1 | un3Pairs2) != 0)
        {
            un3Pairs1 = 0;
            un3Pairs2 = 0;
        }
    }

    private void Un3Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (status.Id != 680u || (onlyRule != null && onlyRule.Component != "Demiurges") || !EwExHas("Demiurges"))
            return;
        if (gain)
        {
            un3DemiurgeParryStates[actor.Actor.Id] = status.Param & 0xF;
        }
        else
        {
            var next = un3DemiurgeParryStates.GetValueOrDefault(actor.Actor.Id, 0) & ~0xF;
            if (next == 0) un3DemiurgeParryStates.Remove(actor.Actor.Id);
            else un3DemiurgeParryStates[actor.Actor.Id] = next;
        }
    }

    private void Un3Icon(BozjaActor actor, uint icon)
    {
        if (!EwExHas("Pairs")) return;
        var slot = SbExSlot(actor);
        if (slot < 0) return;
        if (icon == 77u)
        {
            un3Pairs1 |= 1UL << slot;
            un3PairsActivation = Now.AddSeconds(5d);
        }
        else if (icon == 78u)
        {
            un3Pairs2 |= 1UL << slot;
            un3PairsActivation = Now.AddSeconds(5d);
        }
    }

    private void ReplayUn3Rule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArmsOfWisdom":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.NativeNpc && a.Cast is { ActionId: 32190u })
                    { un3ArmsCaster = a; un3ArmsActivation = Activation(a); }
                break;
            case "Demiurges":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.NativeNpc && a.Cast is { ActionId: 32181u or 32182u } c)
                        un3DemiurgeParryStates[a.Actor.Id] = ((c.ActionId == 32181u ? 0x3 : 0xC) << 4) | (un3DemiurgeParryStates.GetValueOrDefault(a.Actor.Id, 0) & 0xF);
                break;
            case "RingOfPain":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.NativeNpc && a.Cast is { ActionId: 32180u })
                        un3RingCastPred.Add((a, Activation(a)));
                break;
            case "Quasar":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.NativeNpc && a.Cast is { ActionId: 32162u or 32163u })
                        StartUn3QuasarWeight(a, a.Cast.ActionId);
                break;
        }
    }

    private void StartUn3QuasarWeight(BozjaActor caster, uint aid)
    {
        var weight = aid == 32162u ? 1 : aid == 32163u ? 3 : 0;
        if (weight == 0) return;
        if (caster.Actor.Position.X < 0f) un3QuasarWeightLeft += weight;
        else un3QuasarWeightRight += weight;
        un3QuasarDist = (un3QuasarWeightLeft - un3QuasarWeightRight) switch
        {
            0 => 0f,
            1 or -1 => 28f,
            _ => 37f,
        };
        un3QuasarDir = (un3QuasarWeightLeft > un3QuasarWeightRight ? -90f : 90f) * MathConstants.DegToRad;
        un3QuasarAct = Activation(caster, 0.7f);
    }

    private bool StartUn3Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "ThunderDonut": return EwUnAddSimpleCast(actor, rule, aid, 32166u, Un3DonutShape);
            case "ExecuteDonut": return EwUnAddSimpleCast(actor, rule, aid, 32167u, Un3DonutShape);
            case "Aero": return EwUnAddSimpleCast(actor, rule, aid, 32168u, Un3AeroShape);
            case "ExecuteAero": return EwUnAddSimpleCast(actor, rule, aid, 32169u, Un3AeroShape);
            case "ThunderCone": return EwUnAddSimpleCast(actor, rule, aid, 32170u, Un3ConeShape);
            case "ExecuteCone": return EwUnAddSimpleCast(actor, rule, aid, 32171u, Un3ConeShape);
            case "LightDewShort": return EwUnAddSimpleCast(actor, rule, aid, 32185u, Un3LightDewShape);
            case "LightDewLong": return EwUnAddSimpleCast(actor, rule, aid, 32186u, Un3LightDewShape);
            case "Onrush": return EwUnAddSimpleCast(actor, rule, aid, 32187u, Un3OnrushShape);
            case "Gnosis": return EwUnAddSimpleKb(actor, rule, aid, 32188u, 25f, ignoreImmunes: false);
            case "QuasarProximity1": return EwUnAddSimpleCast(actor, rule, aid, 32193u, Un3QuasarProxShape);
            case "QuasarProximity2": return EwUnAddSimpleCast(actor, rule, aid, 32194u, Un3QuasarProxShape);
            case "ArmsOfWisdom":
                if (aid == 32190u)
                {
                    un3ArmsCaster = actor;
                    un3ArmsActivation = Activation(actor);
                    return true;
                }
                return false;
            case "Demiurges":
                if (aid is 32181u or 32182u)
                {
                    var sides = aid == 32181u ? 0x3 : 0xC;
                    un3DemiurgeParryStates[actor.Actor.Id] = (sides << 4) | (un3DemiurgeParryStates.GetValueOrDefault(actor.Actor.Id, 0) & 0xF);
                    return true;
                }
                return false;
            case "DivineSpark":
                return false;
            case "GnosticRant": return EwUnAddSimpleCast(actor, rule, aid, 32178u, Un3GnosticRantShape);
            case "GnosticSpear": return EwUnAddSimpleCast(actor, rule, aid, 32179u, Un3GnosticSpearShape);
            case "RingOfPain":
                if (aid == 32180u)
                {
                    un3RingCastPred.Add((actor, Activation(actor)));
                    return true;
                }
                return false;
            case "Quasar":
                StartUn3QuasarWeight(actor, aid);
                return aid is 32162u or 32163u;
            case "Cintamani":
            case "Pairs":
            case "ScalesOfWisdom":
                return true;
        }
        return false;
    }

    private bool FinishUn3Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "ThunderDonut": case "ExecuteDonut":
            case "Aero": case "ExecuteAero":
            case "ThunderCone": case "ExecuteCone":
            case "LightDewShort": case "LightDewLong":
            case "Onrush":
            case "QuasarProximity1": case "QuasarProximity2":
            case "GnosticRant": case "GnosticSpear":
                if (rule.Actions.Contains(aid))
                {
                    Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                }
                return false;
            case "Gnosis":
                if (rule.Actions.Contains(aid))
                {
                    ewUnSimpleKnockbacks.RemoveAll(k => k.Rule == rule && k.SourceId == actor.Actor.Id);
                    return true;
                }
                return false;
            case "ArmsOfWisdom":
                if (aid == 32190u)
                {
                    un3ArmsCaster = null;
                    return true;
                }
                return false;
            case "RingOfPain":
                if (aid == 32180u)
                {
                    un3RingCastPred.RemoveAll(p => ReferenceEquals(p.Caster, actor));
                    return true;
                }
                return false;
            case "DivineSpark":
                return false;
            default:
                return true;
        }
    }

    private void Un3Effect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        switch (action)
        {
            case 32166u: if (EwExHas("ThunderDonut")) IncEwExCount("ThunderDonut"); break;
            case 32167u: if (EwExHas("ExecuteDonut")) IncEwExCount("ExecuteDonut"); break;
            case 32168u: if (EwExHas("Aero")) IncEwExCount("Aero"); break;
            case 32169u: if (EwExHas("ExecuteAero")) IncEwExCount("ExecuteAero"); break;
            case 32170u: if (EwExHas("ThunderCone")) IncEwExCount("ThunderCone"); break;
            case 32171u: if (EwExHas("ExecuteCone")) IncEwExCount("ExecuteCone"); break;
            case 32185u: if (EwExHas("LightDewShort")) IncEwExCount("LightDewShort"); break;
            case 32186u: if (EwExHas("LightDewLong")) IncEwExCount("LightDewLong"); break;
            case 32187u: if (EwExHas("Onrush")) IncEwExCount("Onrush"); break;
            case 32188u: if (EwExHas("Gnosis")) IncEwExCount("Gnosis"); break;
            case 32191u: if (EwExHas("Cintamani")) IncEwExCount("Cintamani"); break;
            case 32193u: if (EwExHas("QuasarProximity1")) IncEwExCount("QuasarProximity1"); break;
            case 32194u: if (EwExHas("QuasarProximity2")) IncEwExCount("QuasarProximity2"); break;
            case 32190u: if (EwExHas("ArmsOfWisdom")) IncEwExCount("ArmsOfWisdom"); break;
            case 32176u: if (EwExHas("DivineSpark")) IncEwExCount("DivineSpark"); break;
            case 32178u: if (EwExHas("GnosticRant")) IncEwExCount("GnosticRant"); break;
            case 32179u: if (EwExHas("GnosticSpear")) IncEwExCount("GnosticSpear"); break;
            case 32180u:
                if (EwExHas("RingOfPain"))
                {
                    IncEwExCount("RingOfPain");
                    var pt = Actors.GetValueOrDefault(target)?.Actor.Position ?? pos ?? default;
                    un3RingEventPred.Add((pt with { Y = 0f }, Now.AddSeconds(1.7d)));
                }
                break;
            case 32156u:
                if (EwExHas("ScalesOfWisdom"))
                {
                    un3ScalesDist = 28f;
                    un3ScalesDir = -90f * MathConstants.DegToRad;
                    un3ScalesAct = Now.AddSeconds(8d);
                }
                break;
            case 32192u:
                if (EwExHas("ScalesOfWisdom"))
                {
                    un3ScalesDist = 0f;
                    ++un3ScalesNumCasts;
                    if (un3ScalesNumCasts == 1)
                    {
                        un3ScalesDist = 28f;
                        un3ScalesDir = 90f * MathConstants.DegToRad;
                        un3ScalesAct = Now.AddSeconds(4.9d);
                    }
                }
                if (EwExHas("Quasar"))
                {
                    un3QuasarDist = 0f;
                    IncEwExCount("Quasar");
                }
                break;
            case 32198u:
                if (EwExHas("ScalesOfWisdom"))
                    un3ScalesRaidwideDone = true;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, int AttackSide, int ActiveSides, int ForbiddenSides)> Un3DemiurgeChecks(BozjaActor viewer)
    {
        if (un3DemiurgeParryStates.Count == 0) yield break;
        foreach (var target in Actors.Values)
        {
            if (target.Destroyed || target.Actor.Dead || target.Actor.Oid is not (0x3E17u or 0x3E18u or 0x3E19u))
                continue;
            if (!un3DemiurgeParryStates.TryGetValue(target.Actor.Id, out var state)) continue;
            var active = state & 0xF;
            var imminent = (state >> 4) & 0xF;
            var forbidden = active | imminent;
            var dx = viewer.Actor.Position.X - target.Actor.Position.X;
            var dz = viewer.Actor.Position.Z - target.Actor.Position.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var nx = len > 0f ? dx / len : 0f;
            var nz = len > 0f ? dz / len : 0f;
            var (fx, fz) = EwExDir(target.Actor.Rotation);
            var (ox, oz) = (fz, -fx); // OrthoL in BossMod (rot.ToDirection().OrthoL() == (Z, -X))
            var fwdDot = nx * fx + nz * fz;
            var attackSide = fwdDot > 0.7071067f ? 1 : fwdDot < -0.7071067f ? 2 : (nx * ox + nz * oz > 0f ? 4 : 8);
            yield return (target, attackSide, active, forbidden);
        }
    }

    private IEnumerable<BozjaAoe> Un3Visible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ThunderDonut": case "ExecuteDonut":
            case "Aero": case "ExecuteAero":
            case "ThunderCone": case "ExecuteCone":
            case "LightDewShort": case "LightDewLong":
            case "Onrush":
            case "QuasarProximity1": case "QuasarProximity2":
            case "GnosticRant": case "GnosticSpear":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, false);
                yield break;
            case "RingOfPain":
                foreach (var p in un3RingCastPred)
                    if (p.Caster.Actor.Cast is { } c)
                        yield return new(EwExMakeCast(rule, p.Caster, Un3RingOfPainShape,
                            (Actors.GetValueOrDefault(c.TargetId)?.Actor.Position ?? c.Location) with { Y = 0f }, 0f, p.Activation), false);
                foreach (var p in un3RingEventPred)
                    if (Primary != null)
                        yield return new(EwExMakeCast(rule, Primary, Un3RingOfPainShape, p.Pos, 0f, p.Activation), false);
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EA199u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, Un3RingOfPainShape, SbExQuantized(z.Actor.Position), 0f, default), false);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> Un3Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ThunderDonut": case "ExecuteDonut":
            case "Aero": case "ExecuteAero":
            case "ThunderCone": case "ExecuteCone":
            case "LightDewShort": case "LightDewLong":
            case "Onrush":
            case "QuasarProximity1": case "QuasarProximity2":
            case "GnosticRant": case "GnosticSpear":
                foreach (var c in Casts)
                    if (c.Rule == rule && c.Contains(viewer.Actor.Position))
                        return [new("GTFO from aoe!", true)];
                return [];
            case "RingOfPain":
                return Un3Visible(rule).Any(a => a.Cast.Contains(viewer.Actor.Position))
                    ? [new("GTFO from voidzone!", true)] : [];
            case "Gnosis":
                return EwUnSimpleKbHints(viewer, rule);
            case "ArmsOfWisdom":
            {
                var hints = new List<BozjaHint>();
                if (un3ArmsCaster?.Actor.Cast is { } c && c.TargetId == viewer.Actor.Id
                    && !EwExIsKnockbackImmune(viewer, un3ArmsActivation))
                {
                    var moved = EwUnMoveAwayFromOrigin(viewer.Actor.Position, un3ArmsCaster.Actor.Position, 5f);
                    if (!Arena.Contains(moved, 0))
                        hints.Add(new("About to be knocked into danger!", true));
                }
                if (un3ArmsCaster?.Actor.Cast is { } c2 && c2.TargetId == un3ArmsCaster.Actor.TargetId)
                {
                    if (un3ArmsCaster.Actor.TargetId == viewer.Actor.Id)
                        hints.Add(new("Pass aggro to co-tank!", true));
                    else if (EwExTank(viewer))
                        hints.Add(new("Taunt!", true));
                }
                return hints;
            }
            case "Demiurges":
                foreach (var d in Un3DemiurgeChecks(viewer))
                    if (d.Actor.Actor.Id == viewer.Actor.TargetId && (d.ForbiddenSides & d.AttackSide) != 0)
                        return [new("Attack target from unshielded side!", true)];
                return [];
            case "Pairs":
            {
                var slot = SbExSlot(viewer);
                if (slot < 0) return [];
                var is1 = (un3Pairs1 & (1UL << slot)) != 0;
                var is2 = !is1 && (un3Pairs2 & (1UL << slot)) != 0;
                if (!is1 && !is2) return [];
                var same = is1 ? un3Pairs1 : un3Pairs2;
                var opp = is1 ? un3Pairs2 : un3Pairs1;
                var atRisk = SbExLivingParty(false).Any(p => (opp & (1UL << p.Slot)) != 0 && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 4f))
                    || !SbExLivingParty(false).Any(p => p.Slot != slot && (same & (1UL << p.Slot)) != 0 && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 4f));
                return atRisk ? [new("Stack with opposite color!", true)] : [];
            }
            case "ScalesOfWisdom":
                return EwUnTiltHints(viewer, un3ScalesDist, un3ScalesDir, un3ScalesAct);
            case "Quasar":
                return EwUnTiltHints(viewer, un3QuasarDist, un3QuasarDir, un3QuasarAct);
        }
        return [];
    }

    private IEnumerable<BozjaZone> Un3Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ThunderDonut": case "ExecuteDonut":
            case "Aero": case "ExecuteAero":
            case "ThunderCone": case "ExecuteCone":
            case "LightDewShort": case "LightDewLong":
            case "Onrush":
            case "QuasarProximity1": case "QuasarProximity2":
            case "GnosticRant": case "GnosticSpear":
                return Casts.Where(c => c.Rule == rule)
                    .Select((c, i) => new BozjaZone($"ewun/{rule.Component}/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation));
            case "RingOfPain":
                return Un3Visible(rule).Select((v, i) =>
                    new BozjaZone($"ewun/ringofpain/{i}", rule.Component, v.Cast.Activation, Un3RingOfPainShape, v.Cast.Origin, 0f));
            case "Demiurges":
            {
                var list = new List<BozjaZone>();
                foreach (var d in Un3DemiurgeChecks(viewer))
                {
                    if ((d.ForbiddenSides & d.AttackSide) != 0 && viewer.Actor.TargetId == d.Actor.Actor.Id)
                    {
                        var origin = d.Actor.Actor.Position with { Y = 0f };
                        var rot = d.Actor.Actor.Rotation;
                        void AddSide(int bit, float off, string tag)
                        {
                            if ((d.ForbiddenSides & bit) != 0)
                                list.Add(new($"ewun/parry/{d.Actor.BirthOrder}/{tag}", rule.Component, DateTime.MaxValue,
                                    new SbExConeSdfTemplate(origin, 100f, rot + off, 45f * MathConstants.DegToRad), origin, 0f));
                        }
                        AddSide(1, 0f, "f");
                        AddSide(4, 90f * MathConstants.DegToRad, "l");
                        AddSide(2, 180f * MathConstants.DegToRad, "b");
                        AddSide(8, 270f * MathConstants.DegToRad, "r");
                    }
                }
                return list;
            }
        }
        return [];
    }

    private IEnumerable<BozjaDamage> Un3Damage(BozjaRule rule) => [];

    private IEnumerable<(Vector3 From, Vector3 To)> Un3Movements(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Gnosis": return EwUnSimpleKbMovements(viewer, rule);
            case "ArmsOfWisdom":
                if (un3ArmsCaster?.Actor.Cast is { } c && c.TargetId == viewer.Actor.Id
                    && !EwExIsKnockbackImmune(viewer, un3ArmsActivation))
                {
                    var from = viewer.Actor.Position with { Y = 0f };
                    var to = EwUnMoveAwayFromOrigin(from, un3ArmsCaster.Actor.Position with { Y = 0f }, 5f);
                    if (to != from) return [(from, to)];
                }
                return [];
            case "ScalesOfWisdom": return EwUnTiltMovements(viewer, un3ScalesDist, un3ScalesDir, un3ScalesAct);
            case "Quasar": return EwUnTiltMovements(viewer, un3QuasarDist, un3QuasarDir, un3QuasarAct);
        }
        return [];
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Un3ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "Pairs" || Primary == null) yield break;
        var slot = SbExSlot(viewer);
        foreach (var (ps, p) in SbExLivingParty(false))
            if (!ReferenceEquals(p, viewer) && (un3Pairs1 & (1UL << ps)) != 0)
                yield return (EwExMakeCast(rule, Primary, new CircleTemplate(4f), p.Actor.Position with { Y = 0f }, 0f, default),
                    !(slot >= 0 && (un3Pairs1 & (1UL << slot)) != 0));
        foreach (var (ps, p) in SbExLivingParty(false))
            if (!ReferenceEquals(p, viewer) && (un3Pairs2 & (1UL << ps)) != 0)
                yield return (EwExMakeCast(rule, Primary, new CircleTemplate(4f), p.Actor.Position with { Y = 0f }, 0f, default),
                    !(slot >= 0 && (un3Pairs2 & (1UL << slot)) != 0));
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Un3DrawEnemies()
    {
        if (EwExHas("Demiurges"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && !a.Actor.Dead && a.Actor.Oid is 0x3E17u or 0x3E18u or 0x3E19u)
                    yield return (a, false, true);
    }

    private IEnumerable<BozjaHint> EwUnTiltHints(BozjaActor viewer, float dist, float dir, DateTime act)
    {
        if (dist <= 0f || EwExIsKnockbackImmune(viewer, act)) yield break;
        var (s, c) = EwExDir(dir);
        var to = new Vector3(viewer.Actor.Position.X + dist * s, 0f, viewer.Actor.Position.Z + dist * c);
        if (!Arena.Contains(to, 0))
            yield return new("About to be knocked into danger!", true);
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwUnTiltMovements(BozjaActor viewer, float dist, float dir, DateTime act)
    {
        if (dist <= 0f || EwExIsKnockbackImmune(viewer, act)) yield break;
        var from = viewer.Actor.Position with { Y = 0f };
        var (s, c) = EwExDir(dir);
        var to = new Vector3(from.X + dist * s, 0f, from.Z + dist * c);
        yield return (from, to);
    }
}
