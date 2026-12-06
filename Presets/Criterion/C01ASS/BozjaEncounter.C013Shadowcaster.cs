using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private BozjaCast? shadowBorder;
    internal static readonly GeometryTemplate ShadowCleaveShape = new FanTemplate(40f, 2f * 30f * (MathF.PI / 180f));
    private static readonly GeometryTemplate ShadowFlameLineShape = RayRectangleTemplate.Symmetric(8f, 65f);

    // FiresteelFracture (Cleave)
    private bool shadowFractureActive;

    // PortalsBurn / PortalsMirror
    private readonly List<BozjaActor> shadowPortalBallActors = [];
    private readonly List<BozjaActor> shadowPortalMirrorActors = [];
    private readonly List<BozjaCast> shadowPortalsBurnAoes = [];
    private readonly List<BozjaCast> shadowPortalsMirrorAoes = [];

    // FiresteelStrike
    private readonly List<BozjaActor> shadowStrikeSpreads = [];
    private readonly List<BozjaActor> shadowStrikeJumpTargets = [];
    private readonly List<BozjaActor> shadowStrikeInterceptors = [];
    private int shadowStrikeNumJumps, shadowStrikeNumCleaves;

    // BlazingBenifice
    private readonly List<BozjaCast> shadowBenificeAoes = [];

    // CrypticFlames
    private readonly int[] shadowCrypticPlayerOrder = new int[4];
    private readonly List<(BozjaActor Laser, int Order)> shadowCrypticLasers = [];
    private int shadowCrypticNumBroken;
    private bool shadowCrypticReadyToBreak;

    // CastShadow
    private readonly List<BozjaCast> shadowCastShadowAoes = [];
    private int shadowCastShadowCount;

    // InfernWave
    private readonly List<(BozjaActor Source, DateTime Activation, List<(BozjaActor Target, float Dir)> Baits)> shadowWave1Beacons = [];
    private readonly List<(BozjaActor Source, DateTime Activation, List<(BozjaActor Target, float Dir)> Baits)> shadowWave2Beacons = [];
    private bool shadowWave1ShowHints;

    // PortalsWave
    private readonly List<(Vector3 N, Vector3 S)> shadowWavePortals = [];
    private readonly int[] shadowWavePlayerPortals = new int[64];
    private bool shadowWavePortalsDone;

    internal int ShadowStrikeNumJumps => shadowStrikeNumJumps;
    internal int ShadowStrikeNumCleaves => shadowStrikeNumCleaves;
    internal bool ShadowCrypticReadyToBreak => shadowCrypticReadyToBreak;
    internal bool ShadowPortalsWaveDone => shadowWavePortalsDone;
    internal void SetShadowWave1Hints(bool show) => shadowWave1ShowHints = show;

    private void ResetC013ShadowcasterState()
    {
        shadowBorder = null;
        shadowFractureActive = false;
        shadowPortalBallActors.Clear();
        shadowPortalMirrorActors.Clear();
        shadowPortalsBurnAoes.Clear();
        shadowPortalsMirrorAoes.Clear();
        shadowStrikeSpreads.Clear();
        shadowStrikeJumpTargets.Clear();
        shadowStrikeInterceptors.Clear();
        shadowStrikeNumJumps = shadowStrikeNumCleaves = 0;
        shadowBenificeAoes.Clear();
        Array.Clear(shadowCrypticPlayerOrder);
        shadowCrypticLasers.Clear();
        shadowCrypticNumBroken = 0;
        shadowCrypticReadyToBreak = false;
        shadowCastShadowAoes.Clear();
        shadowCastShadowCount = 0;
        shadowWave1Beacons.Clear();
        shadowWave2Beacons.Clear();
        shadowWave1ShowHints = false;
        shadowWavePortals.Clear();
        Array.Clear(shadowWavePlayerPortals);
        shadowWavePortalsDone = false;
    }

    private void OnEnterShadowcasterRule(string component)
    {
        switch (component)
        {
            case "FiresteelFracture": shadowFractureActive = true; break;
            case "PortalsBurn":
                shadowPortalBallActors.Clear();
                shadowPortalsBurnAoes.Clear();
                c01AssCounts.Remove(component);
                break;
            case "PortalsMirror":
                shadowPortalMirrorActors.Clear();
                shadowPortalsMirrorAoes.Clear();
                c01AssCounts.Remove(component);
                break;
            case "FiresteelStrike":
                shadowStrikeSpreads.Clear();
                shadowStrikeJumpTargets.Clear();
                shadowStrikeInterceptors.Clear();
                shadowStrikeNumJumps = shadowStrikeNumCleaves = 0;
                foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
                    if (Actors.TryGetValue(p.EntityId, out var m))
                        shadowStrikeSpreads.Add(m);
                break;
            case "BlazingBenifice":
                shadowBenificeAoes.Clear();
                c01AssCounts.Remove(component);
                break;
            case "CrypticFlames":
                Array.Clear(shadowCrypticPlayerOrder);
                shadowCrypticLasers.Clear();
                shadowCrypticNumBroken = 0;
                shadowCrypticReadyToBreak = false;
                break;
            case "CastShadow":
                shadowCastShadowAoes.Clear();
                shadowCastShadowCount = 0;
                c01AssCounts.Remove(component);
                break;
            case "InfernWave1":
                shadowWave1Beacons.Clear();
                shadowWave1ShowHints = false;
                c01AssCounts.Remove(component);
                break;
            case "InfernWave2":
                shadowWave2Beacons.Clear();
                c01AssCounts.Remove(component);
                break;
            case "PortalsWave":
                shadowWavePortals.Clear();
                Array.Clear(shadowWavePlayerPortals);
                shadowWavePortalsDone = false;
                break;
        }
    }

    private void OnExitShadowcasterRule(string component)
    {
        switch (component)
        {
            case "FiresteelFracture": shadowFractureActive = false; break;
            case "PortalsBurn":
                shadowPortalBallActors.Clear();
                shadowPortalsBurnAoes.Clear();
                break;
            case "PortalsMirror":
                shadowPortalMirrorActors.Clear();
                shadowPortalsMirrorAoes.Clear();
                break;
            case "FiresteelStrike":
                shadowStrikeSpreads.Clear();
                shadowStrikeJumpTargets.Clear();
                shadowStrikeInterceptors.Clear();
                break;
            case "BlazingBenifice": shadowBenificeAoes.Clear(); break;
            case "CrypticFlames":
                Array.Clear(shadowCrypticPlayerOrder);
                shadowCrypticLasers.Clear();
                break;
            case "CastShadow": shadowCastShadowAoes.Clear(); break;
            case "InfernWave1": shadowWave1Beacons.Clear(); break;
            case "InfernWave2": shadowWave2Beacons.Clear(); break;
            case "PortalsWave": shadowWavePortals.Clear(); break;
        }
    }

    private void C013ShadowcasterCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        var ballOid = IsC01AssSavage ? 0x39E4u : 0x39B0u;
        var fontOid = IsC01AssSavage ? 0x39E5u : 0x39B2u;
        if ((singleRule == null || C01AssCanonical(singleRule.Component) == "PortalsBurn") && C01AssHas("PortalsBurn") && actor.Actor.Oid == ballOid)
            shadowPortalBallActors.Add(actor);
        if ((singleRule == null || C01AssCanonical(singleRule.Component) == "PortalsMirror") && C01AssHas("PortalsMirror") && actor.Actor.Oid == fontOid)
            shadowPortalMirrorActors.Add(actor);
        if ((singleRule == null || C01AssCanonical(singleRule.Component) == "BlazingBenifice") && C01AssHas("BlazingBenifice") && actor.Actor.Oid == fontOid)
        {
            var rule = C01AssRule("BlazingBenifice");
            shadowBenificeAoes.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                actor.Actor.Rotation, Now.AddSeconds(21.7d)));
        }
    }

    private void C013ShadowcasterDestroyed(BozjaActor actor)
    {
        shadowPortalBallActors.Remove(actor);
        shadowPortalMirrorActors.Remove(actor);
    }

    private void C013ShadowcasterStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "CrypticFlames") && C01AssHas("CrypticFlames"))
        {
            if (gain)
            {
                switch (status.Id)
                {
                    case 3268u: SetShadowCrypticOrder(actor, 1); break;
                    case 3269u: SetShadowCrypticOrder(actor, 2); break;
                    case 3270u: SetShadowCrypticOrder(actor, 3); break;
                    case 3271u: SetShadowCrypticOrder(actor, 4); break;
                    case 3272u:
                    case 3273u:
                    case 3274u:
                    case 3275u:
                        shadowCrypticReadyToBreak = true;
                        break;
                    case 2397u:
                    {
                        var order = status.Param switch
                        {
                            0x1C1 => -1,
                            0x1C2 or 0x1C6 => 1,
                            0x1C3 or 0x1C7 => 2,
                            0x1C4 or 0x1C8 => 3,
                            0x1C5 or 0x1C9 => 4,
                            _ => 0,
                        };
                        if (order != 0)
                            shadowCrypticLasers.Add((actor, order));
                        break;
                    }
                }
            }
            else if (status.Id == 2397u)
            {
                shadowCrypticNumBroken += shadowCrypticLasers.RemoveAll(l => ReferenceEquals(l.Laser, actor));
            }
        }
        if ((singleRule == null || singleRule.Component == "PortalsWave") && C01AssHas("PortalsWave")
            && gain && status.Id == 2970u && ViewerSlot(actor) is >= 0 and < 64 and var pSlot)
        {
            shadowWavePlayerPortals[pSlot] = status.Param switch
            {
                0x1CD or 0x1CE => -1,
                0x1D2 or 0x1D3 => 1,
                _ => 0,
            };
        }
    }

    private void SetShadowCrypticOrder(BozjaActor player, int order)
    {
        var slot = ViewerSlot(player);
        if (slot >= 0 && slot < shadowCrypticPlayerOrder.Length)
            shadowCrypticPlayerOrder[slot] = order;
    }

    private int ShadowCurrentBreakOrder => shadowCrypticNumBroken switch
    {
        < 4 => shadowCrypticNumBroken + 1,
        < 8 => shadowCrypticNumBroken - 4 + 1,
        _ => 0,
    };

    private static Vector3? ShadowPortalDestForEAnim(BozjaActor actor, uint state)
    {
        if (actor.Actor.Oid != 0x1EB761u)
            return null;
        var rotOffset = state switch
        {
            0x00400080u => -90f,
            0x01000200u => 90f,
            _ => 0f,
        };
        if (rotOffset == 0f)
            return null;
        var angle = actor.Actor.Rotation + rotOffset * (MathF.PI / 180f);
        var (s, c) = MathF.SinCos(angle);
        return new(actor.Actor.Position.X + 10f * s, 0f, actor.Actor.Position.Z + 10f * c);
    }

    private void C013ShadowcasterAnimation(BozjaActor actor, uint state)
    {
        if (C01AssHas("PortalsBurn"))
        {
            var dest = ShadowPortalDestForEAnim(actor, state);
            if (dest != null)
            {
                var moved = shadowPortalBallActors.FirstOrDefault(a => DistanceSquared(a.Actor.Position, actor.Actor.Position) <= 1f);
                if (moved != null)
                    shadowPortalsBurnAoes.Add(new(++serial, C01AssRule("PortalsBurn"), moved, dest.Value,
                        moved.Actor.Rotation, Now.AddSeconds(11.6d)));
            }
        }
        if (C01AssHas("PortalsMirror"))
        {
            var dest = ShadowPortalDestForEAnim(actor, state);
            if (dest != null)
            {
                var moved = shadowPortalMirrorActors.FirstOrDefault(a => DistanceSquared(a.Actor.Position, actor.Actor.Position) <= 1f);
                if (moved != null)
                    shadowPortalsMirrorAoes.Add(new(++serial, C01AssRule("PortalsMirror"), moved, dest.Value,
                        moved.Actor.Rotation, Now.AddSeconds(11.7d)));
            }
        }
        if (C01AssHas("PortalsWave") && actor.Actor.Oid == 0x1EB761u)
        {
            if (state == 0x00100020u)
            {
                shadowWavePortalsDone = true;
                return;
            }
            var dest = ShadowPortalDestForEAnim(actor, state);
            if (dest != null && Arena.Contains(dest.Value, 0f))
            {
                var n = actor.Actor.Position with { Y = 0 };
                var s = dest.Value;
                if (n.Z > s.Z) (n, s) = (s, n);
                shadowWavePortals.Add((n, s));
            }
        }
    }

    private bool StartC013Shadowcaster(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (C01AssCanonical(rule.Component))
        {
            case "ArenaChange":
                if (c01AssSampleRadius > 20f)
                    shadowBorder = new(++serial, rule, actor, Center, 0f, Activation(actor, 0.8d))
                    { ShapeOverride = new ZelessBorderTemplate(Center) };
                return true;
            case "FiresteelFracture":
                return true;
            case "CastShadow":
                shadowCastShadowAoes.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(cast.Location),
                    cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                if (shadowCastShadowAoes.Count == 12)
                {
                    var sorted = shadowCastShadowAoes.ToArray();
                    SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
                    shadowCastShadowAoes.Clear();
                    shadowCastShadowAoes.AddRange(sorted);
                }
                return true;
            default:
                return false;
        }
    }

    private bool FinishC013Shadowcaster(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "ArenaChange":
                return true;
            case "FiresteelFracture":
                if (rule.Actions.Contains(spell.ActionId))
                    c01AssCounts["FiresteelFracture"] = c01AssCounts.GetValueOrDefault("FiresteelFracture", 0) + 1;
                return true;
            case "CastShadow":
                if (shadowCastShadowAoes.Count != 0 && rule.Actions.Contains(spell.ActionId))
                {
                    ++shadowCastShadowCount;
                    c01AssCounts["CastShadow"] = shadowCastShadowCount;
                }
                return true;
            default:
                return false;
        }
    }

    private void C013ShadowcasterEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C01AssHas("PortalsBurn") && action is 29840u or 30395u)
            c01AssCounts["PortalsBurn"] = c01AssCounts.GetValueOrDefault("PortalsBurn", 0) + 1;
        if (C01AssHas("PortalsMirror") && action is 29862u or 30401u)
            c01AssCounts["PortalsMirror"] = c01AssCounts.GetValueOrDefault("PortalsMirror", 0) + 1;
        if (C01AssHas("BlazingBenifice") && action is 29862u or 30401u)
        {
            if (shadowBenificeAoes.Count != 0)
                shadowBenificeAoes.RemoveAt(0);
            c01AssCounts["BlazingBenifice"] = c01AssCounts.GetValueOrDefault("BlazingBenifice", 0) + 1;
        }
        if (C01AssHas("FiresteelStrike"))
        {
            var t0 = targets is { Length: > 0 } ? targets[0] : 0ul;
            if (action is 29873u or 29874u or 30406u or 30407u)
            {
                if (t0 != 0 && Actors.TryGetValue(t0, out var target))
                {
                    shadowStrikeJumpTargets.Add(target);
                    shadowStrikeSpreads.RemoveAll(s => ReferenceEquals(s, target));
                }
                if (++shadowStrikeNumJumps == 2)
                {
                    shadowStrikeInterceptors.AddRange(shadowStrikeSpreads.Where(a => !a.Actor.Dead));
                    shadowStrikeSpreads.Clear();
                }
            }
            else if (action is 29876u or 29877u or 30408u or 30409u)
            {
                if (t0 != 0)
                    shadowStrikeInterceptors.RemoveAll(a => a.Actor.Id == t0);
                ++shadowStrikeNumCleaves;
            }
        }
        if (action is 29883u or 30413u)
        {
            void ConsumeBeacon(string comp, List<(BozjaActor Source, DateTime Activation, List<(BozjaActor Target, float Dir)> Baits)> list)
            {
                if (!C01AssHas(comp)) return;
                for (var i = 0; i < list.Count; ++i)
                {
                    if (DistanceSquared(list[i].Source.Actor.Position, caster.Actor.Position) <= 1f)
                    {
                        list[i] = (list[i].Source, default, list[i].Baits);
                        break;
                    }
                }
                c01AssCounts[comp] = c01AssCounts.GetValueOrDefault(comp, 0) + 1;
            }
            ConsumeBeacon("InfernWave1", shadowWave1Beacons);
            ConsumeBeacon("InfernWave2", shadowWave2Beacons);
        }
    }

    private void UpdateC013Shadowcaster()
    {
        void UpdateWave(string comp, List<(BozjaActor Source, DateTime Activation, List<(BozjaActor Target, float Dir)> Baits)> list,
            bool showHints, int maxActive)
        {
            if (!C01AssHas(comp)) return;
            var beaconOid = IsC01AssSavage ? 0x39E3u : 0x39AEu;
            foreach (var s in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == beaconOid && a.Actor.AnimationState1 == 1)
                .OrderBy(a => a.BirthOrder))
            {
                if (!list.Any(b => ReferenceEquals(b.Source, s)))
                    list.Add((s, Now.AddSeconds(17.1d), []));
            }
            if (showHints)
            {
                var party = Party.Where(p => p.Slot is >= 0 and < 64)
                    .Select(p => Actors.GetValueOrDefault(p.EntityId))
                    .Where(a => a is { Actor.Dead: false } && a.Actor.Targetable)
                    .Cast<BozjaActor>()
                    .ToArray();
                foreach (var b in list.Where(x => x.Activation != default).Take(maxActive))
                {
                    b.Baits.Clear();
                    foreach (var t in party.OrderBy(p => DistanceSquared(p.Actor.Position, b.Source.Actor.Position)).Take(2))
                    {
                        var dx = t.Actor.Position.X - b.Source.Actor.Position.X;
                        var dz = t.Actor.Position.Z - b.Source.Actor.Position.Z;
                        b.Baits.Add((t, MathF.Atan2(dx, dz)));
                    }
                }
            }
        }
        UpdateWave("InfernWave1", shadowWave1Beacons, shadowWave1ShowHints, 2);
        UpdateWave("InfernWave2", shadowWave2Beacons, true, 1);
    }

    private (BozjaActor Target, float Angle)? ShadowFractureTargetAngle()
    {
        if (!shadowFractureActive || Primary is not { Destroyed: false, Actor.Dead: false } p || !p.Actor.Targetable)
            return null;
        var tgt = Actors.GetValueOrDefault(p.Actor.TargetId);
        if (tgt == null) return null;
        var dx = tgt.Actor.Position.X - p.Actor.Position.X;
        var dz = tgt.Actor.Position.Z - p.Actor.Position.Z;
        return (tgt, MathF.Atan2(dx, dz));
    }

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, bool Safe)> ShadowcasterCustomBackground(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssShadowcaster || !Active)
            yield break;
        var key = C01AssCanonical(rule.Component);
        if (key == "FiresteelStrike" && shadowStrikeNumJumps >= 2 && shadowStrikeNumCleaves < shadowStrikeJumpTargets.Count && Primary != null)
        {
            var tgt = shadowStrikeJumpTargets[shadowStrikeNumCleaves];
            var dx = tgt.Actor.Position.X - Primary.Actor.Position.X;
            var dz = tgt.Actor.Position.Z - Primary.Actor.Position.Z;
            var safe = ReferenceEquals(tgt, viewer) || shadowStrikeInterceptors.Contains(viewer);
            yield return (ShadowFlameLineShape, Primary.Actor.Position, MathF.Atan2(dx, dz), safe);
        }
        else if (key == "InfernWave1" && shadowWave1ShowHints)
        {
            foreach (var b in shadowWave1Beacons.Where(x => x.Activation != default).Take(2))
                foreach (var (_, dir) in b.Baits)
                    yield return (new FanTemplate(60f, MathF.PI * 0.5f), b.Source.Actor.Position, dir, false);
        }
        else if (key == "InfernWave2")
        {
            foreach (var b in shadowWave2Beacons.Where(x => x.Activation != default).Take(1))
                foreach (var (_, dir) in b.Baits)
                    yield return (new FanTemplate(60f, MathF.PI * 0.5f), b.Source.Actor.Position, dir, false);
        }
    }

    internal IEnumerable<(BozjaActor Actor, float Radius, bool Safe, bool Outline)> ShadowcasterForegroundCircles(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssShadowcaster || !Active)
            yield break;
        var key = C01AssCanonical(rule.Component);
        if (key == "FiresteelFracture" && ShadowFractureTargetAngle() is var (_, angle))
        {
            // Handled via outline preview in BozjaScript
            yield break;
        }
        if (key == "InfernWave1")
        {
            foreach (var b in shadowWave1Beacons.Where(x => x.Activation != default).Take(2))
                yield return (b.Source, b.Source.Actor.HitboxRadius, false, false);
        }
        else if (key == "InfernWave2")
        {
            foreach (var b in shadowWave2Beacons.Where(x => x.Activation != default).Take(1))
                yield return (b.Source, b.Source.Actor.HitboxRadius, false, false);
        }
    }

    internal IEnumerable<(Vector3 Origin, float Rotation)> ShadowcasterFractureOutline(BozjaRule rule)
    {
        if (IsC01AssShadowcaster && Active && C01AssCanonical(rule.Component) == "FiresteelFracture"
            && ShadowFractureTargetAngle() != null && Primary != null)
            yield return (DungeonEncounter.QuantizedDungeonPosition(Primary.Actor.Position), ShadowFractureTargetAngle()!.Value.Angle);
    }

    internal IEnumerable<(Vector3 Origin, float Radius)> ShadowcasterPortalWaveOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = ViewerSlot(viewer);
        if (!IsC01AssShadowcaster || !Active || rule.Component != "PortalsWave" || slot is < 0 or >= 64)
            yield break;
        var dir = shadowWavePlayerPortals[slot];
        if (dir == 0) yield break;
        foreach (var (n, s) in shadowWavePortals)
            yield return (dir > 0 ? s : n, 1f);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, int ColorKind)> ShadowcasterCrypticLines(BozjaActor viewer, BozjaRule rule)
    {
        var pSlot = ViewerSlot(viewer);
        if (!IsC01AssShadowcaster || !Active || rule.Component != "CrypticFlames"
            || shadowCrypticLasers.Count == 0 || pSlot is < 0 or >= 4)
            yield break;
        var myOrder = shadowCrypticPlayerOrder[pSlot];
        var curOrder = ShadowCurrentBreakOrder;
        foreach (var (laser, order) in shadowCrypticLasers)
        {
            var (sx, sz) = MathF.SinCos(laser.Actor.Rotation);
            var dot = sx * (Center.X - laser.Actor.Position.X) + sz * (Center.Z - laser.Actor.Position.Z);
            var ext = 2f * dot;
            var to = new Vector3(laser.Actor.Position.X + sx * ext, 0f, laser.Actor.Position.Z + sz * ext);
            var colorKind = order != myOrder ? 0 : order == curOrder ? 1 : 2;
            yield return (laser.Actor.Position, to, colorKind);
        }
    }

    private IEnumerable<BozjaAoe> C013ShadowcasterVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "ArenaChange" when shadowBorder != null:
                yield return new(shadowBorder, false, true);
                break;
            case "PortalsBurn":
                foreach (var aoe in shadowPortalsBurnAoes)
                    yield return new(aoe, false);
                break;
            case "PortalsMirror":
                foreach (var aoe in shadowPortalsMirrorAoes)
                    yield return new(aoe, false);
                break;
            case "BlazingBenifice":
            {
                if (shadowBenificeAoes.Count == 0) yield break;
                var start = Now.AddSeconds(-5d);
                var deadline = shadowBenificeAoes[0].Activation.AddSeconds(1d);
                foreach (var aoe in shadowBenificeAoes)
                {
                    if (aoe.Activation < start || aoe.Activation >= deadline) break;
                    yield return new(aoe, false);
                }
                break;
            }
            case "CastShadow":
            {
                var count = shadowCastShadowAoes.Count;
                if (count == 0) yield break;
                var max = count > 6 ? 6 : count;
                for (var i = shadowCastShadowCount; i < count && i < shadowCastShadowCount + max; ++i)
                    yield return new(shadowCastShadowAoes[i], false);
                break;
            }
        }
    }

    private IEnumerable<BozjaHint> C013ShadowcasterHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "FiresteelFracture" when ShadowFractureTargetAngle() is { } pair && Primary != null
                && !ReferenceEquals(pair.Target, viewer):
            {
                var qViewer = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
                if (MathF.Sqrt(DistanceSquared(qViewer, Primary.Actor.Position)) <= 40f)
                {
                    var (sx, sz) = MathF.SinCos(pair.Angle);
                    var dx = qViewer.X - Primary.Actor.Position.X;
                    var dz = qViewer.Z - Primary.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len == 0f || (dx * sx + dz * sz) / len >= MathF.Cos(30f * (MathF.PI / 180f)))
                        yield return new("GTFO from cleave!");
                }
                break;
            }
            case "FiresteelStrike":
                if (shadowStrikeNumJumps < 2)
                {
                    var casts = shadowStrikeSpreads.Where(a => !a.Actor.Dead)
                        .Select(a => new BozjaCast(-500200 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                        .ToArray();
                    foreach (var h in UniformSpreadHints(viewer, casts, 10f))
                        yield return h;
                }
                else if (shadowStrikeNumCleaves < shadowStrikeJumpTargets.Count && Primary != null)
                {
                    var tgt = shadowStrikeJumpTargets[shadowStrikeNumCleaves];
                    var intercepted = ShadowStrikeTargetIntercepted(tgt);
                    if (ReferenceEquals(tgt, viewer))
                        yield return new("Hide behind someone!", !intercepted);
                    else if (shadowStrikeInterceptors.Contains(viewer))
                        yield return new("Intercept next cleave!", !intercepted);
                }
                break;
            case "CrypticFlames" when ViewerSlot(viewer) is >= 0 and < 4 and var pSlot:
            {
                var order = shadowCrypticPlayerOrder[pSlot];
                if (order != 0)
                    yield return new($"Break order: {order}", order == ShadowCurrentBreakOrder);
                break;
            }
            case "InfernWave1" when shadowWave1ShowHints:
                foreach (var h in ShadowWaveHints(viewer, shadowWave1Beacons, 2))
                    yield return h;
                break;
            case "InfernWave2":
                foreach (var h in ShadowWaveHints(viewer, shadowWave2Beacons, 1))
                    yield return h;
                break;
        }
    }

    private bool ShadowStrikeTargetIntercepted(BozjaActor target)
    {
        if (Primary == null) return true;
        var dx = target.Actor.Position.X - Primary.Actor.Position.X;
        var dz = target.Actor.Position.Z - Primary.Actor.Position.Z;
        var distSq = dx * dx + dz * dz;
        var angle = MathF.Atan2(dx, dz);
        return shadowStrikeInterceptors.Any(a =>
            PointInFrontRect(a.Actor.Position, Primary.Actor.Position, angle, 65f, 4f)
            && DistanceSquared(a.Actor.Position, Primary.Actor.Position) < distSq);
    }

    private IEnumerable<BozjaHint> ShadowWaveHints(BozjaActor viewer,
        List<(BozjaActor Source, DateTime Activation, List<(BozjaActor Target, float Dir)> Baits)> beacons, int maxActive)
    {
        bool clipping = false, clipped = false;
        var numBaits = 0;
        var cosHalf = MathF.Cos(45f * (MathF.PI / 180f));
        bool InBeaconCone(Vector3 pos, Vector3 origin, float dir)
        {
            var dx = pos.X - origin.X;
            var dz = pos.Z - origin.Z;
            var distSq = dx * dx + dz * dz;
            if (distSq > 3600f) return false;
            if (distSq == 0f) return true;
            var (s, c) = MathF.SinCos(dir);
            return (dx * s + dz * c) / MathF.Sqrt(distSq) >= cosHalf;
        }
        var party = C01AssLivingParty().Where(a => a.Actor.Targetable).ToArray();
        foreach (var b in beacons.Where(x => x.Activation != default).Take(maxActive))
        {
            foreach (var (t, dir) in b.Baits)
            {
                if (ReferenceEquals(t, viewer))
                {
                    ++numBaits;
                    clipping |= party.Any(p => !ReferenceEquals(p, viewer) && InBeaconCone(p.Actor.Position, b.Source.Actor.Position, dir));
                }
                else
                {
                    clipped |= InBeaconCone(viewer.Actor.Position, b.Source.Actor.Position, dir);
                }
            }
        }
        if (numBaits > 1) yield return new("Baiting mulitple cones!");
        if (clipping) yield return new("GTFO from raid!");
        if (clipped) yield return new("GTFO from other bait!");
    }

    private IEnumerable<BozjaZone> C013ShadowcasterNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "ArenaChange":
            case "PortalsBurn":
            case "PortalsMirror":
            case "BlazingBenifice":
            case "CastShadow":
                foreach (var aoe in C013ShadowcasterVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c01ass/shadow/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "FiresteelFracture" when ShadowFractureTargetAngle() is { } pair && Primary != null:
            {
                var qOrigin = DungeonEncounter.QuantizedDungeonPosition(Primary.Actor.Position);
                if (!ReferenceEquals(pair.Target, viewer))
                {
                    yield return new("c01ass/shadow/fracture", rule.Component, default,
                        ShadowCleaveShape, qOrigin, pair.Angle);
                }
                else
                {
                    foreach (var m in C01AssLivingParty())
                    {
                        if (ReferenceEquals(m, viewer)) continue;
                        var dx = m.Actor.Position.X - Primary.Actor.Position.X;
                        var dz = m.Actor.Position.Z - Primary.Actor.Position.Z;
                        yield return new($"c01ass/shadow/fracture/tgt/{m.BirthOrder}", rule.Component, default,
                            new FanTemplate(100f, 2f * 30f * (MathF.PI / 180f)), qOrigin, MathF.Atan2(dx, dz));
                    }
                }
                break;
            }
            case "FiresteelStrike" when shadowStrikeNumJumps < 2:
            {
                var casts = shadowStrikeSpreads.Where(a => !a.Actor.Dead)
                    .Select(a => new BozjaCast(-500200 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                    .ToArray();
                foreach (var z in UniformSpreadNavigation(viewer, "c01ass/shadow/strike", rule, casts, 10f))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C013ShadowcasterDamage(BozjaRule rule)
    {
        if (rule.Component == "FiresteelStrike" && shadowStrikeNumJumps < 2 && shadowStrikeSpreads.Any(a => !a.Actor.Dead))
        {
            var mask = PartyMask(a => shadowStrikeSpreads.Contains(a));
            if (mask != 0) yield return new(mask, default, "Raidwide");
        }
    }
}
