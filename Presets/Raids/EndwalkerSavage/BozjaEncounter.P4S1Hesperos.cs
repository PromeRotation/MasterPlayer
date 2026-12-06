using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P4S1Square20 = new RectangleTemplate(20f, 20f);
    private static readonly GeometryTemplate P4S1LightingCenter32 = new RectangleTemplate(32f, 32f);
    private static readonly GeometryTemplate P4S1ShiftSwordCone = new FanTemplate(50f, 120f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P4S1Circle2 = new CircleTemplate(2f);
    private static readonly GeometryTemplate P4S1Circle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P4S1Circle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate P4S1Circle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P4S1Circle8 = new CircleTemplate(8f);

    // ElegantEvisceration
    private int p4s1ElegantNumCasts;

    // SettingTheScene: index 0=Fire, 1=Lightning, 2=Acid, 3=Water; val 0=Unknown, 1=NE, 2=SE, 3=SW, 4=NW
    private readonly int[] p4s1SceneAssignments = new int[4];

    // Pinax
    internal int p4s1PinaxNumFinished;
    private int p4s1PinaxOrder; // 0=Unknown, 1=LUWU, 2=WULU, 3=LFWA, 4=LAWF, 5=WFLA, 6=WALF
    private BozjaActor? p4s1PinaxAcid;
    private BozjaActor? p4s1PinaxFire;
    private BozjaActor? p4s1PinaxWater;
    private BozjaActor? p4s1PinaxLighting;

    // Shift
    private BozjaActor? p4s1ShiftSword;
    private BozjaActor? p4s1ShiftCloak;

    // ElementalBelone
    internal bool p4s1ElementalVisible;
    private int p4s1ElementalSafeElement = -1;
    private readonly List<Vector3> p4s1ElementalExploding = [];

    // VengefulBelone
    private readonly Dictionary<ulong, int> p4s1OrbTargets = [];
    private int p4s1OrbsExploded;
    private readonly int[] p4s1PlayerRuinCount = new int[64];
    private readonly int[] p4s1PlayerActingRole = new int[64];

    // BeloneCoils: 0=Unknown, 1=TankOrHealer, 2=DamageDealer
    private int p4s1CoilsSoaker;
    private readonly List<BozjaActor> p4s1CoilsTowers = [];

    // InversiveChlamys
    private bool p4s1ChlamysAssigned;
    private ulong p4s1ChlamysForbidden;
    private ulong p4s1ChlamysTargets;
    private ulong p4s1ChlamysInAoe;
    internal bool P4S1ChlamysTethersActive => p4s1ChlamysTargets != 0ul;

    // DirectorsBelone
    private bool p4s1DirAssigned;
    private ulong p4s1DirForbidden;
    private ulong p4s1DirTargets;
    private ulong p4s1DirImmune;

    private int PartySlot(ulong entityId) => Party.FirstOrDefault(p => p.EntityId == entityId)?.Slot ?? -1;

    private static int EwSavRole(BozjaActor actor) => actor.Actor.ClassJob switch
    {
        1u or 3u or 19u or 21u or 32u or 37u => 1, // Tank
        6u or 24u or 28u or 33u or 40u => 2, // Healer
        2u or 4u or 20u or 22u or 29u or 30u or 34u or 39u or 41u => 3, // Melee
        5u or 7u or 23u or 25u or 26u or 27u or 31u or 35u or 36u or 38u or 42u => 4, // Ranged
        _ => 0,
    };

    private static bool P4S1InAxisRect(Vector3 p, Vector3 origin, float halfExtent)
        => MathF.Abs(p.X - origin.X) <= halfExtent && MathF.Abs(p.Z - origin.Z) <= halfExtent;

    private int P4S1CornerFromPos(Vector3 pos)
        => pos.X > Center.X
            ? (pos.Z > Center.Z ? 2 : 1)
            : (pos.Z > Center.Z ? 3 : 4);

    private static Vector2 P4S1CornerDir(int corner) => corner switch
    {
        1 => new(+1f, -1f),
        2 => new(+1f, +1f),
        3 => new(-1f, +1f),
        4 => new(-1f, -1f),
        _ => default,
    };

    private static string P4S1ElementName(int element) => element switch
    {
        0 => "Fire",
        1 => "Lightning",
        2 => "Acid",
        3 => "Water",
        _ => element.ToString(),
    };

    private bool P4S1CoilsIsValidSoaker(BozjaActor player) => p4s1CoilsSoaker switch
    {
        1 => EwSavRole(player) is 1 or 2,
        2 => EwSavRole(player) is 3 or 4,
        _ => false,
    };

    private bool P4S1IsOrbLethal(int slot, BozjaActor player, int orbRole)
    {
        var ruinCount = p4s1PlayerRuinCount[slot];
        if (ruinCount >= 2)
            return true;

        var actingRole = p4s1PlayerActingRole[slot];
        if (ruinCount == 1 && actingRole != 0)
            return orbRole != actingRole;

        var playerRole = EwSavRole(player);
        if (playerRole == 4) playerRole = 3; // Ranged maps to Melee
        return orbRole == playerRole;
    }

    private void ClearP4S1()
    {
        ClearP4S1Rule("ElegantEvisceration");
        ClearP4S1Rule("SettingTheScene");
        ClearP4S1Rule("PinaxUptime");
        ClearP4S1Rule("Pinax");
        ClearP4S1Rule("Shift");
        ClearP4S1Rule("ElementalBelone");
        ClearP4S1Rule("VengefulBelone");
        ClearP4S1Rule("BeloneCoils");
        ClearP4S1Rule("InversiveChlamys");
        ClearP4S1Rule("DirectorsBelone");
    }

    private void ClearP4S1Rule(string name)
    {
        switch (name)
        {
            case "ElegantEvisceration":
                p4s1ElegantNumCasts = 0;
                break;
            case "SettingTheScene":
                Array.Clear(p4s1SceneAssignments);
                break;
            case "Pinax":
                p4s1PinaxNumFinished = 0;
                p4s1PinaxOrder = 0;
                p4s1PinaxAcid = p4s1PinaxFire = p4s1PinaxWater = p4s1PinaxLighting = null;
                break;
            case "Shift":
                p4s1ShiftSword = p4s1ShiftCloak = null;
                break;
            case "ElementalBelone":
                p4s1ElementalVisible = false;
                p4s1ElementalSafeElement = -1;
                p4s1ElementalExploding.Clear();
                break;
            case "VengefulBelone":
                p4s1OrbTargets.Clear();
                p4s1OrbsExploded = 0;
                Array.Clear(p4s1PlayerRuinCount);
                Array.Clear(p4s1PlayerActingRole);
                break;
            case "BeloneCoils":
                p4s1CoilsSoaker = 0;
                p4s1CoilsTowers.Clear();
                break;
            case "InversiveChlamys":
                p4s1ChlamysAssigned = false;
                p4s1ChlamysForbidden = p4s1ChlamysTargets = p4s1ChlamysInAoe = 0ul;
                break;
            case "DirectorsBelone":
                p4s1DirAssigned = false;
                p4s1DirForbidden = p4s1DirTargets = p4s1DirImmune = 0ul;
                break;
        }
    }

    private void ReplayP4S1Rule(BozjaRule rule)
    {
        if (rule.Component == "ElementalBelone")
        {
            uint forbiddenCorners = 1u;
            foreach (var actor in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x233Cu && a.ObservedTether.Id == 165u))
                forbiddenCorners |= 1u << P4S1CornerFromPos(actor.Actor.Position);
            var safeCorner = System.Numerics.BitOperations.TrailingZeroCount(~forbiddenCorners);
            p4s1ElementalSafeElement = Array.IndexOf(p4s1SceneAssignments, safeCorner);
        }
        UpdateP4S1();
    }

    private void UpdateP4S1()
    {
        if (EwSavHas("InversiveChlamys"))
        {
            if (!p4s1ChlamysAssigned)
            {
                if (!EwSavHas("BeloneCoils"))
                {
                    p4s1ChlamysForbidden = 0ul;
                    foreach (var (i, player) in SbExLivingParty())
                        if (player.ObservedTether.Id == 165u)
                            p4s1ChlamysForbidden |= 1ul << i;
                    p4s1ChlamysAssigned = true;
                }
                else if (p4s1CoilsSoaker != 0)
                {
                    p4s1ChlamysForbidden = 0ul;
                    foreach (var (i, player) in SbExLivingParty())
                        if (P4S1CoilsIsValidSoaker(player))
                            p4s1ChlamysForbidden |= 1ul << i;
                    p4s1ChlamysAssigned = true;
                }
            }

            p4s1ChlamysTargets = 0ul;
            p4s1ChlamysInAoe = 0ul;
            if (p4s1ChlamysForbidden != 0ul)
            {
                var living = SbExLivingParty().ToArray();
                foreach (var (i, player) in living)
                    if (player.ObservedTether.Id == 89u)
                    {
                        p4s1ChlamysTargets |= 1ul << i;
                        foreach (var (j, other) in living)
                            if (j != i && SbExInCircle(other.Actor.Position, player.Actor.Position, 5f))
                                p4s1ChlamysInAoe |= 1ul << j;
                    }
            }
        }

        if (EwSavHas("DirectorsBelone") && !p4s1DirAssigned)
        {
            if (!EwSavHas("BeloneCoils"))
            {
                p4s1DirForbidden = 0ul;
                foreach (var (i, player) in SbExLivingParty())
                    if (player.ObservedTether.Id == 165u)
                        p4s1DirForbidden |= 1ul << i;
                p4s1DirAssigned = true;
            }
            else if (p4s1CoilsSoaker != 0)
            {
                p4s1DirForbidden = 0ul;
                foreach (var (i, player) in SbExLivingParty())
                    if (P4S1CoilsIsValidSoaker(player))
                        p4s1DirForbidden |= 1ul << i;
                p4s1DirAssigned = true;
            }
        }
    }

    private void P4S1MapEffect(byte index, uint state)
    {
        if (EwSavHas("SettingTheScene") && state == 0x00020001u && index is >= 5 and <= 20)
        {
            var i = index - 5;
            p4s1SceneAssignments[i >> 2] = 1 + (i & 3);
        }
    }

    private void P4S1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Match("VengefulBelone"))
        {
            switch (status.Id)
            {
                case 2056u when gain:
                    p4s1OrbTargets[actor.Actor.Id] = status.Param switch
                    {
                        0x13A => 1,
                        0x13B => 3,
                        0x13C => 2,
                        _ => 0,
                    };
                    break;
                case 2530u:
                    {
                        var slot = PartySlot(actor.Actor.Id);
                        if (slot is >= 0 and < 64)
                            p4s1PlayerRuinCount[slot] = gain ? status.Param : 0;
                        break;
                    }
                case 2925u:
                    {
                        var slot = PartySlot(actor.Actor.Id);
                        if (slot is >= 0 and < 64)
                            p4s1PlayerActingRole[slot] = gain ? 3 : 0;
                        break;
                    }
                case 2926u:
                    {
                        var slot = PartySlot(actor.Actor.Id);
                        if (slot is >= 0 and < 64)
                            p4s1PlayerActingRole[slot] = gain ? 2 : 0;
                        break;
                    }
                case 2927u:
                    {
                        var slot = PartySlot(actor.Actor.Id);
                        if (slot is >= 0 and < 64)
                            p4s1PlayerActingRole[slot] = gain ? 1 : 0;
                        break;
                    }
            }
        }

        if (Match("DirectorsBelone"))
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 64)
            {
                if (status.Id == 2802u)
                {
                    if (gain) p4s1DirTargets |= 1ul << slot;
                    else p4s1DirTargets &= ~(1ul << slot);
                }
                else if (status.Id == 2803u)
                {
                    if (gain) p4s1DirImmune |= 1ul << slot;
                    else p4s1DirImmune &= ~(1ul << slot);
                }
            }
        }
    }

    private bool StartP4S1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "SettingTheScene":
                {
                    int elem = spell.ActionId switch
                    {
                        27092u => 2,
                        27093u => 0,
                        27094u => 3,
                        27095u => 1,
                        _ => -1,
                    };
                    if (elem >= 0)
                        p4s1SceneAssignments[elem] = P4S1CornerFromPos(actor.Actor.Position);
                    return true;
                }
            case "Pinax":
                switch (spell.ActionId)
                {
                    case 27092u:
                        p4s1PinaxAcid = actor;
                        if (p4s1PinaxOrder == 2) p4s1PinaxOrder = 6;
                        else if (p4s1PinaxOrder == 1) p4s1PinaxOrder = 4;
                        break;
                    case 27093u:
                        p4s1PinaxFire = actor;
                        if (p4s1PinaxOrder == 2) p4s1PinaxOrder = 5;
                        else if (p4s1PinaxOrder == 1) p4s1PinaxOrder = 3;
                        break;
                    case 27094u:
                        p4s1PinaxWater = actor;
                        if (p4s1PinaxOrder == 0) p4s1PinaxOrder = 2;
                        break;
                    case 27095u:
                        p4s1PinaxLighting = actor;
                        if (p4s1PinaxOrder == 0) p4s1PinaxOrder = 1;
                        break;
                }
                return true;
            case "Shift":
                if (spell.ActionId == 27137u) p4s1ShiftCloak = actor;
                else if (spell.ActionId == 27142u) p4s1ShiftSword = actor;
                return true;
            case "ElementalBelone":
                if (spell.ActionId is 27129u or 27130u or 27131u or 27132u)
                    p4s1ElementalExploding.Add(actor.Actor.Position);
                return true;
            case "BeloneCoils":
                if (spell.ActionId is 27102u or 27103u)
                {
                    p4s1CoilsTowers.Add(actor);
                    p4s1CoilsSoaker = spell.ActionId == 27102u ? 2 : 1;
                }
                return true;
            default:
                return false;
        }
    }

    private bool FinishP4S1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Pinax":
                switch (spell.ActionId)
                {
                    case 27092u:
                        p4s1PinaxAcid = null;
                        ++p4s1PinaxNumFinished;
                        break;
                    case 27093u:
                        p4s1PinaxFire = null;
                        ++p4s1PinaxNumFinished;
                        break;
                    case 27094u:
                        p4s1PinaxWater = null;
                        ++p4s1PinaxNumFinished;
                        break;
                    case 27095u:
                        p4s1PinaxLighting = null;
                        ++p4s1PinaxNumFinished;
                        break;
                }
                return true;
            case "Shift":
                if (spell.ActionId == 27137u) p4s1ShiftCloak = null;
                else if (spell.ActionId == 27142u) p4s1ShiftSword = null;
                return true;
            case "BeloneCoils":
                if (spell.ActionId is 27102u or 27103u)
                {
                    p4s1CoilsTowers.Remove(actor);
                    if (p4s1CoilsTowers.Count == 0)
                        p4s1CoilsSoaker = 0;
                }
                return true;
            default:
                return false;
        }
    }

    private void P4S1Effect(BozjaActor caster, uint action)
    {
        if (action == 26649u && EwSavHas("ElegantEvisceration"))
            ++p4s1ElegantNumCasts;
        if (action is 27098u or 27099u or 27100u && EwSavHas("VengefulBelone"))
        {
            p4s1OrbTargets[caster.Actor.Id] = 0;
            ++p4s1OrbsExploded;
        }
        if (action is 27112u or 27113u && EwSavHas("DirectorsBelone"))
            p4s1DirForbidden = 0ul;
    }

    private IEnumerable<BozjaAoe> P4S1Visible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Pinax":
                if (p4s1PinaxAcid != null)
                    yield return new(SbExMakeCast(rule, p4s1PinaxAcid, P4S1Square20, p4s1PinaxAcid.Actor.Position, 0f, default), true);
                if (p4s1PinaxFire != null)
                    yield return new(SbExMakeCast(rule, p4s1PinaxFire, P4S1Square20, p4s1PinaxFire.Actor.Position, 0f, default), true);
                if (p4s1PinaxWater != null)
                    yield return new(SbExMakeCast(rule, p4s1PinaxWater, P4S1Square20, p4s1PinaxWater.Actor.Position, 0f, default), true);
                if (p4s1PinaxLighting != null)
                {
                    yield return new(SbExMakeCast(rule, p4s1PinaxLighting, P4S1Square20, p4s1PinaxLighting.Actor.Position, 0f, default), true);
                    yield return new(SbExMakeCast(rule, p4s1PinaxLighting, P4S1LightingCenter32, Center, 0f, default), true);
                }
                yield break;
            case "Shift":
                if (p4s1ShiftSword != null)
                {
                    var rot = p4s1ShiftSword.Actor.Rotation;
                    var act = p4s1ShiftSword.Cast != null ? Activation(p4s1ShiftSword) : default;
                    yield return new(SbExMakeCast(rule, p4s1ShiftSword, P4S1ShiftSwordCone, p4s1ShiftSword.Actor.Position, rot, act), true);
                }
                yield break;
            case "ElementalBelone":
                if (p4s1ElementalVisible && p4s1ElementalSafeElement >= 0)
                {
                    var safeCorner = p4s1SceneAssignments[p4s1ElementalSafeElement];
                    if (safeCorner != 0 && Primary != null)
                    {
                        var d = P4S1CornerDir(safeCorner);
                        var p = Center + new Vector3(10f * d.X, 0f, 10f * d.Y);
                        yield return new(SbExMakeCast(rule, Primary, P4S1Square20, p, 0f, default), false, SafeColor: true);
                    }
                }
                if (Primary != null)
                    foreach (var p in p4s1ElementalExploding)
                        yield return new(SbExMakeCast(rule, Primary, P4S1Square20, p, 0f, default), true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P4S1Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        if (slot < 0) yield break;

        switch (rule.Component)
        {
            case "Pinax":
                if (p4s1PinaxAcid != null)
                {
                    if (P4S1InAxisRect(viewer.Actor.Position, p4s1PinaxAcid.Actor.Position, 10f))
                        yield return new("GTFO from acid square!", true);
                    yield return new("Spread!", SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)));
                }
                if (p4s1PinaxFire != null)
                {
                    if (P4S1InAxisRect(viewer.Actor.Position, p4s1PinaxFire.Actor.Position, 10f))
                        yield return new("GTFO from fire square!", true);
                    var healerCount = SbExLivingParty().Count(x => EwSavRole(x.Actor) == 2 && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 6f));
                    yield return new("Stack in fours!", healerCount != 1);
                }
                if (p4s1PinaxWater != null)
                {
                    if (P4S1InAxisRect(viewer.Actor.Position, p4s1PinaxWater.Actor.Position, 10f))
                        yield return new("GTFO from water square!", true);
                    if (!Arena.Contains(P1SAwayFromSource(viewer.Actor.Position, Center, 13f), 0f))
                        yield return new("About to be knocked into wall!", true);
                }
                if (p4s1PinaxLighting != null)
                {
                    if (P4S1InAxisRect(viewer.Actor.Position, p4s1PinaxLighting.Actor.Position, 10f))
                        yield return new("GTFO from lighting square!", true);
                    yield return new("GTFO from center!", P4S1InAxisRect(viewer.Actor.Position, Center, 16f));
                }
                yield break;
            case "Shift":
                {
                    if (p4s1ShiftSword != null && SbExConeCheck(viewer.Actor.Position, p4s1ShiftSword.Actor.Position, 50f, p4s1ShiftSword.Actor.Rotation, 60f * MathConstants.DegToRad))
                        yield return new("GTFO from sword!", true);
                    else if (p4s1ShiftCloak != null && !Arena.Contains(P1SAwayFromSource(viewer.Actor.Position, p4s1ShiftCloak.Actor.Position, 30f), 0f))
                        yield return new("About to be knocked into wall!", true);
                    yield break;
                }
            case "ElementalBelone":
                if (p4s1ElementalExploding.Any(p => P4S1InAxisRect(viewer.Actor.Position, p, 10f)))
                    yield return new("GTFO from exploding square", true);
                yield break;
            case "VengefulBelone":
                if (p4s1OrbTargets.Count == 0 || p4s1OrbsExploded == p4s1OrbTargets.Count)
                    yield break;
                {
                    var ruin = p4s1PlayerRuinCount[slot];
                    if (ruin > 2 || (ruin == 2 && p4s1PlayerActingRole[slot] != 0))
                        yield return new("Failed orbs...", true);
                    if (Actors.Values.Any(orb => !orb.Destroyed && orb.Actor.Oid == 0x35FFu
                        && P4S1IsOrbLethal(slot, viewer, p4s1OrbTargets.GetValueOrDefault(orb.Actor.Id, 0))
                        && SbExInCircle(viewer.Actor.Position, orb.Actor.Position, 8f)))
                        yield return new("GTFO from wrong orb!", true);
                    if (ruin < 2)
                        yield return new($"Pop next orb {ruin + 1}/2!", false);
                    else if (ruin == 2 && p4s1PlayerActingRole[slot] == 0)
                        yield return new("Avoid orbs", false);
                    yield break;
                }
            case "InversiveChlamys":
                if (p4s1ChlamysForbidden == 0ul) yield break;
                if ((p4s1ChlamysForbidden & (1ul << slot)) == 0ul)
                {
                    if (p4s1ChlamysTargets == 0ul)
                        yield return new("Tethers: prepare to intercept", false);
                    else if ((p4s1ChlamysTargets & (1ul << slot)) == 0ul)
                        yield return new("Tethers: intercept!", true);
                    else if (SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("Tethers: GTFO from others!", true);
                    else
                        yield return new("Tethers: OK", false);
                }
                else
                {
                    if (p4s1ChlamysTargets == 0ul)
                        yield return new("Tethers: prepare to pass", false);
                    else if ((p4s1ChlamysTargets & (1ul << slot)) != 0ul)
                        yield return new("Tethers: pass!", true);
                    else if ((p4s1ChlamysInAoe & (1ul << slot)) != 0ul)
                        yield return new("Tethers: GTFO from aoe!", true);
                    else
                        yield return new("Tethers: avoid", false);
                }
                yield break;
            case "DirectorsBelone":
                if (p4s1DirForbidden == 0ul) yield break;
                if ((p4s1DirForbidden & (1ul << slot)) == 0ul)
                {
                    if (p4s1DirTargets == 0ul)
                        yield return new("Debuffs: spread and prepare to handle!", SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 3f)));
                    else if ((p4s1DirImmune & (1ul << slot)) != 0ul)
                        yield return new("Debuffs: failed to handle", true);
                    else if ((p4s1DirTargets & (1ul << slot)) != 0ul)
                        yield return new("Debuffs: OK", false);
                    else
                        yield return new("Debuffs: grab!", true);
                }
                else
                {
                    if (p4s1DirTargets == 0ul)
                        yield return new("Debuffs: stack and prepare to pass!", SbExLivingParty().Any(x => x.Slot != slot && (p4s1DirForbidden & (1ul << x.Slot)) != 0ul && !SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 3f)));
                    else if ((p4s1DirTargets & (1ul << slot)) != 0ul)
                        yield return new("Debuffs: pass!", true);
                    else
                        yield return new("Debuffs: avoid", false);
                }
                yield break;
            case "BeloneCoils":
                if (p4s1CoilsSoaker == 0) yield break;
                {
                    var isSoaking = p4s1CoilsTowers.Any(t => SbExInCircle(viewer.Actor.Position, t.Actor.Position, 4f));
                    if (P4S1CoilsIsValidSoaker(viewer))
                        yield return new("Soak the tower", !isSoaking);
                    else
                        yield return new("GTFO from tower", isSoaking);
                    yield break;
                }
        }
    }

    private IEnumerable<string> P4S1GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Pinax":
                yield return "Pinax order: " + p4s1PinaxOrder switch
                {
                    1 => "Lightning - ??? - Water - ???",
                    2 => "Water - ??? - Lightning - ???",
                    3 => "Lightning - Fire - Water - Acid",
                    4 => "Lightning - Acid - Water - Fire",
                    5 => "Water - Fire - Lightning - Acid",
                    6 => "Water - Acid - Lightning - Fire",
                    _ => "???",
                };
                yield break;
            case "ElementalBelone":
                if (p4s1ElementalSafeElement >= 0)
                    yield return $"Safe square: {P4S1ElementName(p4s1ElementalSafeElement)}";
                yield break;
            case "InversiveChlamys":
                {
                    var forbidden = PartyMemberInMask(p4s1ChlamysForbidden);
                    if (forbidden != null)
                        yield return $"Intercept: {(EwSavRole(forbidden) is 1 or 2 ? "DD" : "Tanks/Healers")}";
                    yield break;
                }
            case "DirectorsBelone":
                {
                    var forbidden = PartyMemberInMask(p4s1DirForbidden);
                    if (forbidden != null)
                        yield return $"Stack: {(EwSavRole(forbidden) is 1 or 2 ? "Tanks/Healers" : "DD")}";
                    yield break;
                }
        }
    }

    private BozjaActor? PartyMemberInMask(ulong mask)
    {
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if ((mask & (1ul << member.Slot)) != 0ul && Actors.TryGetValue(member.EntityId, out var a) && !a.Destroyed && !a.Actor.Dead)
                return a;
        return null;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P4S1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "PinaxUptime":
                if (EwSavRole(viewer) == 1 && Primary != null)
                {
                    var doubleOffset = P4S1CornerDir(p4s1SceneAssignments[0]) + P4S1CornerDir(p4s1SceneAssignments[1]);
                    if (doubleOffset != default)
                        yield return (SbExMakeCast(rule, Primary, P4S1Circle2, Center + new Vector3(9f * doubleOffset.X, 0f, 9f * doubleOffset.Y), 0f, default), true, false);
                }
                yield break;
            case "Pinax":
                if (p4s1PinaxAcid != null)
                    yield return (SbExMakeCast(rule, viewer, P4S1Circle5, viewer.Actor.Position, 0f, default), false, true);
                if (p4s1PinaxFire != null)
                    foreach (var (_, player) in SbExLivingParty())
                        if (EwSavRole(player) == 2)
                            yield return (SbExMakeCast(rule, player, P4S1Circle6, player.Actor.Position, 0f, default), false, true);
                yield break;
            case "Shift":
                if (p4s1ShiftCloak != null)
                    yield return (SbExMakeCast(rule, p4s1ShiftCloak, P4S1Circle5, p4s1ShiftCloak.Actor.Position, 0f, default), true, false);
                yield break;
            case "VengefulBelone":
                if (p4s1OrbTargets.Count == 0 || p4s1OrbsExploded == p4s1OrbTargets.Count) yield break;
                foreach (var orb in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x35FFu).OrderBy(a => a.BirthOrder))
                {
                    var orbRole = p4s1OrbTargets.GetValueOrDefault(orb.Actor.Id, 0);
                    if (orbRole == 0) continue;
                    int good = 0, bad = 0;
                    foreach (var (i, player) in SbExLivingParty())
                        if (SbExInCircle(player.Actor.Position, orb.Actor.Position, 8f))
                        {
                            if (P4S1IsOrbLethal(i, player, orbRole)) ++bad;
                            else ++good;
                        }
                    var safe = good == 2 && bad == 0;
                    yield return (SbExMakeCast(rule, orb, P4S1Circle8, orb.Actor.Position, 0f, default), safe, !safe);
                }
                yield break;
            case "InversiveChlamys":
                if (p4s1ChlamysTargets == 0ul) yield break;
                foreach (var (_, player) in SbExLivingParty())
                    if (player.ObservedTether.Id == 89u)
                        yield return (SbExMakeCast(rule, player, P4S1Circle5, player.Actor.Position, 0f, default), false, true);
                yield break;
            case "BeloneCoils":
                if (p4s1CoilsSoaker == 0) yield break;
                {
                    var valid = P4S1CoilsIsValidSoaker(viewer);
                    foreach (var tower in p4s1CoilsTowers)
                        yield return (SbExMakeCast(rule, tower, P4S1Circle4, tower.Actor.Position, 0f, default), valid, !valid);
                    yield break;
                }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P4S1ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Pinax":
                if (p4s1PinaxWater != null)
                {
                    var adjPos = P1SAwayFromSource(viewer.Actor.Position, Center, 13f);
                    if (adjPos != viewer.Actor.Position)
                        yield return (viewer.Actor.Position, adjPos, false, true);
                }
                yield break;
            case "Shift":
                if (p4s1ShiftCloak != null)
                {
                    var adjPos = P1SAwayFromSource(viewer.Actor.Position, p4s1ShiftCloak.Actor.Position, 30f);
                    if (adjPos != viewer.Actor.Position)
                        yield return (viewer.Actor.Position, adjPos, false, true);
                }
                yield break;
            case "VengefulBelone":
                if (p4s1OrbTargets.Count == 0 || p4s1OrbsExploded == p4s1OrbTargets.Count) yield break;
                foreach (var orb in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x35FFu).OrderBy(a => a.BirthOrder))
                {
                    if (p4s1OrbTargets.GetValueOrDefault(orb.Actor.Id, 0) == 0) continue;
                    if (Actors.GetValueOrDefault(orb.ObservedTether.Target) is { Destroyed: false } target)
                        yield return (orb.Actor.Position, target.Actor.Position, false, true);
                }
                yield break;
            case "InversiveChlamys":
                if (p4s1ChlamysTargets == 0ul || Primary == null) yield break;
                {
                    var failing = p4s1ChlamysForbidden & p4s1ChlamysTargets;
                    foreach (var (i, player) in SbExLivingParty())
                        if (player.ObservedTether.Id == 89u)
                        {
                            var isFail = (failing & (1ul << i)) != 0ul;
                            yield return (player.Actor.Position, Primary.Actor.Position, !isFail, isFail);
                        }
                    yield break;
                }
        }
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Danger)> P4S1ForegroundProjectedActors(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Pinax":
                if (p4s1PinaxWater != null)
                {
                    var adjPos = P1SAwayFromSource(viewer.Actor.Position, Center, 13f);
                    if (adjPos != viewer.Actor.Position)
                        yield return (adjPos, viewer.Actor.Rotation, true);
                }
                yield break;
            case "Shift":
                if (p4s1ShiftCloak != null)
                {
                    var adjPos = P1SAwayFromSource(viewer.Actor.Position, p4s1ShiftCloak.Actor.Position, 30f);
                    if (adjPos != viewer.Actor.Position)
                        yield return (adjPos, viewer.Actor.Rotation, true);
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P4S1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Pinax":
                if (p4s1PinaxAcid != null)
                    foreach (var (_, player) in SbExLivingParty())
                        if (!ReferenceEquals(player, viewer))
                            yield return (player, false, SbExInCircle(player.Actor.Position, viewer.Actor.Position, 5f) ? true : (bool?)null);
                if (p4s1PinaxFire != null)
                    foreach (var (_, player) in SbExLivingParty())
                        yield return (player, EwSavRole(player) == 2, null);
                yield break;
            case "VengefulBelone":
                if (p4s1OrbTargets.Count == 0 || p4s1OrbsExploded == p4s1OrbTargets.Count) yield break;
                {
                    var orbs = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x35FFu).ToArray();
                    foreach (var (i, player) in SbExLivingParty())
                    {
                        var nearLethal = orbs.Any(orb => P4S1IsOrbLethal(i, player, p4s1OrbTargets.GetValueOrDefault(orb.Actor.Id, 0))
                            && SbExInCircle(player.Actor.Position, orb.Actor.Position, 8f));
                        yield return (player, false, nearLethal ? true : (bool?)null);
                    }
                    yield break;
                }
            case "InversiveChlamys":
                if (p4s1ChlamysTargets == 0ul) yield break;
                {
                    var failing = p4s1ChlamysForbidden & p4s1ChlamysTargets;
                    foreach (var (i, player) in SbExLivingParty())
                    {
                        var isFail = (failing & (1ul << i)) != 0ul;
                        var inAoe = (p4s1ChlamysInAoe & (1ul << i)) != 0ul;
                        yield return (player, isFail, !isFail && inAoe ? true : (bool?)null);
                    }
                    yield break;
                }
            case "DirectorsBelone":
                if (p4s1DirTargets == 0ul) yield break;
                {
                    var failing = p4s1DirForbidden & p4s1DirTargets;
                    foreach (var (i, player) in SbExLivingParty())
                        yield return (player, (failing & (1ul << i)) != 0ul, null);
                    yield break;
                }
        }
    }
}
