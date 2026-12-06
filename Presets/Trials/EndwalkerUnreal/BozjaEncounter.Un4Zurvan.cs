using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly FanTemplate Un4MetalCutterShape = new(37.44f, 90f * MathConstants.DegToRad);
    private static readonly FanTemplate Un4PlatformShape = new(20f, 90f * MathConstants.DegToRad);
    private static readonly CircleTemplate Un4FlareStarShape = new(6f);
    private static readonly CircleTemplate Un4IcyShape = new(5f);
    private static readonly FanTemplate Un4HalberdShape = new(55.27f, 270f * MathConstants.DegToRad);
    private static readonly CircleTemplate Un4TailEndShape = new(15f);
    private static readonly DonutTemplate Un4CiclicleShape = new(10f, 20f);
    private static readonly CircleTemplate Un4SouthernCrossShape = new(6f);
    private static readonly RayRectangleTemplate Un4WaveCannonSoloShape = RayRectangleTemplate.Symmetric(10f, 55.27f);
    private static readonly CircleTemplate Un4TyrfingFireShape = new(5f);
    private static readonly CircleTemplate Un4CometShape = new(4f);
    private static readonly RayRectangleTemplate Un4TwinSpiritShape = RayRectangleTemplate.Symmetric(10f, 50f);
    private static readonly CircleTemplate Un4HalberdVoidzoneShape = new(8f);

    private BozjaActor? un4BossP2;
    private int un4EidosPhase;
    private readonly List<(float Rotation, DateTime Activation)> un4ForbiddenPlatforms = [];

    private readonly List<(BozjaActor Caster, Vector3 Origin, float Rotation, DateTime Activation)> un4TwinSpirits = [];
    private readonly List<EwExSpreadEntry> un4FlamingHalberdSpreads = [];
    private readonly List<EwExStackEntry> un4SoarStacks = [];
    private readonly List<EwExSpreadEntry> un4SoarSpreads = [];

    private BozjaActor? un4ClawCaster;
    private DateTime un4ClawActivation;
    private BozjaActor? un4ClawWildSource;
    private BozjaActor? un4ClawWildTarget;

    private readonly List<EwExBait> un4WaveCannonSoloBaits = [];
    private readonly (int Color, int Partner, bool TooFar)[] un4BrokenSealStates = new (int, int, bool)[64];
    private int un4BrokenSealAssigned;
    private int un4BrokenSealCasts;

    internal int Un4EidosPhase => un4EidosPhase;
    internal int Un4PlatformCount => un4ForbiddenPlatforms.Count;
    internal int Un4BrokenSealAssigned => un4BrokenSealAssigned;
    internal int Un4BrokenSealCasts => un4BrokenSealCasts;
    internal bool Un4FlamingHalberdActive => un4FlamingHalberdSpreads.Count > 0;
    internal bool Un4SoarDiveActive => un4SoarStacks.Count > 0 || un4SoarSpreads.Count > 0;
    internal int Un4SoarStackCount => un4SoarStacks.Count;
    internal bool Un4ClawWildReady => un4ClawWildSource != null || (un4ClawWildTarget != null && un4ClawWildTarget.Actor.Dead);

    private void ClearUn4(bool phaseTransition)
    {
        if (!phaseTransition)
        {
            un4BossP2 = null;
            un4EidosPhase = 0;
        }
        un4ForbiddenPlatforms.Clear();
        un4TwinSpirits.Clear();
        un4FlamingHalberdSpreads.Clear();
        un4SoarStacks.Clear();
        un4SoarSpreads.Clear();
        un4ClawCaster = null;
        un4ClawActivation = default;
        un4ClawWildSource = null;
        un4ClawWildTarget = null;
        un4WaveCannonSoloBaits.Clear();
        Array.Fill(un4BrokenSealStates, (0, -1, false));
        un4BrokenSealAssigned = 0;
        un4BrokenSealCasts = 0;
    }

    private void ClearUn4Rule(string name)
    {
        switch (name)
        {
            case "P2Eidos": un4EidosPhase = 0; break;
            case "P1Platforms": un4ForbiddenPlatforms.Clear(); break;
            case "P2MeracydianFear": Eyes.RemoveAll(e => e.Rule?.Component == "P2MeracydianFear"); break;
            case "P2SoarTwinSpirit": un4TwinSpirits.Clear(); break;
            case "P2SoarFlamingHalberd": un4FlamingHalberdSpreads.Clear(); break;
            case "P2SoarDemonicDiveCoolFlame": un4SoarStacks.Clear(); un4SoarSpreads.Clear(); break;
            case "P2DemonsClawKnockback": un4ClawCaster = null; un4ClawActivation = default; break;
            case "P2DemonsClawWaveCannon": un4ClawWildSource = null; un4ClawWildTarget = null; break;
            case "P2WaveCannon": un4WaveCannonSoloBaits.Clear(); break;
            case "P2BrokenSeal":
                Array.Fill(un4BrokenSealStates, (0, -1, false));
                un4BrokenSealAssigned = 0;
                un4BrokenSealCasts = 0;
                break;
        }
    }

    private void Un4ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x3F67u)
            un4BossP2 ??= actor;
    }

    private void UpdateUn4()
    {
        if (un4BossP2 == null)
            un4BossP2 = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3F67u);
        if (EndwalkerExtremePhase == 0 && (Primary == null || Primary.Destroyed || un4EidosPhase >= 1))
            TransitionEwExPhase(1);
        else if (EndwalkerExtremePhase == 1 && (Primary == null || Primary.Destroyed || un4EidosPhase >= 2))
            TransitionEwExPhase(2);
        else if (EndwalkerExtremePhase == 2 && (Primary == null || Primary.Destroyed || un4EidosPhase >= 3))
            TransitionEwExPhase(3);
    }

    private void Un4Animation(ulong source, uint state)
    {
        if (!EwExHas("P1Platforms") || Actors.GetValueOrDefault(source) is not { } actor)
            return;
        float? dir = actor.Actor.Oid switch
        {
            0x1EA28Au => 90f * MathConstants.DegToRad,
            0x1EA28Bu => 180f * MathConstants.DegToRad,
            0x1EA28Cu => -90f * MathConstants.DegToRad,
            _ => null,
        };
        if (dir == null) return;
        if (state == 0x00040008u)
            un4ForbiddenPlatforms.Add((dir.Value, Now.AddSeconds(5d)));
        else if (state == 0x00100020u)
            IncEwExCount("P1Platforms");
    }

    private void Un4Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (lost || (onlyRule != null && onlyRule.Component != "P2BrokenSeal") || !EwExHas("P2BrokenSeal"))
            return;
        if (tether.Id is 1u or 5u or 8u)
        {
            var from = SbExSlot(source);
            var to = Party.FirstOrDefault(p => p.EntityId == tether.Target)?.Slot ?? -1;
            if (from is >= 0 and < 64 && to is >= 0 and < 64)
            {
                var tooFar = tether.Id == 1u;
                un4BrokenSealStates[from] = (un4BrokenSealStates[from].Color, to, tooFar);
                un4BrokenSealStates[to] = (un4BrokenSealStates[to].Color, from, tooFar);
            }
        }
    }

    private void Un4Icon(BozjaActor actor, uint icon)
    {
        switch (icon)
        {
            case 44u:
                if (EwExHas("P2SoarFlamingHalberd"))
                    un4FlamingHalberdSpreads.Add(new(actor, 12f, Now.AddSeconds(5.1d)));
                break;
            case 62u:
                if (EwExHas("P2SoarDemonicDiveCoolFlame"))
                    un4SoarStacks.Add(new(actor, 7f, Now.AddSeconds(5.1d), 7, 8, 0));
                break;
            case 23u:
                if (EwExHas("P2SoarDemonicDiveCoolFlame"))
                    un4SoarSpreads.Add(new(actor, 8f, Now.AddSeconds(5.1d)));
                break;
        }
    }

    private void ReplayUn4Rule(BozjaRule rule)
    {
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed || !a.NativeNpc || a.Cast is not { } c) continue;
            if (rule.Component == "P2DemonsClawWaveCannon" && c.ActionId == 34170u)
                un4ClawWildTarget = Actors.GetValueOrDefault(c.TargetId);
            else if (rule.Component == "P2DemonsClawWaveCannon" && c.ActionId == 34171u)
                un4ClawWildSource = a;
            else if (rule.Component == "P2DemonsClawKnockback" && c.ActionId == 34170u)
            { un4ClawCaster = a; un4ClawActivation = Activation(a); }
            else if (rule.Component == "P2WaveCannon" && c.ActionId == 34172u && Actors.GetValueOrDefault(c.TargetId) is { } bt)
                un4WaveCannonSoloBaits.Add(new(a, bt, Un4WaveCannonSoloShape, Activation(a)));
            else if (rule.Component == "P2SoarTwinSpirit" && c.ActionId == 34139u)
            {
                var loc = c.Location with { Y = 0f };
                var dx = loc.X - a.Actor.Position.X;
                var dz = loc.Z - a.Actor.Position.Z;
                un4TwinSpirits.Add((a, loc, SbExAngleFromDirection(dx, dz), Activation(a)));
            }
        }
    }

    private bool StartUn4Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "P1FlareStar": return EwUnAddSimpleCast(actor, rule, aid, 34136u, Un4FlareStarShape);
            case "P2BitingHalberd": return EwUnAddSimpleCast(actor, rule, aid, 34146u, Un4HalberdShape);
            case "P2TailEnd": return EwUnAddSimpleCast(actor, rule, aid, 34147u, Un4TailEndShape);
            case "P2Ciclicle": return EwUnAddSimpleCast(actor, rule, aid, 34148u, Un4CiclicleShape);
            case "P2SouthernCross": return EwUnAddSimpleCast(actor, rule, aid, 34150u, Un4SouthernCrossShape);
            case "P2Comet": return EwUnAddSimpleCast(actor, rule, aid, 34157u, Un4CometShape);
            case "P2MeracydianFear": return false;
            case "P2SoarTwinSpirit":
                if (aid == 34139u)
                {
                    var loc = cast.Location with { Y = 0f };
                    var dx = loc.X - actor.Actor.Position.X;
                    var dz = loc.Z - actor.Actor.Position.Z;
                    un4TwinSpirits.Add((actor, loc, SbExAngleFromDirection(dx, dz), Activation(actor)));
                    return true;
                }
                return false;
            case "P2DemonsClawKnockback":
                if (aid == 34170u)
                {
                    un4ClawCaster = actor;
                    un4ClawActivation = Activation(actor);
                    return true;
                }
                return false;
            case "P2DemonsClawWaveCannon":
                if (aid == 34171u)
                {
                    un4ClawWildSource = actor;
                    return true;
                }
                if (aid == 34170u)
                {
                    un4ClawWildTarget = Actors.GetValueOrDefault(cast.TargetId);
                    return true;
                }
                return false;
            case "P2WaveCannon":
                if (aid == 34172u && Actors.GetValueOrDefault(cast.TargetId) is { } bt)
                {
                    un4WaveCannonSoloBaits.Add(new(actor, bt, Un4WaveCannonSoloShape, Activation(actor)));
                    return true;
                }
                return false;
            default:
                return true;
        }
    }

    private bool FinishUn4Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "P1FlareStar": case "P2BitingHalberd": case "P2TailEnd": case "P2Ciclicle": case "P2SouthernCross": case "P2Comet":
                if (rule.Actions.Contains(aid))
                {
                    Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                }
                return false;
            case "P2MeracydianFear":
                return false;
            case "P2SoarTwinSpirit":
                if (aid == 34139u)
                {
                    var idx = un4TwinSpirits.FindIndex(p => ReferenceEquals(p.Caster, actor));
                    if (idx >= 0)
                    {
                        var loc = spell.Location with { Y = 0f };
                        un4TwinSpirits[idx] = (actor, loc, SbExAngleFromDirection(Center.X - loc.X, Center.Z - loc.Z), Now.AddSeconds(9.2d));
                    }
                    return true;
                }
                if (aid == 34140u)
                {
                    un4TwinSpirits.RemoveAll(p => ReferenceEquals(p.Caster, actor));
                    IncEwExCount("P2SoarTwinSpirit");
                    return true;
                }
                return false;
            case "P2DemonsClawKnockback":
                if (aid == 34170u) { un4ClawCaster = null; return true; }
                return false;
            case "P2DemonsClawWaveCannon":
                if (aid == 34171u) { un4ClawWildSource = null; return true; }
                return false;
            case "P2WaveCannon":
                if (aid == 34172u)
                {
                    un4WaveCannonSoloBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                    return true;
                }
                return false;
            default:
                return true;
        }
    }

    private void Un4Effect(uint action, ulong target)
    {
        switch (action)
        {
            case 34138u: if (un4EidosPhase < 1) un4EidosPhase = 1; break;
            case 34144u: if (un4EidosPhase < 2) un4EidosPhase = 2; break;
            case 34152u: if (un4EidosPhase < 3) un4EidosPhase = 3; break;
            case 34175u: if (EwExHas("P1MetalCutter")) IncEwExCount("P1MetalCutter"); break;
            case 34136u: if (EwExHas("P1FlareStar")) IncEwExCount("P1FlareStar"); break;
            case 34137u: if (EwExHas("P1Purge")) IncEwExCount("P1Purge"); break;
            case 34169u: if (EwExHas("P2MetalCutter")) IncEwExCount("P2MetalCutter"); break;
            case 34146u: if (EwExHas("P2BitingHalberd")) IncEwExCount("P2BitingHalberd"); break;
            case 34147u: if (EwExHas("P2TailEnd")) IncEwExCount("P2TailEnd"); break;
            case 34148u: if (EwExHas("P2Ciclicle")) IncEwExCount("P2Ciclicle"); break;
            case 34150u: if (EwExHas("P2SouthernCross")) IncEwExCount("P2SouthernCross"); break;
            case 34157u: if (EwExHas("P2Comet")) IncEwExCount("P2Comet"); break;
            case 34159u: if (EwExHas("P2MeracydianFear")) IncEwExCount("P2MeracydianFear"); break;
            case 34141u:
                if (EwExHas("P2SoarFlamingHalberd"))
                {
                    un4FlamingHalberdSpreads.Clear();
                    IncEwExCount("P2SoarFlamingHalberd");
                }
                break;
            case 34142u:
                if (EwExHas("P2SoarDemonicDiveCoolFlame"))
                {
                    un4SoarStacks.Clear();
                    IncEwExCount("P2SoarDemonicDiveCoolFlame");
                }
                break;
            case 34143u:
                if (EwExHas("P2SoarDemonicDiveCoolFlame"))
                {
                    un4SoarSpreads.Clear();
                    IncEwExCount("P2SoarDemonicDiveCoolFlame");
                }
                break;
            case 34170u: if (EwExHas("P2DemonsClawKnockback")) IncEwExCount("P2DemonsClawKnockback"); break;
            case 34171u: if (EwExHas("P2DemonsClawWaveCannon")) IncEwExCount("P2DemonsClawWaveCannon"); break;
            case 34172u: if (EwExHas("P2WaveCannon")) IncEwExCount("P2WaveCannon"); break;
            case 34168u: if (EwExHas("P2TyrfingFire")) IncEwExCount("P2TyrfingFire"); break;
            case 34160u:
            case 34161u:
                if (EwExHas("P2BrokenSeal"))
                {
                    ++un4BrokenSealAssigned;
                    var slot = Party.FirstOrDefault(p => p.EntityId == target)?.Slot ?? -1;
                    if (slot is >= 0 and < 64)
                    {
                        var st = un4BrokenSealStates[slot];
                        un4BrokenSealStates[slot] = (action == 34160u ? 1 : 2, st.Partner, st.TooFar);
                    }
                }
                break;
            case 34162u: case 34163u: case 34164u: case 34165u: case 34178u: case 34179u:
                if (EwExHas("P2BrokenSeal"))
                    ++un4BrokenSealCasts;
                break;
        }
    }

    private (Vector3 Origin, float DirX, float DirZ, float Length)? Un4ClawWildAoe()
    {
        if (un4ClawWildSource == null || un4ClawWildTarget == null)
            return null;
        var sPos = un4ClawWildSource.Actor.Position with { Y = 0f };
        var tPos = un4ClawWildTarget.Actor.Position with { Y = 0f };
        var dx = tPos.X - sPos.X;
        var dz = tPos.Z - sPos.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        return len > 0f ? (sPos, dx / len, dz / len, len) : (sPos, 0f, 0f, 0f);
    }

    private IEnumerable<BozjaAoe> Un4Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1Platforms":
                if (Primary == null) yield break;
                foreach (var p in un4ForbiddenPlatforms)
                    yield return new(EwExMakeCast(rule, Primary, Un4PlatformShape, Center, p.Rotation, p.Activation), false);
                yield break;
            case "P1FlareStar": case "P2BitingHalberd": case "P2TailEnd": case "P2Ciclicle": case "P2SouthernCross": case "P2Comet":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, false);
                yield break;
            case "P2IcyVoidzone":
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EA2A5u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, Un4IcyShape, z.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P2SouthernCrossVoidzone":
                foreach (var z in Actors.Values)
                    if (!z.Destroyed && z.Actor.Oid == 0x1EA2A6u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, Un4SouthernCrossShape, z.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P2SoarFlamingHalberdVoidzone":
                foreach (var z in Actors.Values.OrderBy(a => a.BirthOrder))
                    if (!z.Destroyed && z.Actor.Oid == 0x1EA2A4u && z.Actor.EventState != 7)
                        yield return new(EwExMakeCast(rule, z, Un4HalberdVoidzoneShape, z.Actor.Position with { Y = 0f }, 0f, default), false);
                yield break;
            case "P2SoarTwinSpirit":
                foreach (var t in un4TwinSpirits)
                    yield return new(EwExMakeCast(rule, t.Caster, Un4TwinSpiritShape, t.Origin, t.Rotation, t.Activation), false);
                yield break;
            case "P2DemonsClawWaveCannon":
                if (viewer != null && Un4ClawWildAoe() is { } wc && wc.Length > 0f)
                    yield return new(EwExMakeCast(rule, un4ClawWildSource!, RayRectangleTemplate.Symmetric(10f, wc.Length),
                        wc.Origin, SbExAngleFromDirection(wc.DirX, wc.DirZ), default), false, SafeColor: true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> Un4Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1MetalCutter": return EwUnCleaveHints(viewer, 0x3F66u, Un4MetalCutterShape);
            case "P2MetalCutter": return EwUnCleaveHints(viewer, 0x3F67u, Un4MetalCutterShape);
            case "P2TyrfingFire": return EwUnCleaveHints(viewer, 0x3F67u, Un4TyrfingFireShape, originAtTarget: true);
            case "P1Platforms":
                return un4ForbiddenPlatforms.Any(p => SbExConeCheck(viewer.Actor.Position, Center, 20f, p.Rotation, 45f * MathConstants.DegToRad))
                    ? [new("GTFO from aoe!", true)] : [];
            case "P1FlareStar": case "P2BitingHalberd": case "P2TailEnd": case "P2Ciclicle": case "P2SouthernCross": case "P2Comet":
                return Casts.Any(c => c.Rule == rule && c.Contains(viewer.Actor.Position))
                    ? [new("GTFO from aoe!", true)] : [];
            case "P2IcyVoidzone": case "P2SouthernCrossVoidzone": case "P2SoarFlamingHalberdVoidzone":
                return Un4Visible(viewer, rule).Any(a => a.Cast.Contains(viewer.Actor.Position))
                    ? [new("GTFO from voidzone!", true)] : [];
            case "P2SoarTwinSpirit":
                return un4TwinSpirits.Any(t => EwUnRectCheck(viewer.Actor.Position, t.Origin, t.Rotation, 50f, 0f, 5f))
                    ? [new("GTFO from aoe!", true)] : [];
            case "P2SoarFlamingHalberd":
                return EwExUniformStackSpreadHints(viewer, [], un4FlamingHalberdSpreads);
            case "P2SoarDemonicDiveCoolFlame":
                return EwExUniformStackSpreadHints(viewer, un4SoarStacks, un4SoarSpreads);
            case "P2DemonsClawKnockback":
                if (un4ClawCaster?.Actor.Cast is { } cc && cc.TargetId == viewer.Actor.Id)
                {
                    var moved = EwUnMoveAwayFromOrigin(viewer.Actor.Position, un4ClawCaster.Actor.Position, 17f);
                    if (!Arena.Contains(moved, 0))
                        return [new("About to be knocked into danger!", true)];
                }
                return [];
            case "P2DemonsClawWaveCannon":
                if (Un4ClawWildAoe() is { } wc && un4ClawWildTarget != null && !ReferenceEquals(un4ClawWildTarget, viewer))
                {
                    var inAoe = SbExRectCheck(viewer.Actor.Position, wc.Origin, wc.DirX, wc.DirZ, wc.Length, 0f, 5f);
                    if (!inAoe)
                        return [new("Stay inside charge!", true)];
                }
                return [];
            case "P2WaveCannon":
                return EwExBaitHints(viewer, un4WaveCannonSoloBaits, false, 0UL);
            case "P2BrokenSeal":
            {
                if (un4BrokenSealCasts > 0) return [];
                var slot = SbExSlot(viewer);
                if (slot < 0) return [];
                var st = un4BrokenSealStates[slot];
                var hints = new List<BozjaHint>();
                if (st.TooFar)
                    hints.Add(new("Move closer to partner!", true));
                var towerOid = st.Color == 1 ? 0x1EA2A7u : st.Color == 2 ? 0x1EA2A8u : 0u;
                if (towerOid != 0)
                {
                    var towers = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == towerOid).ToArray();
                    if (towers.Length > 0 && !towers.Any(t => SbExInCircle(viewer.Actor.Position, t.Actor.Position, 2f)))
                        hints.Add(new("Soak the tower!", true));
                }
                return hints;
            }
        }
        return [];
    }

    private IEnumerable<BozjaZone> Un4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1MetalCutter": return EwUnCleaveNavigation(viewer, rule, 0x3F66u, Un4MetalCutterShape);
            case "P2MetalCutter": return EwUnCleaveNavigation(viewer, rule, 0x3F67u, Un4MetalCutterShape);
            case "P2TyrfingFire": return EwUnCleaveNavigation(viewer, rule, 0x3F67u, Un4TyrfingFireShape, originAtTarget: true);
            case "P1Platforms":
                return un4ForbiddenPlatforms.Select((p, i) => new BozjaZone($"ewun/un4plat/{i}", rule.Component, p.Activation, Un4PlatformShape, Center, p.Rotation));
            case "P1FlareStar": case "P2BitingHalberd": case "P2TailEnd": case "P2Ciclicle": case "P2SouthernCross": case "P2Comet":
                return Casts.Where(c => c.Rule == rule)
                    .Select((c, i) => new BozjaZone($"ewun/{rule.Component}/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation));
            case "P2IcyVoidzone": case "P2SouthernCrossVoidzone": case "P2SoarFlamingHalberdVoidzone":
                return Un4Visible(viewer, rule).Select((v, i) =>
                    new BozjaZone($"ewun/{rule.Component}/{i}", rule.Component, v.Cast.Activation, v.Cast.Shape, v.Cast.Origin, 0f, Obstacle: true));
            case "P2SoarTwinSpirit":
                return un4TwinSpirits.Select((t, i) => new BozjaZone($"ewun/un4soar/{i}", rule.Component, t.Activation, Un4TwinSpiritShape, t.Origin, t.Rotation));
            case "P2SoarFlamingHalberd":
                return EwExUniformStackSpreadNavigation(viewer, rule, [], un4FlamingHalberdSpreads);
            case "P2SoarDemonicDiveCoolFlame":
                return EwExUniformStackSpreadNavigation(viewer, rule, un4SoarStacks, un4SoarSpreads);
            case "P2DemonsClawWaveCannon":
                if (Un4ClawWildAoe() is { } wc && un4ClawWildTarget != null && !ReferenceEquals(un4ClawWildTarget, viewer))
                    return [new("ewun/un4wild", rule.Component, default,
                        new EwExInvertedRectSdfTemplate(wc.Origin, wc.DirX, wc.DirZ, wc.Length, 0f, 5f), wc.Origin, 0f)];
                if (Un4ClawWildAoe() is { } wc2 && ReferenceEquals(un4ClawWildTarget, viewer))
                {
                    var closest = SbExLivingParty().Where(p => !ReferenceEquals(p.Actor, viewer))
                        .OrderBy(p => DistanceSquared(p.Actor.Actor.Position, viewer.Actor.Position))
                        .Select(p => p.Actor).FirstOrDefault();
                    if (closest != null)
                    {
                        var dx = closest.Actor.Position.X - wc2.Origin.X;
                        var dz = closest.Actor.Position.Z - wc2.Origin.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        var invLen = len > 0f ? 1f / len : 0f;
                        return [new("ewun/un4wild/self", rule.Component, default,
                            new EwExInvertedRectSdfTemplate(wc2.Origin, dx * invLen, dz * invLen, len, 0f, 2.5f), wc2.Origin, 0f)];
                    }
                }
                return [];
            case "P2WaveCannon":
                return EwExBaitNavigation(viewer, rule, un4WaveCannonSoloBaits, false);
        }
        return [];
    }

    private IEnumerable<BozjaDamage> Un4Damage(BozjaRule rule) => rule.Component switch
    {
        "P2SoarFlamingHalberd" => EwExUniformStackSpreadDamage([], un4FlamingHalberdSpreads),
        "P2SoarDemonicDiveCoolFlame" => EwExUniformStackSpreadDamage(un4SoarStacks, un4SoarSpreads),
        "P2DemonsClawWaveCannon" when Un4ClawWildAoe() is { } wc =>
            [new(EwUnClawWildMask(wc), default, "None")],
        "P2WaveCannon" => EwExBaitDamage(un4WaveCannonSoloBaits, true, "Raidwide"),
        _ => [],
    };

    private ulong EwUnClawWildMask((Vector3 Origin, float DirX, float DirZ, float Length) wc)
    {
        ulong mask = 0;
        foreach (var (slot, p) in SbExLivingParty(true))
            if (SbExRectCheck(p.Actor.Position, wc.Origin, wc.DirX, wc.DirZ, wc.Length, 0f, 5f))
                mask |= 1UL << slot;
        return mask;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> Un4Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "P2DemonsClawKnockback" || un4ClawCaster?.Actor.Cast is not { } cc || cc.TargetId != viewer.Actor.Id)
            return [];
        var from = viewer.Actor.Position with { Y = 0f };
        var to = EwUnMoveAwayFromOrigin(from, un4ClawCaster.Actor.Position with { Y = 0f }, 17f);
        return to != from ? [(from, to)] : [];
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Un4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P1MetalCutter":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x3F66u))
                    yield return (EwExMakeCast(rule, origin, Un4MetalCutterShape, SbExQuantized(origin.Actor.Position), angle, default), false);
                yield break;
            case "P2MetalCutter":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x3F67u))
                    yield return (EwExMakeCast(rule, origin, Un4MetalCutterShape, SbExQuantized(origin.Actor.Position), angle, default), false);
                yield break;
            case "P2TyrfingFire":
                foreach (var (origin, _, angle) in EwUnCleaveOrigins(0x3F67u, originAtTarget: true))
                    yield return (EwExMakeCast(rule, origin, Un4TyrfingFireShape, SbExQuantized(origin.Actor.Position), angle, default), false);
                yield break;
            case "P2SoarFlamingHalberd":
                foreach (var a in EwExUniformStackSpreadOutlines(viewer, rule, [], un4FlamingHalberdSpreads))
                    yield return a;
                yield break;
            case "P2SoarDemonicDiveCoolFlame":
                foreach (var a in EwExUniformStackSpreadOutlines(viewer, rule, un4SoarStacks, un4SoarSpreads))
                    yield return a;
                yield break;
            case "P2WaveCannon":
                foreach (var a in EwExBaitOutlines(viewer, rule, un4WaveCannonSoloBaits, false))
                    yield return a;
                yield break;
            case "P2BrokenSeal":
            {
                if (un4BrokenSealCasts > 0 || Primary == null) yield break;
                var slot = SbExSlot(viewer);
                var col = slot is >= 0 and < 64 ? un4BrokenSealStates[slot].Color : 0;
                foreach (var t in Actors.Values)
                    if (!t.Destroyed && t.Actor.Oid == 0x1EA2A7u)
                        yield return (EwExMakeCast(rule, Primary, new CircleTemplate(2f), t.Actor.Position with { Y = 0f }, 0f, default), col == 1);
                foreach (var t in Actors.Values)
                    if (!t.Destroyed && t.Actor.Oid == 0x1EA2A8u)
                        yield return (EwExMakeCast(rule, Primary, new CircleTemplate(2f), t.Actor.Position with { Y = 0f }, 0f, default), col == 2);
                yield break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Un4ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "P2BrokenSeal" || un4BrokenSealCasts > 0)
            yield break;
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) yield break;
        var st = un4BrokenSealStates[slot];
        if (st.Color == 0 || st.Partner < 0) yield break;
        var partner = Party.FirstOrDefault(p => p.Slot == st.Partner) is { } pm ? Actors.GetValueOrDefault(pm.EntityId) : null;
        if (partner != null)
            yield return (viewer.Actor.Position with { Y = 0f }, partner.Actor.Position with { Y = 0f }, !st.TooFar);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Un4ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "P2WaveCannon":
                return EwExBaitImportantPlayers(un4WaveCannonSoloBaits);
            case "P2SoarFlamingHalberd":
                return un4FlamingHalberdSpreads.Where(s => !s.Target.Destroyed && !ReferenceEquals(s.Target, viewer)).Select(s => (s.Target, true, (bool?)null));
            case "P2SoarDemonicDiveCoolFlame":
            {
                var list = new List<(BozjaActor, bool, bool?)>();
                foreach (var s in un4SoarStacks)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer))
                        list.Add((s.Target, false, true));
                foreach (var s in un4SoarSpreads)
                    if (!s.Target.Destroyed && !ReferenceEquals(s.Target, viewer))
                        list.Add((s.Target, true, null));
                return list;
            }
            case "P2BrokenSeal":
            {
                var slot = SbExSlot(viewer);
                if (slot is < 0 or >= 64 || un4BrokenSealStates[slot].Color == 0) return [];
                var pSlot = un4BrokenSealStates[slot].Partner;
                return SbExLivingParty(false).Where(p => p.Slot == pSlot && !ReferenceEquals(p.Actor, viewer)).Select(p => (p.Actor, false, (bool?)null));
            }
        }
        return [];
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Un4DrawEnemies()
    {
        if (Primary != null && !Primary.Destroyed)
            yield return (Primary, false, true);
        if (un4BossP2 != null && !un4BossP2.Destroyed)
            yield return (un4BossP2, false, true);
        var addOids = (EwExHas("P2ExecratedWill"), EwExHas("P2ExecratedWit"), EwExHas("P2ExecratedWile"), EwExHas("P2ExecratedThew"));
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed || a.Actor.Dead || !a.Actor.Targetable) continue;
            if ((addOids.Item1 && a.Actor.Oid == 0x3F69u)
                || (addOids.Item2 && a.Actor.Oid == 0x3F6Au)
                || (addOids.Item3 && a.Actor.Oid == 0x3F6Bu)
                || (addOids.Item4 && a.Actor.Oid == 0x3F6Cu))
                yield return (a, false, true);
        }
    }
}
