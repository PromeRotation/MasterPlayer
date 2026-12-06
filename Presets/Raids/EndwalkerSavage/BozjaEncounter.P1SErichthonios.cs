using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P1SFlailLeft = new FanTemplate(60f, 270f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P1SFlailRight = new FanTemplate(60f, 270f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P1SFlailInner = new CircleTemplate(12f);
    private static readonly GeometryTemplate P1SFlailOuter = new DonutTemplate(12f, 60f);
    private static readonly GeometryTemplate P1SAetherInner = new FanTemplate(12f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P1SAetherOuter = new PtDonutSectorTemplate(12f, 20f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P1SDelimiterRect = new RectangleTemplate(2f, 40f);
    private static readonly GeometryTemplate P1SKbFlareCircle = new CircleTemplate(24f);
    private static readonly GeometryTemplate P1SKbHolyCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P1SShackleBlueCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate P1SShackleRedCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate P1SShackleSpotCircle = new CircleTemplate(2f);

    // P1S arena cells state
    private bool p1sCellsActive;

    // AetherExplosion
    internal BozjaActor? p1sSotActor;
    private int p1sExplodingCells; // 0=None, 1=Red, 2=Blue

    // Flails
    internal int p1sFlailsNumCasts;
    private int p1sFlailFirst;  // 0=None, 1=Left, 2=Right, 3=Inner, 4=Outer
    private int p1sFlailSecond; // 0=None, 1=Left, 2=Right, 3=Inner, 4=Outer
    private bool p1sFlailsDetectSecond;
    private bool p1sFlailsShowSecond;

    // Intemperance (0=Unknown, 1=TopToBottom, 2=BottomToTop; pattern: 0=Unknown, 1=Symm, 2=Asymm; cube: 0=None,1=R,2=B,3=P)
    internal int p1sIntempExplosions;
    private int p1sIntempState;
    private int p1sIntempPattern;
    private bool p1sIntempModified;
    private readonly byte[] p1sIntempCubes = new byte[24];
    private int[]? p1sIntempAssignment;
    private static readonly byte[] P1SPatternSymm =
    [
        1, 3, 1, 2, 1, 2, 1, 3, 1, 1, 3, 2,
        1, 3, 1, 2, 2, 2, 1, 3, 1, 1, 3, 2,
    ];
    private static readonly byte[] P1SPatternAsymm =
    [
        2, 3, 1, 1, 1, 2, 2, 3, 1, 1, 3, 1,
        2, 3, 1, 1, 2, 2, 2, 3, 1, 1, 3, 1,
    ];
    private static readonly (float X, float Z, float Rot)[] P1SDelimiterCenters =
    [
        (93f, 100f, 0f), (107f, 100f, 0f), (100f, 93f, 90f * MathConstants.DegToRad), (100f, 107f, 90f * MathConstants.DegToRad),
    ];
    private static readonly (float X, float Z)[] P1SIntempOffsets =
    [
        (-1f, -1f), (0f, -1f), (1f, -1f), (1f, 0f), (1f, 1f), (0f, 1f), (-1f, 1f), (-1f, 0f), (0f, 0f),
    ];

    // Knockback
    internal bool p1sKbDone;
    private bool p1sKbFlare;
    private BozjaActor? p1sKbTarget;
    private Vector3 p1sKbPos;

    // Shackles (slots 0..7)
    internal int p1sShacklesExpiredDebuffs;
    private bool p1sShacklesActive;
    private uint p1sBlueImminent;
    private uint p1sBlueFuture;
    private uint p1sRedImminent;
    private uint p1sRedFuture;
    private readonly uint[] p1sBlueTethers = new uint[8];
    private readonly uint[] p1sRedTethers = new uint[8];
    private readonly uint[] p1sBlueExplosions = new uint[8];
    private readonly uint[] p1sRedExplosions = new uint[8];

    internal void SetP1SCellsArena(bool circle)
    {
        p1sCellsActive = circle;
        Arena = circle ? EndwalkerSavageCatalog.P1SCircleArena : EndwalkerSavageCatalog.P1SSquareArena;
        ewSavSampleRadius = 20f;
    }

    private void ClearP1S()
    {
        p1sCellsActive = false;
        ClearP1SRule("AetherExplosion");
        ClearP1SRule("Flails");
        ClearP1SRule("Intemperance");
        ClearP1SRule("Knockback");
        ClearP1SRule("Shackles");
    }

    private void ClearP1SRule(string name)
    {
        switch (name)
        {
            case "AetherExplosion":
                p1sSotActor = null;
                p1sExplodingCells = 0;
                break;
            case "Flails":
                p1sFlailsNumCasts = 0;
                p1sFlailFirst = p1sFlailSecond = 0;
                p1sFlailsDetectSecond = p1sFlailsShowSecond = false;
                break;
            case "Intemperance":
                p1sIntempExplosions = 0;
                p1sIntempState = 0;
                p1sIntempPattern = 0;
                p1sIntempModified = false;
                Array.Clear(p1sIntempCubes);
                p1sIntempAssignment = null;
                break;
            case "Knockback":
                p1sKbDone = false;
                p1sKbFlare = false;
                p1sKbTarget = null;
                p1sKbPos = default;
                break;
            case "Shackles":
                p1sShacklesExpiredDebuffs = 0;
                p1sShacklesActive = false;
                p1sBlueImminent = p1sBlueFuture = p1sRedImminent = p1sRedFuture = 0u;
                Array.Clear(p1sBlueTethers);
                Array.Clear(p1sRedTethers);
                Array.Clear(p1sBlueExplosions);
                Array.Clear(p1sRedExplosions);
                break;
        }
    }

    private void ReplayP1SRule(BozjaRule rule)
    {
        if (rule.Component == "Flails" && Primary?.Cast != null)
        {
            (p1sFlailFirst, p1sFlailSecond) = Primary.Cast.ActionId switch
            {
                26102u => (2, 1),
                26103u => (1, 2),
                26104u or 26105u => (3, 4),
                26106u or 26107u => (4, 3),
                26114u => (2, 0),
                26115u => (1, 0),
                26116u => (3, 1),
                26117u => (3, 2),
                26118u => (4, 1),
                26119u => (4, 2),
                _ => (0, 0),
            };
            p1sFlailsDetectSecond = p1sFlailFirst != 0 && p1sFlailSecond == 0;
            p1sFlailsShowSecond = (p1sFlailFirst is 1 or 2) != (p1sFlailSecond is 1 or 2);
        }
        else if (rule.Component == "Knockback" && Primary?.Cast != null)
        {
            p1sKbFlare = Primary.Cast.ActionId == 26127u;
            p1sKbTarget = Actors.GetValueOrDefault(Primary.Cast.TargetId);
        }
    }

    private void UpdateP1S()
    {
        if (EwSavHas("AetherExplosion") && p1sSotActor != null)
            p1sExplodingCells = P1SCellFromOffset(p1sSotActor.Actor.Position - Center);

        if (EwSavHas("Flails") && p1sFlailsDetectSecond)
        {
            var hasBall = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3524u);
            var hasChakram = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3525u);
            if (hasBall || hasChakram)
            {
                p1sFlailsDetectSecond = false;
                if (!(hasBall && hasChakram))
                    p1sFlailSecond = hasBall ? 3 : 4;
            }
        }

        if (EwSavHas("Intemperance") && p1sIntempModified)
        {
            p1sIntempPattern = p1sIntempCubes.AsSpan().SequenceEqual(P1SPatternSymm) ? 1
                : p1sIntempCubes.AsSpan().SequenceEqual(P1SPatternAsymm) ? 2 : 0;
            p1sIntempModified = false;
        }

        if (EwSavHas("Knockback") && p1sKbTarget != null)
        {
            p1sKbPos = p1sKbTarget.Actor.Position;
            if (Primary?.Cast != null)
                p1sKbPos = P1SAwayFromSource(p1sKbPos, Primary.Actor.Position, 15f);
        }

        if (EwSavHas("Shackles"))
        {
            Array.Clear(p1sBlueTethers);
            Array.Clear(p1sRedTethers);
            Array.Clear(p1sBlueExplosions);
            Array.Clear(p1sRedExplosions);
            var blueDebuffs = p1sBlueImminent | p1sBlueFuture;
            var redDebuffs = p1sRedImminent | p1sRedFuture;
            p1sShacklesActive = (blueDebuffs | redDebuffs) != 0u;
            if (p1sShacklesActive)
            {
                var living = SbExLivingParty().Where(x => x.Slot is >= 0 and < 8).ToArray();
                foreach (var (iSrc, src) in living)
                {
                    if ((blueDebuffs & (1u << iSrc)) != 0u)
                    {
                        p1sBlueTethers[iSrc] |= 1u << iSrc;
                        foreach (var (iTgt, _) in living.Where(x => x.Slot != iSrc)
                            .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).Take(3))
                            p1sBlueTethers[iTgt] |= 1u << iSrc;
                    }
                    if ((redDebuffs & (1u << iSrc)) != 0u)
                    {
                        p1sRedTethers[iSrc] |= 1u << iSrc;
                        foreach (var (iTgt, _) in living.Where(x => x.Slot != iSrc)
                            .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, src.Actor.Position)).TakeLast(3))
                            p1sRedTethers[iTgt] |= 1u << iSrc;
                    }
                }
                foreach (var (i, actor) in living)
                {
                    if (p1sBlueTethers[i] != 0u)
                        foreach (var (j, other) in living)
                            if (j != i && SbExInCircle(other.Actor.Position, actor.Actor.Position, 4f))
                                p1sBlueExplosions[j] |= 1u << i;
                    if (p1sRedTethers[i] != 0u)
                        foreach (var (j, other) in living)
                            if (j != i && SbExInCircle(other.Actor.Position, actor.Actor.Position, 8f))
                                p1sRedExplosions[j] |= 1u << i;
                }
            }
        }
    }

    private static int P1SCellFromOffset(Vector3 offset)
    {
        var phi = SbExAngleFromDirection(offset.X, offset.Z) + MathF.PI;
        var coneIndex = (int)(4f * phi / MathF.PI);
        var oddCone = (coneIndex & 1) != 0;
        var outerCone = offset.X * offset.X + offset.Z * offset.Z > 12f * 12f;
        return oddCone == outerCone ? 2 : 1; // Blue : Red
    }

    private static Vector3 P1SAwayFromSource(Vector3 pos, Vector3 origin, float distance)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        return len > 0f ? new(pos.X + distance * dx / len, pos.Y, pos.Z + distance * dz / len) : pos;
    }

    private void P1SMapEffect(byte index, uint state)
    {
        if (EwSavHas("Intemperance") && index < 24)
        {
            byte cube = state switch
            {
                0x00020001u => 1,
                0x00800040u => 2,
                0x20001000u => 3,
                _ => 0,
            };
            if (cube != 0)
            {
                p1sIntempCubes[index] = cube;
                p1sIntempModified = true;
            }
        }
    }

    private void P1SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Match("AetherExplosion"))
        {
            if (gain && status.Id == 2195u)
            {
                p1sExplodingCells = status.Param switch { 0x14C => 1, 0x14D => 2, _ => 0 };
                p1sSotActor = null;
            }
            else if (status.Id == 2741u)
            {
                if (gain)
                {
                    p1sSotActor = actor;
                    p1sExplodingCells = 0;
                }
                else
                {
                    if (ReferenceEquals(p1sSotActor, actor))
                        p1sSotActor = null;
                    p1sExplodingCells = 0;
                }
            }
        }
        if (Match("Shackles"))
        {
            var slot = SbExSlot(actor);
            if (slot is < 0 or >= 8) return;
            var bit = 1u << slot;
            switch (status.Id)
            {
                case 2742u or 2885u or 2886u or 2887u or 2923u:
                    if (gain) p1sBlueFuture |= bit; else p1sBlueFuture &= ~bit;
                    break;
                case 2743u or 2888u or 2889u or 2890u or 2924u:
                    if (gain) p1sRedFuture |= bit; else p1sRedFuture &= ~bit;
                    break;
                case 2744u:
                    if (gain) p1sBlueImminent |= bit; else { p1sBlueImminent &= ~bit; ++p1sShacklesExpiredDebuffs; }
                    break;
                case 2745u:
                    if (gain) p1sRedImminent |= bit; else { p1sRedImminent &= ~bit; ++p1sShacklesExpiredDebuffs; }
                    break;
            }
        }
    }

    private bool StartP1S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "Intemperance" && ReferenceEquals(actor, Primary))
        {
            var next = spell.ActionId switch { 26143u => 2, 26144u => 1, _ => 0 };
            if (next != 0) p1sIntempState = next;
            return true;
        }
        return false;
    }

    private bool FinishP1S(BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "Flails")
        {
            switch (spell.ActionId)
            {
                case 28070u or 28071u or 28072u or 28073u:
                    ++p1sFlailsNumCasts;
                    p1sFlailFirst = 0;
                    p1sFlailsShowSecond = true;
                    break;
                case 28074u or 28075u or 28076u or 28077u:
                    ++p1sFlailsNumCasts;
                    p1sFlailSecond = 0;
                    break;
            }
            return true;
        }
        return false;
    }

    private void P1SEffect(uint action)
    {
        if (EwSavHas("Intemperance") && action == 26148u)
        {
            if (p1sIntempExplosions++ == 0 && p1sIntempPattern != 0 && p1sIntempState != 0)
            {
                var assign = new int[8];
                var mask = 0;
                foreach (var (slot, player) in SbExLivingParty(true))
                {
                    if (slot is < 0 or >= 8) continue;
                    var pos = assign[slot] = P1SIntempCellFromCoords(player.Actor.Position);
                    mask |= 1 << pos;
                }
                p1sIntempAssignment = mask == 0xFF ? assign : null;
            }
        }
        if (EwSavHas("Knockback") && action is 26130u or 26131u)
            p1sKbDone = true;
    }

    private int P1SIntempCellFromCoords(Vector3 pos)
    {
        var dx = pos.X - Center.X;
        var dz = pos.Z - Center.Z;
        if (dx < -7f && dz < -7f) return 0;
        if (dx > 7f && dz < -7f) return 2;
        if (dz < -7f) return 1;
        if (dx < -7f && dz > 7f) return 6;
        if (dx > 7f && dz > 7f) return 4;
        if (dz > 7f) return 5;
        if (dx < -7f) return 7;
        if (dx > 7f) return 3;
        return 8;
    }

    private Vector3 P1SIntempPosCenter(int pos)
        => Center + new Vector3(14f * P1SIntempOffsets[pos].X, 0f, 14f * P1SIntempOffsets[pos].Z);

    private int P1SIntempPos2(int pos1)
    {
        if (p1sIntempPattern == 1)
            return pos1 switch { 1 => 1, 5 => 1, 3 or 7 => 8, _ => 5 };
        if (pos1 == 0)
            return p1sIntempState == 1 ? 5 : 1;
        return pos1 switch
        {
            1 => p1sIntempState == 1 ? 1 : 5,
            5 => 8,
            3 or 7 => 5,
            _ => 8,
        };
    }

    private int P1SIntempPos3(int pos1)
    {
        if (p1sIntempPattern == 1) return pos1;
        if (pos1 == 0) return 1;
        if (pos1 == 1) return 0;
        return pos1;
    }

    private static (GeometryTemplate? Shape, float RotOffset) P1SFlailTemplate(int kind) => kind switch
    {
        1 => (P1SFlailLeft, 90f * MathConstants.DegToRad),
        2 => (P1SFlailRight, -90f * MathConstants.DegToRad),
        3 => (P1SFlailInner, 0f),
        4 => (P1SFlailOuter, 0f),
        _ => (null, 0f),
    };

    private static bool P1SFlailHit(int kind, Vector3 pos, Vector3 bossPos, float bossRot) => kind switch
    {
        1 => SbExConeCheck(pos, bossPos, 60f, bossRot + 90f * MathConstants.DegToRad, 135f * MathConstants.DegToRad),
        2 => SbExConeCheck(pos, bossPos, 60f, bossRot - 90f * MathConstants.DegToRad, 135f * MathConstants.DegToRad),
        3 => SbExInCircle(pos, bossPos, 12f),
        4 => !SbExInCircle(pos, bossPos, 12f) && SbExInCircle(pos, bossPos, 60f),
        _ => false,
    };

    private IEnumerable<BozjaAoe> P1SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AetherExplosion":
                if (p1sExplodingCells == 0 || ReferenceEquals(viewer, p1sSotActor) || !p1sCellsActive) yield break;
                var start = p1sExplodingCells == 2 ? 0f : 45f * MathConstants.DegToRad;
                for (var i = 0; i < 4; ++i)
                {
                    yield return new(SbExMakeCast(rule, Primary!, P1SAetherInner, Center, start + 22.5f * MathConstants.DegToRad, default), false, false);
                    yield return new(SbExMakeCast(rule, Primary!, P1SAetherOuter, Center, start + 67.5f * MathConstants.DegToRad, default), false, false);
                    start += 90f * MathConstants.DegToRad;
                }
                yield break;
            case "Flails":
                if (Primary == null) yield break;
                if (P1SFlailTemplate(p1sFlailFirst) is { Shape: { } s1 } t1)
                    yield return new(SbExMakeCast(rule, Primary, s1, Primary.Actor.Position, Primary.Actor.Rotation + t1.RotOffset, default), false, false);
                if (p1sFlailsShowSecond && P1SFlailTemplate(p1sFlailSecond) is { Shape: { } s2 } t2)
                    yield return new(SbExMakeCast(rule, Primary, s2, Primary.Actor.Position, Primary.Actor.Rotation + t2.RotOffset, default), false, false);
                yield break;
            case "Intemperance":
                foreach (var c in P1SDelimiterCenters)
                    yield return new(SbExMakeCast(rule, Primary!, P1SDelimiterRect, new(c.X, 0f, c.Z), c.Rot, default), false, false);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P1SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "AetherExplosion":
                if (!ReferenceEquals(viewer, p1sSotActor) && p1sExplodingCells != 0 && p1sExplodingCells == P1SCellFromOffset(viewer.Actor.Position - Center))
                    yield return new("Hit by aether explosion!", true);
                yield break;
            case "Flails":
                if (Primary != null)
                {
                    if (P1SFlailHit(p1sFlailFirst, viewer.Actor.Position, Primary.Actor.Position, Primary.Actor.Rotation))
                        yield return new("Hit by first flail!", true);
                    if (p1sFlailsShowSecond && P1SFlailHit(p1sFlailSecond, viewer.Actor.Position, Primary.Actor.Position, Primary.Actor.Rotation))
                        yield return new("Hit by second flail!", true);
                }
                yield break;
            case "Intemperance":
                var inDelimiter = false;
                foreach (var c in P1SDelimiterCenters)
                {
                    var (s, cos) = EwExDir(c.Rot);
                    if (SbExRectCheck(viewer.Actor.Position, new(c.X, 0f, c.Z), s, cos, 20f, 20f, 1f))
                    {
                        inDelimiter = true;
                        break;
                    }
                }
                if (inDelimiter)
                {
                    yield return new("GTFO from delimiter!", true);
                }
                else
                {
                    var actorCell = P1SIntempCellFromCoords(viewer.Actor.Position);
                    if (p1sIntempAssignment != null && slot is >= 0 and < 8)
                    {
                        var expected = p1sIntempExplosions == 1 ? P1SIntempPos2(p1sIntempAssignment[slot]) : P1SIntempPos3(p1sIntempAssignment[slot]);
                        if (actorCell != expected)
                            yield return new("Go to assigned cell!", true);
                    }
                    else
                    {
                        foreach (var (_, other) in SbExLivingParty())
                            if (!ReferenceEquals(other, viewer) && P1SIntempCellFromCoords(other.Actor.Position) == actorCell)
                            {
                                yield return new("Stand in own cell!", true);
                                break;
                            }
                    }
                }
                yield break;
            case "Knockback":
                if (Primary == null) yield break;
                if (Primary.Cast != null && ReferenceEquals(viewer, p1sKbTarget) && !Arena.Contains(p1sKbPos, 0f))
                    yield return new("About to be knocked into wall!", true);
                var range = p1sKbFlare ? 24f : 6f;
                if (Primary.Actor.TargetId == viewer.Actor.Id)
                {
                    var shouldStack = !p1sKbFlare && !ReferenceEquals(p1sKbTarget, viewer);
                    if (shouldStack)
                    {
                        if (p1sKbTarget != null && SbExInCircle(viewer.Actor.Position, p1sKbPos, range))
                            yield return new("GTFO from co-tank!", true);
                        var count = SbExLivingParty().Count(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, range));
                        if (count < 7)
                            yield return new("Stack with raid!", true);
                    }
                    else
                    {
                        if (ReferenceEquals(viewer, p1sKbTarget))
                            yield return new("Press invul!", true);
                        if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, range)))
                            yield return new("GTFO from raid!", true);
                    }
                }
                else if (Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false } bossTarget)
                {
                    var shouldStack = !p1sKbFlare && !ReferenceEquals(p1sKbTarget, bossTarget);
                    if (shouldStack && !ReferenceEquals(viewer, p1sKbTarget))
                    {
                        if (!SbExInCircle(viewer.Actor.Position, bossTarget.Actor.Position, range))
                            yield return new("Stack with target!", true);
                    }
                    else
                    {
                        var pos = ReferenceEquals(viewer, p1sKbTarget) ? p1sKbPos : viewer.Actor.Position;
                        if (SbExInCircle(pos, bossTarget.Actor.Position, range))
                            yield return new("GTFO from target!", true);
                    }
                }
                yield break;
            case "Shackles":
                if (slot is >= 0 and < 8)
                {
                    if (p1sBlueTethers[slot] != 0u && p1sRedTethers[slot] != 0u)
                        yield return new("Target of two tethers!", true);
                    if (p1sBlueExplosions[slot] != 0u || p1sRedExplosions[slot] != 0u)
                        yield return new("GTFO from explosion!", true);
                }
                yield break;
        }
    }

    private IEnumerable<string> P1SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "Intemperance")
        {
            var s = p1sIntempState switch { 1 => "TopToBottom", 2 => "BottomToTop", _ => "Unknown" };
            var p = p1sIntempPattern switch { 1 => "Symmetrical", 2 => "Asymmetrical", _ => "Unknown" };
            yield return $"Order: {s}, pattern: {p}.";
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P1SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "Intemperance":
                if (p1sIntempAssignment != null && slot is >= 0 and < 8)
                {
                    var assign = p1sIntempAssignment[slot];
                    if (p1sIntempExplosions == 1)
                    {
                        var mid = P1SIntempPosCenter(P1SIntempPos2(assign));
                        yield return (mid, P1SIntempPosCenter(P1SIntempPos3(assign)), false, true);
                        yield return (viewer.Actor.Position, mid, true, false);
                    }
                    else if (p1sIntempExplosions == 2)
                    {
                        yield return (viewer.Actor.Position, P1SIntempPosCenter(P1SIntempPos3(assign)), true, false);
                    }
                }
                yield break;
            case "Knockback":
                if (Primary?.Cast != null && ReferenceEquals(viewer, p1sKbTarget) && viewer.Actor.Position != p1sKbPos)
                    yield return (viewer.Actor.Position, p1sKbPos, false, true);
                yield break;
            case "Shackles":
                if (!p1sShacklesActive) yield break;
                var living = SbExLivingParty(true).Where(x => x.Slot is >= 0 and < 8).ToArray();
                foreach (var (i, actor) in living)
                {
                    var blueMask = p1sBlueTethers[i];
                    var redMask = p1sRedTethers[i];
                    var comb = blueMask | redMask;
                    foreach (var (j, target) in living)
                    {
                        if (j == i || (comb & (1u << j)) == 0u) continue;
                        var b = (blueMask & (1u << j)) != 0u;
                        var r = (redMask & (1u << j)) != 0u;
                        yield return (actor.Actor.Position, target.Actor.Position, false, b && r);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P1SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "Knockback":
                if (Primary == null || Actors.GetValueOrDefault(Primary.Actor.TargetId) is not { Destroyed: false } bossTarget) yield break;
                var targetPos = ReferenceEquals(bossTarget, p1sKbTarget) ? p1sKbPos : bossTarget.Actor.Position;
                yield return (SbExMakeCast(rule, Primary, p1sKbFlare ? P1SKbFlareCircle : P1SKbHolyCircle, targetPos, 0f, default), false, true);
                yield break;
            case "Shackles":
                if (!p1sShacklesActive || slot is < 0 or >= 8) yield break;
                bool drawBlueMe = false, drawRedMe = false;
                foreach (var (i, actor) in SbExLivingParty(true))
                {
                    if (i is < 0 or >= 8) continue;
                    if ((p1sBlueExplosions[slot] & (1u << i)) != 0u)
                        yield return (SbExMakeCast(rule, actor, P1SShackleBlueCircle, actor.Actor.Position, 0f, default), false, true);
                    if ((p1sRedExplosions[slot] & (1u << i)) != 0u)
                        yield return (SbExMakeCast(rule, actor, P1SShackleRedCircle, actor.Actor.Position, 0f, default), false, true);
                    drawBlueMe |= (p1sBlueExplosions[i] & (1u << slot)) != 0u;
                    drawRedMe |= (p1sRedExplosions[i] & (1u << slot)) != 0u;
                }
                if (drawBlueMe)
                    yield return (SbExMakeCast(rule, viewer, P1SShackleBlueCircle, viewer.Actor.Position, 0f, default), false, true);
                if (drawRedMe)
                    yield return (SbExMakeCast(rule, viewer, P1SShackleRedCircle, viewer.Actor.Position, 0f, default), false, true);
                yield break;
        }
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Danger)> P1SForegroundProjectedActors(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Knockback" && Primary != null)
        {
            if (Primary.Cast != null && ReferenceEquals(viewer, p1sKbTarget) && viewer.Actor.Position != p1sKbPos)
                yield return (p1sKbPos, viewer.Actor.Rotation, true);
            if (Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false } bossTarget && !ReferenceEquals(bossTarget, viewer))
            {
                var targetPos = ReferenceEquals(bossTarget, p1sKbTarget) ? p1sKbPos : bossTarget.Actor.Position;
                yield return (targetPos, bossTarget.Actor.Rotation, false);
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P1SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AetherExplosion":
                if (p1sSotActor != null && !ReferenceEquals(p1sSotActor, viewer))
                    yield return (p1sSotActor, false, true);
                yield break;
            case "Knockback":
                if (Primary == null || Actors.GetValueOrDefault(Primary.Actor.TargetId) is not { Destroyed: false } bossTarget) yield break;
                var targetPos = ReferenceEquals(bossTarget, p1sKbTarget) ? p1sKbPos : bossTarget.Actor.Position;
                var range = p1sKbFlare ? 24f : 6f;
                if (ReferenceEquals(bossTarget, viewer))
                {
                    foreach (var (_, player) in SbExLivingParty())
                        yield return (player, SbExInCircle(player.Actor.Position, targetPos, range), null);
                }
                if (p1sKbTarget != null && !ReferenceEquals(p1sKbTarget, viewer) && !ReferenceEquals(p1sKbTarget, bossTarget))
                    yield return (p1sKbTarget, true, null);
                yield break;
            case "Shackles":
                if (!p1sShacklesActive) yield break;
                foreach (var (i, actor) in SbExLivingParty(true))
                {
                    if (i is < 0 or >= 8) continue;
                    var b = p1sBlueTethers[i] != 0u;
                    var r = p1sRedTethers[i] != 0u;
                    yield return (actor, b && r, (b || r) ? true : null);
                }
                yield break;
        }
    }
}
