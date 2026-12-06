using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    // P8S2 Shapes
    private static readonly GeometryTemplate P8S2AshingBlazeShape = RayRectangleTemplate.Symmetric(20f, 46f);
    private static readonly GeometryTemplate P8S2EndOfDaysShape = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly GeometryTemplate P8S2Circle20 = new CircleTemplate(20f);
    private static readonly GeometryTemplate P8S2Circle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P8S2Circle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P8S2Circle3 = new CircleTemplate(3f);

    // AshingBlaze
    private Vector3? p8s2AshingOrigin;

    // TyrantsUnholyDarkness
    private int p8s2TyrantsNumCasts;

    // NaturalAlignment
    private ulong p8s2NaTargets;
    private ulong p8s2NaInverse;
    private int p8s2NaMechanic; // 0=None, 1=StackSpread, 2=FireIce
    private BozjaActor? p8s2NaSource;
    private bool p8s2NaInverted;
    internal int p8s2NaProgress;
    private readonly List<EwExStackEntry> p8s2NaStacks = [];
    private readonly List<EwExSpreadEntry> p8s2NaSpreads = [];

    // EndOfDays
    private readonly List<(BozjaActor Caster, DateTime Finish)> p8s2EndOfDaysCasters = [];
    internal int p8s2EndOfDaysCastersCount => p8s2EndOfDaysCasters.Count;
    private int p8s2EndOfDaysNumCasts;

    // EndOfDaysTethered
    private readonly List<(BozjaActor Source, BozjaActor Target)> p8s2EndOfDaysTethers = [];
    internal bool p8s2EndOfDaysTetheredActive => p8s2EndOfDaysTethers.Count > 0;

    // HighConcept1 & 2
    private int p8s2HcNextMechanic; // 0=Explosion1, 1=Towers1, 2=Explosion2, 3=Towers2, 4=Done
    private int p8s2HcFirstTowers; // 0=Unknown, 1=Purple, 2=Blue, 3=Green
    private int p8s2HcSecondTowers1;
    private readonly List<(Vector3 Pos, int Color)> p8s2HcSecondTowers2 = [];
    private int p8s2HcNumAssignedRoles;
    private readonly int[] p8s2HcRoleSlots = P8SMakeIntArray(10, -1); // [PlayerRole] = slot
    private readonly int[] p8s2HcPlayerRoles = new int[64]; // [slot] = PlayerRole

    // LimitlessDesolation
    internal int p8s2LdNumAoes;
    internal int p8s2LdNumTowers;
    internal int p8s2LdNumBursts;
    private ulong p8s2LdWaitingForTowers;
    private ulong p8s2LdActiveTowers;
    private readonly int[] p8s2LdTowerAssignments = P8SMakeIntArray(64, -1);
    private readonly int[] p8s2LdTowerSlots = P8SMakeIntArray(12, -1);
    private readonly List<EwExSpreadEntry> p8s2LdSpreads = [];
    private static readonly Vector3[] P8S2LdTowerOffsets =
    [
        new(-15f, 0f, -15f), new(-15f, 0f, -5f), new(-15f, 0f, 5f), new(-5f, 0f, -15f),
        new(-5f, 0f, -5f), new(-5f, 0f, 5f), new(5f, 0f, -15f), new(5f, 0f, -5f),
        new(5f, 0f, 5f), new(15f, 0f, -15f), new(15f, 0f, -5f), new(15f, 0f, 5f),
    ];

    // EgoDeath
    internal ulong p8s2EgoInEventMask;

    // Dominion
    internal int p8s2DominionNumDeformations;
    internal int p8s2DominionNumShifts;
    private readonly List<BozjaActor> p8s2DominionCasters = [];
    private ulong p8s2DominionSecondOrder;
    private readonly List<EwExSpreadEntry> p8s2DominionSpreads = [];

    private void ClearP8S2()
    {
        ClearP8S2Rule("AshingBlaze");
        ClearP8S2Rule("TyrantsUnholyDarkness");
        ClearP8S2Rule("NaturalAlignment");
        ClearP8S2Rule("EndOfDays");
        ClearP8S2Rule("EndOfDaysTethered");
        ClearP8S2Rule("HighConcept1");
        ClearP8S2Rule("HighConcept2");
        ClearP8S2Rule("LimitlessDesolation");
        ClearP8S2Rule("EgoDeath");
        ClearP8S2Rule("Dominion");
    }

    private void ClearP8S2Rule(string name)
    {
        switch (name)
        {
            case "AshingBlaze":
                p8s2AshingOrigin = null;
                break;
            case "TyrantsUnholyDarkness":
                p8s2TyrantsNumCasts = 0;
                break;
            case "NaturalAlignment":
                p8s2NaTargets = 0ul;
                p8s2NaInverse = 0ul;
                p8s2NaMechanic = 0;
                p8s2NaSource = null;
                p8s2NaInverted = false;
                p8s2NaProgress = 0;
                p8s2NaStacks.Clear();
                p8s2NaSpreads.Clear();
                break;
            case "EndOfDays":
                p8s2EndOfDaysCasters.Clear();
                p8s2EndOfDaysNumCasts = 0;
                break;
            case "EndOfDaysTethered":
                p8s2EndOfDaysTethers.Clear();
                break;
            case "HighConcept1":
            case "HighConcept2":
                p8s2HcNextMechanic = 0;
                p8s2HcFirstTowers = 0;
                p8s2HcSecondTowers1 = 0;
                p8s2HcSecondTowers2.Clear();
                p8s2HcNumAssignedRoles = 0;
                Array.Fill(p8s2HcRoleSlots, -1);
                Array.Clear(p8s2HcPlayerRoles);
                break;
            case "LimitlessDesolation":
                p8s2LdNumAoes = 0;
                p8s2LdNumTowers = 0;
                p8s2LdNumBursts = 0;
                p8s2LdWaitingForTowers = 0ul;
                p8s2LdActiveTowers = 0ul;
                Array.Fill(p8s2LdTowerAssignments, -1);
                Array.Fill(p8s2LdTowerSlots, -1);
                p8s2LdSpreads.Clear();
                break;
            case "EgoDeath":
                p8s2EgoInEventMask = 0ul;
                break;
            case "Dominion":
                p8s2DominionNumDeformations = 0;
                p8s2DominionNumShifts = 0;
                p8s2DominionCasters.Clear();
                p8s2DominionSecondOrder = 0ul;
                p8s2DominionSpreads.Clear();
                break;
        }
    }

    private void P8S2OnRuleAdded(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "LimitlessDesolation":
                p8s2LdSpreads.Clear();
                foreach (var (_, p) in SbExLivingParty(true))
                    p8s2LdSpreads.Add(new(p, 6f, default));
                break;
            case "Dominion":
                p8s2DominionSpreads.Clear();
                foreach (var (_, p) in SbExLivingParty(true))
                    p8s2DominionSpreads.Add(new(p, 6f, default));
                break;
        }
    }

    private void ReplayP8S2Rule(BozjaRule rule) => P8S2OnRuleAdded(rule);

    private void UpdateP8S2()
    {
        if (EwSavHas("NaturalAlignment"))
        {
            p8s2NaStacks.Clear();
            p8s2NaSpreads.Clear();
            if (p8s2NaProgress < 2 && p8s2NaSource != null)
            {
                var firstPart = p8s2NaProgress == (p8s2NaInverted ? 1 : 0);
                var potential = SbExLivingParty(true)
                    .Where(p => p.Slot is >= 0 and < 64 && (p8s2NaTargets & (1UL << p.Slot)) == 0)
                    .Select(p => p.Actor)
                    .ToList();
                var srcPos = p8s2NaSource.Actor.Position;
                if (p8s2NaMechanic == 1)
                {
                    if (firstPart)
                    {
                        var closest = potential.OrderBy(p => DistanceSquared(p.Actor.Position, srcPos)).FirstOrDefault();
                        if (closest != null)
                            p8s2NaStacks.Add(new(closest, 6f, default, 6, 6, p8s2NaTargets));
                    }
                    else
                    {
                        foreach (var target in potential)
                            p8s2NaSpreads.Add(new(target, 6f, default));
                    }
                }
                else if (p8s2NaMechanic == 2)
                {
                    if (firstPart)
                    {
                        foreach (var target in potential.OrderBy(p => DistanceSquared(p.Actor.Position, srcPos)).TakeLast(3))
                            p8s2NaStacks.Add(new(target, 6f, default, 2, 2, 0ul));
                    }
                    else
                    {
                        foreach (var target in potential.OrderBy(p => DistanceSquared(p.Actor.Position, srcPos)).Take(2))
                            p8s2NaStacks.Add(new(target, 5f, default, 3, 3, 0ul));
                    }
                }
            }
        }
    }

    private void P8S2MapEffect(byte index, uint state)
    {
        if (EwSavHas("HighConcept1") || EwSavHas("HighConcept2"))
        {
            if (state == 0x00020001u)
            {
                var firstColor = index switch
                {
                    0x1E or 0x1F => 1,
                    0x28 or 0x29 => 2,
                    0x32 or 0x33 => 3,
                    _ => 0,
                };
                if (firstColor != 0) p8s2HcFirstTowers = firstColor;

                var secondColorHC1 = index switch
                {
                    0x1A or 0x1B or 0x1C or 0x1D => 1,
                    0x24 or 0x25 or 0x26 or 0x27 => 2,
                    0x2E or 0x2F or 0x30 or 0x31 => 3,
                    _ => 0,
                };
                if (secondColorHC1 != 0) p8s2HcSecondTowers1 = secondColorHC1;

                var (secondColorHC2, offsetHC2) = index switch
                {
                    0x20 => (1, new Vector3(-5f, 0f, -5f)),
                    0x21 => (1, new Vector3(5f, 0f, -5f)),
                    0x22 => (1, new Vector3(-5f, 0f, 5f)),
                    0x23 => (1, new Vector3(5f, 0f, 5f)),
                    0x2A => (2, new Vector3(-5f, 0f, -5f)),
                    0x2B => (2, new Vector3(5f, 0f, -5f)),
                    0x2C => (2, new Vector3(-5f, 0f, 5f)),
                    0x2D => (2, new Vector3(5f, 0f, 5f)),
                    0x34 => (3, new Vector3(-5f, 0f, -5f)),
                    0x35 => (3, new Vector3(5f, 0f, -5f)),
                    0x36 => (3, new Vector3(-5f, 0f, 5f)),
                    0x37 => (3, new Vector3(5f, 0f, 5f)),
                    _ => (0, default(Vector3)),
                };
                if (secondColorHC2 != 0) p8s2HcSecondTowers2.Add((Center + offsetHC2, secondColorHC2));
            }
        }

        if (EwSavHas("LimitlessDesolation"))
        {
            var towerIndex = index switch
            {
                0x4C => 0,
                0x4D => 3,
                0x4E => 6,
                0x4F => 9,
                0x50 => 1,
                0x0A => 7,
                0x51 => 10,
                0x54 => 2,
                0x0B => 5,
                0x0C => 8,
                0x55 => 11,
                _ => -1,
            };
            if (towerIndex < 0) return;
            if (state == 0x00020001u)
            {
                p8s2LdActiveTowers |= 1UL << towerIndex;
                var towerForTH = towerIndex >= 6 ? false : true; // default LimitlessDesolationTHRight = false => left towers (0..5) for TH
                foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                {
                    if ((p8s2LdWaitingForTowers & (1UL << member.Slot)) == 0) continue;
                    if (!Actors.TryGetValue(member.EntityId, out var player)) continue;
                    var isSupport = EwSavRole(player) is 1 or 2;
                    if (isSupport == towerForTH)
                    {
                        p8s2LdTowerAssignments[member.Slot] = towerIndex;
                        p8s2LdTowerSlots[towerIndex] = member.Slot;
                        p8s2LdWaitingForTowers &= ~(1UL << member.Slot);
                        break;
                    }
                }
                ++p8s2LdNumTowers;
            }
            else if (state == 0x00040004u)
            {
                p8s2LdActiveTowers &= ~(1UL << towerIndex);
                var assignedSlot = p8s2LdTowerSlots[towerIndex];
                if (assignedSlot >= 0) p8s2LdTowerAssignments[assignedSlot] = -1;
            }
        }
    }

    private void P8S2ActionTimeline(BozjaActor actor, ushort id)
    {
        if (EwSavHas("EndOfDays") && actor.Actor.Oid == 0x3AE7u && id == 0x11D3)
            p8s2EndOfDaysCasters.Add((actor, Now.AddSeconds(8d)));
    }

    private void P8S2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        var slot = PartySlot(actor.Actor.Id);
        if (slot is < 0 or >= 64) return;

        if (P8S1RuleMatch("EgoDeath", onlyRule) && status.Id == 2999u)
        {
            if (gain) p8s2EgoInEventMask |= 1UL << slot;
            else p8s2EgoInEventMask &= ~(1UL << slot);
        }

        if (!gain) return;

        if (P8S1RuleMatch("NaturalAlignment", onlyRule))
        {
            switch (status.Id)
            {
                case 3349u:
                    p8s2NaInverse |= 1UL << slot;
                    break;
                case 2552u:
                    switch (status.Param)
                    {
                        case 0x209:
                            p8s2NaTargets |= 1UL << slot;
                            break;
                        case 0x1E0:
                        case 0x1E1:
                            p8s2NaMechanic = 1;
                            p8s2NaSource = actor;
                            p8s2NaInverted = (p8s2NaInverse & (1UL << slot)) != 0;
                            p8s2NaProgress = 0;
                            break;
                        case 0x1E2:
                        case 0x1E3:
                            p8s2NaMechanic = 1;
                            p8s2NaSource = actor;
                            p8s2NaInverted = (p8s2NaInverse & (1UL << slot)) == 0;
                            p8s2NaProgress = 0;
                            break;
                        case 0x1DC:
                        case 0x1DD:
                            p8s2NaMechanic = 2;
                            p8s2NaSource = actor;
                            p8s2NaInverted = (p8s2NaInverse & (1UL << slot)) != 0;
                            p8s2NaProgress = 0;
                            break;
                        case 0x1DE:
                        case 0x1DF:
                            p8s2NaMechanic = 2;
                            p8s2NaSource = actor;
                            p8s2NaInverted = (p8s2NaInverse & (1UL << slot)) == 0;
                            p8s2NaProgress = 0;
                            break;
                    }
                    break;
            }
        }

        if (P8S1RuleMatch("HighConcept1", onlyRule) || P8S1RuleMatch("HighConcept2", onlyRule))
        {
            // PlayerRole: 0=Unassigned, 1=Stack1, 2=Stack2, 3=Stack3, 4=ShortAlpha, 5=ShortBeta, 6=ShortGamma, 7=LongAlpha, 8=LongBeta, 9=LongGamma
            var role = status.Id switch
            {
                3330u => (status.ExpiresAt - Now).TotalSeconds > 15d ? 7 : 4,
                3331u => (status.ExpiresAt - Now).TotalSeconds > 15d ? 8 : 5,
                3332u => (status.ExpiresAt - Now).TotalSeconds > 15d ? 9 : 6,
                3345u => 1,
                3346u => 2,
                3347u => 3,
                _ => 0,
            };
            if (role != 0)
            {
                ++p8s2HcNumAssignedRoles;
                p8s2HcRoleSlots[role] = slot;
                if (p8s2HcPlayerRoles[slot] < role) p8s2HcPlayerRoles[slot] = role;
            }
        }
    }

    private void P8S2Tether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule = null)
    {
        if (!P8S1RuleMatch("EndOfDaysTethered", onlyRule)) return;
        if (source.Actor.Oid == 0x3AE6u && Actors.TryGetValue(tether.Target, out var target))
            p8s2EndOfDaysTethers.Add((source, target));
    }

    private bool StartP8S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "AshingBlaze":
                if (spell.ActionId == 31191u) p8s2AshingOrigin = SbExQuantized(actor.Actor.Position - new Vector3(10f, 0f, 0f));
                else if (spell.ActionId == 31192u) p8s2AshingOrigin = SbExQuantized(actor.Actor.Position + new Vector3(10f, 0f, 0f));
                return true;
            case "Dominion":
                if (spell.ActionId == 31196u) p8s2DominionCasters.Add(actor);
                return true;
            default:
                return true;
        }
    }

    private bool FinishP8S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "AshingBlaze":
                if (spell.ActionId is 31191u or 31192u) p8s2AshingOrigin = null;
                return true;
            case "EndOfDays":
                if (spell.ActionId == 31371u) p8s2EndOfDaysCasters.RemoveAll(c => ReferenceEquals(c.Caster, actor));
                return true;
            case "Dominion":
                if (spell.ActionId == 31196u) ++p8s2DominionNumShifts;
                return true;
            default:
                return true;
        }
    }

    private void P8S2Effect(BozjaActor caster, uint action, ulong target)
    {
        if (action == 31198u && EwSavHas("TyrantsUnholyDarkness"))
            ++p8s2TyrantsNumCasts;

        if (action == 31371u && EwSavHas("EndOfDays"))
            ++p8s2EndOfDaysNumCasts;

        if (EwSavHas("NaturalAlignment"))
        {
            if (action is 31165u or 31167u)
            {
                if (p8s2NaProgress == (p8s2NaInverted ? 1 : 0)) ++p8s2NaProgress;
            }
            else if (action is 31166u or 31168u)
            {
                if (p8s2NaProgress == (p8s2NaInverted ? 0 : 1)) ++p8s2NaProgress;
            }
        }

        if (EwSavHas("HighConcept1") || EwSavHas("HighConcept2"))
        {
            switch (action)
            {
                case 31149u or 31150u or 31151u or 31154u or 31155u or 31156u:
                    if (p8s2HcNextMechanic is 0 or 2) ++p8s2HcNextMechanic;
                    break;
                case 31159u:
                    if (p8s2HcNextMechanic is 1 or 3) ++p8s2HcNextMechanic;
                    break;
            }
        }

        if (EwSavHas("EndOfDaysTethered") && action == 31161u)
            p8s2EndOfDaysTethers.RemoveAll(t => ReferenceEquals(t.Source, caster));

        if (EwSavHas("LimitlessDesolation"))
        {
            if (action == 30192u)
            {
                p8s2LdSpreads.RemoveAll(s => s.Target.Actor.Id == target);
                var slot = PartySlot(target);
                if (slot is >= 0 and < 64) p8s2LdWaitingForTowers |= 1UL << slot;
                ++p8s2LdNumAoes;
            }
            else if (action == 31189u)
            {
                ++p8s2LdNumBursts;
            }
        }

        if (EwSavHas("Dominion") && action == 31195u)
        {
            p8s2DominionSpreads.Clear();
            var slot = PartySlot(target);
            if (slot is >= 0 and < 64) p8s2DominionSecondOrder |= 1UL << slot;
            ++p8s2DominionNumDeformations;
        }
    }

    private IEnumerable<BozjaAoe> P8S2Visible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AshingBlaze":
                if (Primary != null && p8s2AshingOrigin is { } origin)
                    yield return new(SbExMakeCast(rule, Primary, P8S2AshingBlazeShape, origin, 0f,
                        Primary.Cast != null ? Activation(Primary) : default), false, true);
                yield break;
            case "EndOfDays":
            {
                var max = p8s2EndOfDaysCasters.Count > 3 ? 3 : p8s2EndOfDaysCasters.Count;
                for (var i = 0; i < max; ++i)
                {
                    var (c, finish) = p8s2EndOfDaysCasters[i];
                    var rot = c.Cast?.Rotation ?? c.Actor.Rotation;
                    var act = c.Cast != null ? Activation(c) : finish;
                    yield return new(SbExMakeCast(rule, c, P8S2EndOfDaysShape, c.Actor.Position, rot, act), false, true);
                }
                yield break;
            }
            case "EndOfDaysTethered":
                foreach (var (src, _) in p8s2EndOfDaysTethers)
                    yield return new(SbExMakeCast(rule, src, P8S2EndOfDaysShape, src.Actor.Position, src.Actor.Rotation, default), true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P8S2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "TyrantsUnholyDarkness":
                if (EwExTank(viewer))
                {
                    if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                        yield return new("GTFO from raid!");
                }
                else if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && EwExTank(p.Actor) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                    yield return new("GTFO from tanks!");
                yield break;
            case "NaturalAlignment":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p8s2NaStacks, p8s2NaSpreads)) yield return h;
                yield break;
            case "EndOfDaysTethered":
            {
                var tethered = p8s2EndOfDaysTethers.FirstOrDefault(t => ReferenceEquals(t.Target, viewer)).Source;
                if (tethered == null) yield break;
                var sPos = tethered.Actor.Position;
                var (sin, cos) = EwExDir(tethered.Actor.Rotation);
                if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExRectCheck(p.Actor.Actor.Position, sPos, sin, cos, 60f, 0f, 5f)))
                    yield return new("Bait away from raid!");
                if (p8s2EndOfDaysTethers.Any(t => !ReferenceEquals(t.Target, viewer) && SbExRectCheck(viewer.Actor.Position, t.Source.Actor.Position, EwExDir(t.Source.Actor.Rotation).Sin, EwExDir(t.Source.Actor.Rotation).Cos, 60f, 0f, 5f)))
                    yield return new("Move away from other baits!");
                yield break;
            }
            case "HighConcept1":
            case "HighConcept2":
                if (p8s2HcNumAssignedRoles < 8 || slot is < 0 or >= 64) yield break;
                var role = p8s2HcPlayerRoles[slot];
                var hcHint = rule.Component == "HighConcept1" ? P8S2Hc1Hint(role) : P8S2Hc2Hint(slot, role);
                if (hcHint.Length > 0) yield return new(hcHint, false);
                yield break;
            case "LimitlessDesolation":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p8s2LdSpreads)) yield return h;
                if (slot is >= 0 and < 64 && p8s2LdTowerAssignments[slot] is var tIdx and >= 0
                    && !SbExInCircle(viewer.Actor.Position, Center + P8S2LdTowerOffsets[tIdx], 4f))
                    yield return new("Soak assigned tower!");
                yield break;
            case "Dominion":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p8s2DominionSpreads)) yield return h;
                if (p8s2DominionNumDeformations >= 4 && slot is >= 0 and < 64)
                {
                    var second = (p8s2DominionSecondOrder & (1UL << slot)) != 0;
                    var shouldSoak = p8s2DominionNumShifts == (second ? 4 : 0);
                    var anyInTower = P8S2ActiveDominionTowers().Any(t => SbExInCircle(viewer.Actor.Position, t.Actor.Position, 3f));
                    yield return new($"Soak order: {(second ? "2" : "1")}", shouldSoak && !anyInTower);
                }
                yield break;
        }
    }

    private string P8S2Hc1Hint(int role) => (p8s2HcNextMechanic, role) switch
    {
        (0, 4) => "A -> N or chill",
        (0, 5) => "B -> adjust or chill",
        (0, 6) => "C -> S or chill",
        (0, 7) => "2 -> A -> S+N",
        (0, 8) => "3 -> B -> S+adjust",
        (0, 9) => "3 -> C -> S+S",
        (0, 2) => "2 -> A/B -> N",
        (0, 3) => "3 -> C/B -> N",
        (1, 4) => p8s2HcFirstTowers switch { 1 => "chill -> N+N", 2 or 3 => "N -> chill", _ => "N or chill" },
        (2 or 3, 4) => p8s2HcFirstTowers == 1 && p8s2HcSecondTowers1 != 1 ? "N+N" : "chill",
        (1, 5) => p8s2HcFirstTowers switch { 1 => "N -> chill", 2 => "chill -> N+adjust", 3 => "S -> chill", _ => "adjust or chill" },
        (2, 5) => p8s2HcFirstTowers == 2 ? "N+adjust" : "chill",
        (3, 5) => p8s2HcFirstTowers != 2 ? "chill" : p8s2HcSecondTowers1 switch { 1 => "N+N", 2 => "chill", 3 => "N+S", _ => "N+adjust" },
        (1, 6) => p8s2HcFirstTowers switch { 1 or 2 => "S -> chill", 3 => "chill -> N+S", _ => "S or chill" },
        (2 or 3, 6) => p8s2HcFirstTowers == 3 && p8s2HcSecondTowers1 != 3 ? "N+S" : "chill",
        (1 or 2, 7) => "A -> S+N",
        (3, 7) => p8s2HcSecondTowers1 != 1 ? "S+N" : "chill",
        (1 or 2, 8) => "B -> S+adjust",
        (3, 8) => p8s2HcSecondTowers1 switch { 1 => "S+N", 2 => "chill", 3 => "S+S", _ => "S+adjust" },
        (1 or 2, 9) => "C -> S+S",
        (3, 9) => p8s2HcSecondTowers1 != 3 ? "S+S" : "chill",
        (1 or 2, 2) => p8s2HcFirstTowers switch { 1 => "B -> N+adjust", 2 or 3 => "A -> N+N", _ => "A/B -> N" },
        (3, 2) => p8s2HcFirstTowers == 1
            ? (p8s2HcSecondTowers1 switch { 1 => "N+N", 2 => "chill", 3 => "N+S", _ => "N+adjust" })
            : (p8s2HcSecondTowers1 != 1 ? "N+N" : "chill"),
        (1 or 2, 3) => p8s2HcFirstTowers switch { 1 or 2 => "C -> N+S", 3 => "B -> N+adjust", _ => "C/B -> N" },
        (3, 3) => p8s2HcFirstTowers == 3
            ? (p8s2HcSecondTowers1 switch { 1 => "N+N", 2 => "chill", 3 => "N+S", _ => "N+adjust" })
            : (p8s2HcSecondTowers1 != 3 ? "N+S" : "chill"),
        _ => "",
    };

    private string P8S2Hc2Hint(int slot, int role) => (p8s2HcNextMechanic, role) switch
    {
        (0, 4) => "A -> N or chill",
        (0, 5) => "B -> adjust or chill",
        (0, 6) => "C -> S or chill",
        (0, 7) => p8s2HcRoleSlots[1] == slot ? "1 -> A -> E towers" : "2 -> A -> E towers",
        (0, 8) => p8s2HcRoleSlots[1] == slot ? "1 -> B -> E towers" : "2 -> B -> E towers",
        (0, 9) => p8s2HcRoleSlots[1] == slot ? "1 -> C -> W towers" : "2 -> C -> W towers",
        (0, 0) => "A -> merge -> drag E/W",
        (1, 4) => p8s2HcFirstTowers switch { 1 => "chill -> W towers", 2 or 3 => "N -> drag N", _ => "N or chill" },
        (2 or 3, 4) => p8s2HcFirstTowers == 1 ? "W towers" : "drag N",
        (1, 5) => p8s2HcFirstTowers switch { 1 => "N -> drag N", 2 => "chill -> W towers", 3 => "S -> drag S", _ => "adjust or chill" },
        (2 or 3, 5) => p8s2HcFirstTowers switch { 1 => "drag N", 3 => "drag S", _ => "W towers" },
        (1, 6) => p8s2HcFirstTowers switch { 1 or 2 => "S -> drag S", 3 => "chill -> W towers", _ => "S or chill" },
        (2 or 3, 6) => p8s2HcFirstTowers == 3 ? "W towers" : "drag S",
        (1 or 2, 7) => "A -> E towers",
        (1 or 2, 8) => "B -> E towers",
        (1 or 2, 9) => "C -> W towers",
        (3, 7 or 8) => "E towers",
        (3, 9) => "W towers",
        (1 or 2 or 3, 0) => "merge -> drag E/W",
        _ => "",
    };

    private IEnumerable<string> P8S2GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "NaturalAlignment" && p8s2NaProgress < 2 && p8s2NaSource != null)
        {
            var firstPart = p8s2NaProgress == (p8s2NaInverted ? 1 : 0);
            var h = p8s2NaMechanic switch
            {
                1 => firstPart ? "Stack" : "Spread",
                2 => firstPart ? "Fire" : "Ice",
                _ => "",
            };
            if (h.Length > 0) yield return $"Next NA: {h}";
        }
    }

    private IEnumerable<BozjaZone> P8S2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AshingBlaze":
                if (p8s2AshingOrigin is { } origin)
                    yield return new("p8s2/ashingblaze", rule.Component, Primary?.Cast != null ? Activation(Primary) : default, P8S2AshingBlazeShape, origin, 0f);
                yield break;
            case "NaturalAlignment":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p8s2NaStacks, p8s2NaSpreads)) yield return z;
                yield break;
            case "EndOfDays":
            {
                var max = p8s2EndOfDaysCasters.Count > 3 ? 3 : p8s2EndOfDaysCasters.Count;
                for (var i = 0; i < max; ++i)
                {
                    var (c, finish) = p8s2EndOfDaysCasters[i];
                    var rot = c.Cast?.Rotation ?? c.Actor.Rotation;
                    var act = c.Cast != null ? Activation(c) : finish;
                    yield return new($"p8s2/eod/{i}", rule.Component, act, P8S2EndOfDaysShape, c.Actor.Position, rot);
                }
                yield break;
            }
            case "LimitlessDesolation":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p8s2LdSpreads)) yield return z;
                yield break;
            case "Dominion":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p8s2DominionSpreads)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> P8S2Damage(BozjaRule rule) => rule.Component switch
    {
        "NaturalAlignment" => EwExUniformStackSpreadDamage(p8s2NaStacks, p8s2NaSpreads),
        "Dominion" => EwExUniformStackSpreadDamage([], p8s2DominionSpreads),
        _ => [],
    };

    private IEnumerable<BozjaActor> P8S2ActiveDominionTowers()
    {
        if (p8s2DominionNumShifts == 0 && p8s2DominionCasters.Count >= 4)
            return p8s2DominionCasters.Take(4);
        if (p8s2DominionNumShifts == 4 && p8s2DominionCasters.Count == 8)
            return p8s2DominionCasters.Skip(4);
        return [];
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P8S2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var pcSlot = PartySlot(viewer.Actor.Id);
        if (rule.Component == "EndOfDaysTethered")
        {
            foreach (var (s, t) in p8s2EndOfDaysTethers)
                yield return (s.Actor.Position, t.Actor.Position, false, true);
        }
        else if (rule.Component == "HighConcept1")
        {
            if (p8s2HcNextMechanic == 1 && p8s2HcFirstTowers != 0)
            {
                var (rn, rs) = p8s2HcFirstTowers switch { 1 => (5, 6), 2 => (4, 6), 3 => (4, 5), _ => (0, 0) };
                if (P8S2PartyActor(p8s2HcRoleSlots[rn]) is { } a1 && P8S2PartyActor(p8s2HcRoleSlots[rs]) is { } a2)
                    yield return (a1.Actor.Position, a2.Actor.Position, pcSlot == p8s2HcRoleSlots[rn] || pcSlot == p8s2HcRoleSlots[rs], pcSlot != p8s2HcRoleSlots[rn] && pcSlot != p8s2HcRoleSlots[rs]);
            }
            else if (p8s2HcNextMechanic == 3 && p8s2HcSecondTowers1 != 0)
            {
                var rsa = p8s2HcFirstTowers == 1 ? 4 : 2;
                var rsb = p8s2HcFirstTowers == 1 ? 2 : p8s2HcFirstTowers == 3 ? 3 : 5;
                var rsc = p8s2HcFirstTowers == 3 ? 6 : 3;
                var (rln, rls, rsn, rss) = p8s2HcSecondTowers1 switch
                {
                    1 => (8, 9, rsb, rsc),
                    2 => (7, 9, rsa, rsc),
                    3 => (7, 8, rsa, rsb),
                    _ => (0, 0, 0, 0),
                };
                if (P8S2PartyActor(p8s2HcRoleSlots[rln]) is { } l1 && P8S2PartyActor(p8s2HcRoleSlots[rls]) is { } l2)
                    yield return (l1.Actor.Position, l2.Actor.Position, pcSlot == p8s2HcRoleSlots[rln] || pcSlot == p8s2HcRoleSlots[rls], pcSlot != p8s2HcRoleSlots[rln] && pcSlot != p8s2HcRoleSlots[rls]);
                if (P8S2PartyActor(p8s2HcRoleSlots[rsn]) is { } s1 && P8S2PartyActor(p8s2HcRoleSlots[rss]) is { } s2)
                    yield return (s1.Actor.Position, s2.Actor.Position, pcSlot == p8s2HcRoleSlots[rsn] || pcSlot == p8s2HcRoleSlots[rss], pcSlot != p8s2HcRoleSlots[rsn] && pcSlot != p8s2HcRoleSlots[rss]);
            }
        }
        else if (rule.Component == "HighConcept2")
        {
            if (p8s2HcNextMechanic == 1 && p8s2HcFirstTowers != 0)
            {
                var (rn, rs) = p8s2HcFirstTowers switch { 1 => (5, 6), 2 => (4, 6), 3 => (4, 5), _ => (0, 0) };
                if (P8S2PartyActor(p8s2HcRoleSlots[rn]) is { } a1 && P8S2PartyActor(p8s2HcRoleSlots[rs]) is { } a2)
                    yield return (a1.Actor.Position, a2.Actor.Position, pcSlot == p8s2HcRoleSlots[rn] || pcSlot == p8s2HcRoleSlots[rs], pcSlot != p8s2HcRoleSlots[rn] && pcSlot != p8s2HcRoleSlots[rs]);
            }
            else if (p8s2HcNextMechanic == 3)
            {
                var rw2 = p8s2HcFirstTowers == 1 ? 4 : 5;
                if (P8S2PartyActor(p8s2HcRoleSlots[7]) is { } e1 && P8S2PartyActor(p8s2HcRoleSlots[8]) is { } e2)
                    yield return (e1.Actor.Position, e2.Actor.Position, pcSlot == p8s2HcRoleSlots[7] || pcSlot == p8s2HcRoleSlots[8], pcSlot != p8s2HcRoleSlots[7] && pcSlot != p8s2HcRoleSlots[8]);
                if (P8S2PartyActor(p8s2HcRoleSlots[9]) is { } w1 && P8S2PartyActor(p8s2HcRoleSlots[rw2]) is { } w2)
                    yield return (w1.Actor.Position, w2.Actor.Position, pcSlot == p8s2HcRoleSlots[9] || pcSlot == p8s2HcRoleSlots[rw2], pcSlot != p8s2HcRoleSlots[9] && pcSlot != p8s2HcRoleSlots[rw2]);
            }
        }
    }

    private BozjaActor? P8S2PartyActor(int slot)
        => slot >= 0 && Party.FirstOrDefault(p => p.Slot == slot) is { } pm && Actors.TryGetValue(pm.EntityId, out var a) ? a : null;

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P8S2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var pcSlot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "TyrantsUnholyDarkness":
                foreach (var (_, p) in SbExLivingParty(true))
                    if (EwExTank(p))
                        yield return (SbExMakeCast(rule, p, P8S2Circle6, p.Actor.Position, 0f, default), false, true);
                yield break;
            case "NaturalAlignment":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s2NaStacks, p8s2NaSpreads))
                    yield return (cast, safe, false);
                yield break;
            case "LimitlessDesolation":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p8s2LdSpreads))
                    yield return (cast, safe, false);
                if (Primary != null && pcSlot is >= 0 and < 64 && p8s2LdTowerAssignments[pcSlot] is var ti and >= 0)
                    yield return (SbExMakeCast(rule, Primary, P8S2Circle4, Center + P8S2LdTowerOffsets[ti], 0f, default), true, false);
                yield break;
            case "Dominion":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p8s2DominionSpreads))
                    yield return (cast, safe, false);
                if (p8s2DominionNumDeformations >= 4 && pcSlot is >= 0 and < 64)
                {
                    var second = (p8s2DominionSecondOrder & (1UL << pcSlot)) != 0;
                    if (p8s2DominionNumShifts == (second ? 4 : 0))
                        foreach (var t in P8S2ActiveDominionTowers())
                            yield return (SbExMakeCast(rule, t, P8S2Circle3, t.Actor.Position, 0f, default), false, true);
                }
                yield break;
            case "HighConcept1":
            case "HighConcept2":
                if (pcSlot is < 0 or >= 64) yield break;
                var pcRole = p8s2HcPlayerRoles[pcSlot];
                if (p8s2HcNextMechanic == 0 && p8s2HcNumAssignedRoles >= 8)
                {
                    var isHc1 = rule.Component == "HighConcept1";
                    if (P8S2PartyActor(p8s2HcRoleSlots[4]) is { } sa)
                        yield return (SbExMakeCast(rule, sa, P8S2Circle20, sa.Actor.Position, 0f, default), isHc1 ? pcRole == 4 : pcRole is 4 or 0, isHc1 ? pcRole != 4 : pcRole is not (4 or 0));
                    if (P8S2PartyActor(p8s2HcRoleSlots[5]) is { } sb)
                        yield return (SbExMakeCast(rule, sb, P8S2Circle20, sb.Actor.Position, 0f, default), pcRole == 5, pcRole != 5);
                    if (P8S2PartyActor(p8s2HcRoleSlots[6]) is { } sc)
                        yield return (SbExMakeCast(rule, sc, P8S2Circle20, sc.Actor.Position, 0f, default), pcRole == 6, pcRole != 6);
                    if (isHc1)
                    {
                        if (P8S2PartyActor(p8s2HcRoleSlots[2]) is { } st2)
                            yield return (SbExMakeCast(rule, st2, P8S2Circle6, st2.Actor.Position, 0f, default), pcRole is 2 or 7, pcRole is not (2 or 7));
                        if (P8S2PartyActor(p8s2HcRoleSlots[3]) is { } st3)
                            yield return (SbExMakeCast(rule, st3, P8S2Circle6, st3.Actor.Position, 0f, default), pcRole is 3 or 8 or 9, pcRole is not (3 or 8 or 9));
                    }
                    else
                    {
                        if (P8S2PartyActor(p8s2HcRoleSlots[1]) is { } st1)
                        {
                            var safe = pcRole is 7 or 8 or 9 && p8s2HcRoleSlots[1] == pcSlot;
                            yield return (SbExMakeCast(rule, st1, P8S2Circle6, st1.Actor.Position, 0f, default), safe, !safe);
                        }
                        if (P8S2PartyActor(p8s2HcRoleSlots[2]) is { } st2)
                        {
                            var safe = pcRole is 7 or 8 or 9 && p8s2HcRoleSlots[1] != pcSlot;
                            yield return (SbExMakeCast(rule, st2, P8S2Circle6, st2.Actor.Position, 0f, default), safe, !safe);
                        }
                    }
                }
                else if (p8s2HcNextMechanic == 1 && p8s2HcFirstTowers != 0 && Primary != null)
                {
                    var (rn, rs) = p8s2HcFirstTowers switch { 1 => (5, 6), 2 => (4, 6), 3 => (4, 5), _ => (0, 0) };
                    yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, -10f), 0f, default), pcRole == rn, pcRole != rn);
                    yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, 10f), 0f, default), pcRole == rs, pcRole != rs);
                }
                else if (p8s2HcNextMechanic == 2)
                {
                    if (rule.Component == "HighConcept1")
                    {
                        if (P8S2PartyActor(p8s2HcRoleSlots[7]) is { } la)
                        {
                            var safe = pcRole == 7 || (pcRole == 2 && p8s2HcFirstTowers != 1);
                            yield return (SbExMakeCast(rule, la, P8S2Circle20, la.Actor.Position, 0f, default), safe, !safe);
                        }
                        if (P8S2PartyActor(p8s2HcRoleSlots[8]) is { } lb)
                        {
                            var safe = pcRole == 8 || (pcRole == 2 && p8s2HcFirstTowers == 1) || (pcRole == 3 && p8s2HcFirstTowers == 3);
                            yield return (SbExMakeCast(rule, lb, P8S2Circle20, lb.Actor.Position, 0f, default), safe, !safe);
                        }
                        if (P8S2PartyActor(p8s2HcRoleSlots[9]) is { } lc)
                        {
                            var safe = pcRole == 9 || (pcRole == 3 && p8s2HcFirstTowers != 3);
                            yield return (SbExMakeCast(rule, lc, P8S2Circle20, lc.Actor.Position, 0f, default), safe, !safe);
                        }
                    }
                    else
                    {
                        if (P8S2PartyActor(p8s2HcRoleSlots[7]) is { } la)
                            yield return (SbExMakeCast(rule, la, P8S2Circle20, la.Actor.Position, 0f, default), pcRole == 7, pcRole != 7);
                        if (P8S2PartyActor(p8s2HcRoleSlots[8]) is { } lb)
                            yield return (SbExMakeCast(rule, lb, P8S2Circle20, lb.Actor.Position, 0f, default), pcRole == 8, pcRole != 8);
                        if (P8S2PartyActor(p8s2HcRoleSlots[9]) is { } lc)
                            yield return (SbExMakeCast(rule, lc, P8S2Circle20, lc.Actor.Position, 0f, default), pcRole == 9, pcRole != 9);
                    }
                }
                else if (p8s2HcNextMechanic == 3 && Primary != null)
                {
                    if (rule.Component == "HighConcept1" && p8s2HcSecondTowers1 != 0)
                    {
                        var rsa = p8s2HcFirstTowers == 1 ? 4 : 2;
                        var rsb = p8s2HcFirstTowers == 1 ? 2 : p8s2HcFirstTowers == 3 ? 3 : 5;
                        var rsc = p8s2HcFirstTowers == 3 ? 6 : 3;
                        var (rln, rls, rsn, rss) = p8s2HcSecondTowers1 switch
                        {
                            1 => (8, 9, rsb, rsc),
                            2 => (7, 9, rsa, rsc),
                            3 => (7, 8, rsa, rsb),
                            _ => (0, 0, 0, 0),
                        };
                        yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, 5f), 0f, default), pcRole == rln, pcRole != rln);
                        yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, 15f), 0f, default), pcRole == rls, pcRole != rls);
                        yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, -15f), 0f, default), pcRole == rsn, pcRole != rsn);
                        yield return (SbExMakeCast(rule, Primary, P8S2Circle3, Center + new Vector3(0f, 0f, -5f), 0f, default), pcRole == rss, pcRole != rss);
                    }
                    else if (rule.Component == "HighConcept2")
                    {
                        var rw2 = p8s2HcFirstTowers == 1 ? 4 : 5;
                        foreach (var (tPos, tCol) in p8s2HcSecondTowers2)
                        {
                            var safe = tCol == 3 ? pcRole is 7 or 8 : (pcRole == 9 || pcRole == rw2);
                            yield return (SbExMakeCast(rule, Primary, P8S2Circle3, tPos, 0f, default), safe, !safe);
                        }
                    }
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P8S2ImportantPlayers(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "TyrantsUnholyDarkness" => SbExLivingParty(true).Where(p => EwExTank(p.Actor)).Select(p => (p.Actor, true, (bool?)null)),
        "NaturalAlignment" => DtSavUniformStackSpreadImportantPlayers(viewer, p8s2NaStacks, p8s2NaSpreads),
        "LimitlessDesolation" => DtSavUniformStackSpreadImportantPlayers(viewer, [], p8s2LdSpreads),
        "Dominion" => DtSavUniformStackSpreadImportantPlayers(viewer, [], p8s2DominionSpreads),
        _ => [],
    };
}
