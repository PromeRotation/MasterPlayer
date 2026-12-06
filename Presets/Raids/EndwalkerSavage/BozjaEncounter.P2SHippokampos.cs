using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P2SCataractBoss = new RectangleTemplate(100f, 100f);
    private static readonly GeometryTemplate P2SCataractHeadFront = new RectangleTemplate(100f, 50f);
    private static readonly GeometryTemplate P2SCoherenceRay = new RayRectangleTemplate(-3f, 3f, 50f);
    private static readonly GeometryTemplate P2SDissociationRect = new RayRectangleTemplate(-10f, 10f, 50f);
    private static readonly GeometryTemplate P2SFlowRect = new RayRectangleTemplate(-2.5f, 2.5f, 50f);
    private static readonly GeometryTemplate P2SFloodCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P2SBubblingCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P2SAvariceTidesCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate P2SHarmaSpotCircle = new CircleTemplate(1f);

    // SewageDeluge
    private int p2sDelugeFloodedIndex;
    private int p2sDelugeSeenEvents;
    private bool p2sDelugeAoeActive;
    private DateTime p2sDelugeActivation;
    private ClipperPolygon p2sDelugeHazardPoly = ClipperPolygon.Empty;

    // DoubledImpact
    private readonly DtSavSharedTbState p2sDoubledImpact = new();

    // Cataract
    private bool p2sCataractWinged;

    // ChannelingFlow
    internal int p2sFlowStunned;
    private readonly (Vector2 Dir, DateTime Expire)[] p2sFlowArrows = new (Vector2, DateTime)[8];

    // Coherence
    internal int p2sCoherenceNumCasts;
    private BozjaActor? p2sCoherenceTetherTarget;
    private BozjaActor? p2sCoherenceRayTarget;
    private float p2sCoherenceRayDir;
    private ulong p2sCoherenceInRay;

    // Dissociation
    private bool p2sDissociationActive;

    // KampeosHarma
    internal int p2sHarmaNumCasts;
    private Vector3 p2sHarmaStartingOffset;
    private readonly int[] p2sHarmaOrder = new int[8];

    // OminousBubbling
    internal int p2sBubblingNumCasts;

    // PredatoryAvarice
    private uint p2sAvariceTides;
    private uint p2sAvariceDepths;
    private uint p2sAvariceInTides;
    private uint p2sAvariceInDepths;
    internal bool P2SAvariceActive => (p2sAvariceTides | p2sAvariceDepths) != 0u;

    // TaintedFlood
    internal int p2sFloodNumCasts;
    private ulong p2sFloodIgnored;

    // SewageEruption
    internal int p2sEruptionNumCasts;

    private void ClearP2S()
    {
        ClearP2SRule("SewageDeluge");
        ClearP2SRule("DoubledImpact");
        ClearP2SRule("Cataract");
        ClearP2SRule("ChannelingFlow");
        ClearP2SRule("Coherence");
        ClearP2SRule("Dissociation");
        ClearP2SRule("KampeosHarma");
        ClearP2SRule("OminousBubbling");
        ClearP2SRule("PredatoryAvarice");
        ClearP2SRule("TaintedFlood");
        ClearP2SRule("SewageEruption");
    }

    private void ClearP2SRule(string name)
    {
        switch (name)
        {
            case "SewageDeluge":
                p2sDelugeFloodedIndex = 0;
                p2sDelugeSeenEvents = 0;
                p2sDelugeAoeActive = false;
                p2sDelugeActivation = default;
                p2sDelugeHazardPoly = ClipperPolygon.Empty;
                if (IsP2SHippokampos)
                {
                    Arena = EndwalkerSavageCatalog.P2SDefaultArena;
                    ewSavSampleRadius = 22.5f;
                }
                break;
            case "DoubledImpact":
                p2sDoubledImpact.Clear();
                break;
            case "Cataract":
                p2sCataractWinged = false;
                break;
            case "ChannelingFlow":
                p2sFlowStunned = 0;
                Array.Clear(p2sFlowArrows);
                break;
            case "Coherence":
                p2sCoherenceNumCasts = 0;
                p2sCoherenceTetherTarget = p2sCoherenceRayTarget = null;
                p2sCoherenceRayDir = 0f;
                p2sCoherenceInRay = 0ul;
                break;
            case "Dissociation":
                p2sDissociationActive = false;
                break;
            case "KampeosHarma":
                p2sHarmaNumCasts = 0;
                p2sHarmaStartingOffset = default;
                Array.Clear(p2sHarmaOrder);
                break;
            case "OminousBubbling":
                p2sBubblingNumCasts = 0;
                break;
            case "PredatoryAvarice":
                p2sAvariceTides = p2sAvariceDepths = p2sAvariceInTides = p2sAvariceInDepths = 0u;
                break;
            case "TaintedFlood":
                p2sFloodNumCasts = 0;
                p2sFloodIgnored = 0ul;
                break;
            case "SewageEruption":
                p2sEruptionNumCasts = 0;
                break;
        }
    }

    private void ReplayP2SRule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Cataract":
                p2sCataractWinged = Primary?.Cast?.ActionId == 26648u;
                break;
            case "Dissociation":
                p2sDissociationActive = true;
                break;
            case "TaintedFlood":
                if (EwSavHas("ChannelingFlow"))
                {
                    p2sFloodIgnored = 0ul;
                    foreach (var (slot, _) in SbExLivingParty())
                        if (slot is >= 0 and < 8 && P2SFlowSlotActive(slot))
                            p2sFloodIgnored |= 1UL << slot;
                }
                break;
        }
    }

    private bool P2SFlowSlotActive(int slot)
    {
        if (slot is < 0 or >= 8) return false;
        var (dir, expire) = p2sFlowArrows[slot];
        return dir != Vector2.Zero && (expire - Now).TotalSeconds < 13d;
    }

    private void UpdateP2S()
    {
        if (EwSavHas("Coherence"))
        {
            p2sCoherenceInRay = 0ul;
            p2sCoherenceRayTarget = Primary == null ? null : SbExLivingParty()
                .Where(x => !ReferenceEquals(x.Actor, p2sCoherenceTetherTarget))
                .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position))
                .Select(x => x.Actor).FirstOrDefault();
            if (p2sCoherenceRayTarget != null && Primary != null)
            {
                var off = p2sCoherenceRayTarget.Actor.Position - Primary.Actor.Position;
                p2sCoherenceRayDir = SbExAngleFromDirection(off.X, off.Z);
                var (sin, cos) = EwExDir(p2sCoherenceRayDir);
                foreach (var (slot, player) in SbExLivingParty())
                    if (slot is >= 0 and < 64 && SbExRectCheck(player.Actor.Position, Primary.Actor.Position, sin, cos, 50f, 0f, 3f))
                        p2sCoherenceInRay |= 1UL << slot;
            }
        }

        if (EwSavHas("PredatoryAvarice"))
        {
            p2sAvariceInTides = p2sAvariceInDepths = 0u;
            if (P2SAvariceActive)
            {
                var living = SbExLivingParty().Where(x => x.Slot is >= 0 and < 8).ToArray();
                foreach (var (i, player) in living)
                {
                    var bit = 1u << i;
                    if ((p2sAvariceTides & bit) != 0u)
                    {
                        foreach (var (j, other) in living)
                            if (j != i && SbExInCircle(other.Actor.Position, player.Actor.Position, 10f))
                                p2sAvariceInTides |= 1u << j;
                    }
                    else if ((p2sAvariceDepths & bit) != 0u)
                    {
                        foreach (var (j, other) in living)
                            if (j != i && SbExInCircle(other.Actor.Position, player.Actor.Position, 6f))
                                p2sAvariceInDepths |= 1u << j;
                    }
                }
            }
        }
    }

    private void P2SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("SewageDeluge")) return;
        switch (state)
        {
            case 0x00200010u:
                if (index is > 0 and < 5)
                {
                    p2sDelugeFloodedIndex = index;
                    ++p2sDelugeSeenEvents;
                }
                else if (index == 0)
                {
                    ++p2sDelugeSeenEvents;
                }
                if (p2sDelugeSeenEvents > 1)
                {
                    (_, _, _, p2sDelugeHazardPoly) = EndwalkerSavageCatalog.BuildP2SDelugeGeometry(p2sDelugeFloodedIndex);
                    p2sDelugeActivation = Now.AddSeconds(7.9d);
                    p2sDelugeAoeActive = true;
                }
                break;
            case 0x00020001u:
                p2sDelugeAoeActive = false;
                var (boundsArena, _, boundsRadius, _) = EndwalkerSavageCatalog.BuildP2SDelugeGeometry(p2sDelugeFloodedIndex);
                Arena = boundsArena;
                ewSavSampleRadius = boundsRadius;
                break;
            case 0x00080004u:
                Arena = EndwalkerSavageCatalog.P2SDefaultArena;
                ewSavSampleRadius = 22.5f;
                if (index is > 0 and < 5)
                {
                    p2sDelugeSeenEvents = 0;
                    p2sDelugeFloodedIndex = 0;
                }
                break;
        }
    }

    private void P2SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Match("ChannelingFlow"))
        {
            var slot = SbExSlot(actor);
            switch (status.Id)
            {
                case 2770u: if (slot is >= 0 and < 8) p2sFlowArrows[slot] = gain ? (new(0f, -1f), status.ExpiresAt) : default; break;
                case 2771u: if (slot is >= 0 and < 8) p2sFlowArrows[slot] = gain ? (new(0f, +1f), status.ExpiresAt) : default; break;
                case 2772u: if (slot is >= 0 and < 8) p2sFlowArrows[slot] = gain ? (new(-1f, 0f), status.ExpiresAt) : default; break;
                case 2773u: if (slot is >= 0 and < 8) p2sFlowArrows[slot] = gain ? (new(+1f, 0f), status.ExpiresAt) : default; break;
                case 2656u: p2sFlowStunned += gain ? 1 : -1; break;
            }
        }
        if (Match("PredatoryAvarice"))
        {
            var slot = SbExSlot(actor);
            if (slot is < 0 or >= 8) return;
            var bit = 1u << slot;
            if (status.Id == 2768u) { if (gain) p2sAvariceTides |= bit; else p2sAvariceTides &= ~bit; }
            else if (status.Id == 2769u) { if (gain) p2sAvariceDepths |= bit; else p2sAvariceDepths &= ~bit; }
        }
    }

    private void P2SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("KampeosHarma") && icon is >= 145u and <= 152u && Primary != null)
        {
            p2sHarmaStartingOffset = Primary.Actor.Position - Center;
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 8) p2sHarmaOrder[slot] = (int)(icon - 144u);
        }
    }

    private void P2STether((uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if (EwSavHas("Coherence") && (onlyRule == null || onlyRule.Component == "Coherence") && tether.Id == 84u)
            p2sCoherenceTetherTarget = Actors.GetValueOrDefault(tether.Target);
    }

    private bool StartP2S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "DoubledImpact" && spell.ActionId == 26674u)
        {
            p2sDoubledImpact.Source = actor;
            p2sDoubledImpact.Target = Actors.GetValueOrDefault(spell.TargetId);
            p2sDoubledImpact.Activation = Activation(actor);
            return true;
        }
        return false;
    }

    private bool FinishP2S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "DoubledImpact" && spell.ActionId == 26674u)
        {
            p2sDoubledImpact.Source = p2sDoubledImpact.Target = null;
            return true;
        }
        if (rule.Component == "Dissociation" && actor.Actor.Oid == 0x386Au && spell.ActionId == 26670u)
        {
            p2sDissociationActive = false;
            return true;
        }
        return false;
    }

    private void P2SEffect(uint action)
    {
        if (action == 26674u && EwSavHas("DoubledImpact")) ++p2sDoubledImpact.NumCasts;
        if (action == 26652u && EwSavHas("Coherence")) ++p2sCoherenceNumCasts;
        if (action == 26660u && EwSavHas("KampeosHarma")) ++p2sHarmaNumCasts;
        if (action == 26667u && EwSavHas("OminousBubbling")) ++p2sBubblingNumCasts;
        if (action == 26680u && EwSavHas("TaintedFlood")) ++p2sFloodNumCasts;
        if (action == 26673u && EwSavHas("SewageEruption")) ++p2sEruptionNumCasts;
    }

    private BozjaActor? P2SEnemyFirst(uint oid)
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).OrderBy(a => a.BirthOrder).FirstOrDefault();

    private IEnumerable<BozjaAoe> P2SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SewageDeluge":
                if (p2sDelugeAoeActive && !p2sDelugeHazardPoly.IsEmpty)
                    yield return new(SbExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(p2sDelugeHazardPoly, Center), Center, 0f, p2sDelugeActivation), false, true);
                yield break;
            case "DoubledImpact":
                foreach (var a in DtSavSharedTbVisible(viewer, rule, p2sDoubledImpact, 6f)) yield return a;
                yield break;
            case "Cataract":
                if (Primary != null)
                    yield return new(SbExMakeCast(rule, Primary, P2SCataractBoss, Primary.Actor.Position, Primary.Actor.Rotation, default), false, false);
                if (P2SEnemyFirst(0x359Cu) is { } cHead)
                {
                    var rot = cHead.Actor.Rotation + (p2sCataractWinged ? MathF.PI : 0f);
                    var (sin, cos) = EwExDir(rot);
                    yield return new(SbExMakeCast(rule, cHead, P2SCataractHeadFront, cHead.Actor.Position + new Vector3(25f * sin, 0f, 25f * cos), rot, default), false, false);
                }
                yield break;
            case "ChannelingFlow":
                foreach (var (slot, player) in SbExLivingParty())
                    if (P2SFlowSlotActive(slot))
                    {
                        var dir = p2sFlowArrows[slot].Dir;
                        yield return new(SbExMakeCast(rule, player, P2SFlowRect, player.Actor.Position, SbExAngleFromDirection(dir.X, dir.Y), default), false, false);
                    }
                yield break;
            case "Coherence":
                if (p2sCoherenceRayTarget != null && Primary != null)
                    yield return new(SbExMakeCast(rule, Primary, P2SCoherenceRay, Primary.Actor.Position, p2sCoherenceRayDir, default), false, false);
                yield break;
            case "Dissociation":
                if (p2sDissociationActive && P2SEnemyFirst(0x386Au) is { } dHead && !Arena.Contains(dHead.Actor.Position, 0f))
                    yield return new(SbExMakeCast(rule, dHead, P2SDissociationRect, dHead.Actor.Position, dHead.Actor.Rotation, default), false, false);
                yield break;
        }
    }

    private Vector3? P2SHarmaSafeZone(int slot)
    {
        if (slot is < 0 or >= 8) return null;
        var casts = EwSavCount("KampeosHarma");
        return p2sHarmaOrder[slot] switch
        {
            1 => Center + (casts < 1 ? -1.2f : -1.4f) * p2sHarmaStartingOffset,
            2 => Center + (casts < 2 ? +1.2f : +1.4f) * p2sHarmaStartingOffset,
            3 => Center + (casts < 1 ? -1.4f : -1.2f) * p2sHarmaStartingOffset,
            4 => Center + (casts < 2 ? +1.4f : +1.2f) * p2sHarmaStartingOffset,
            _ => null,
        };
    }

    private IEnumerable<BozjaHint> P2SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DoubledImpact":
                foreach (var h in DtSavSharedTbHints(viewer, p2sDoubledImpact, 6f)) yield return h;
                yield break;
            case "Cataract":
                var hitBoss = Primary != null && SbExRectCheck(viewer.Actor.Position, Primary.Actor.Position, EwExDir(Primary.Actor.Rotation).Sin, EwExDir(Primary.Actor.Rotation).Cos, 50f, 50f, 7.5f);
                var hitHead = P2SEnemyFirst(0x359Cu) is { } cHead && SbExRectCheck(viewer.Actor.Position, cHead.Actor.Position,
                    EwExDir(cHead.Actor.Rotation).Sin,
                    EwExDir(cHead.Actor.Rotation).Cos, 50f, 0f, 50f);
                if (hitBoss || hitHead) yield return new("GTFO from cataract!", true);
                yield break;
            case "ChannelingFlow":
            {
                BozjaActor? partner = null;
                if (P2SFlowSlotActive(slot))
                {
                    int numPartners = 0, numClipped = 0;
                    var myDir = p2sFlowArrows[slot].Dir;
                    var partnerDir = -myDir;
                    var minDist = 50f;
                    foreach (var (otherSlot, other) in SbExLivingParty())
                    {
                        if (otherSlot == slot) continue;
                        if (!SbExRectCheck(other.Actor.Position, viewer.Actor.Position, myDir.X, myDir.Y, 50f, 0f, 2.5f)) continue;
                        if (otherSlot is >= 0 and < 8 && p2sFlowArrows[otherSlot].Dir == partnerDir)
                        {
                            var d = partnerDir.X * (viewer.Actor.Position.X - other.Actor.Position.X)
                                + partnerDir.Y * (viewer.Actor.Position.Z - other.Actor.Position.Z);
                            minDist = MathF.Min(minDist, d);
                            ++numPartners;
                            partner = other;
                        }
                        else ++numClipped;
                    }
                    if (numPartners == 0) yield return new("Aim to hit partner!", true);
                    if (numPartners > 1 || numClipped > 0) yield return new("Avoid clipping irrelevant players!", true);
                    if (minDist < 20f) yield return new("Too close to partner!", true);
                }
                foreach (var (s, p) in SbExLivingParty())
                    if (P2SFlowSlotActive(s) && !ReferenceEquals(p, viewer) && !ReferenceEquals(p, partner)
                        && SbExRectCheck(viewer.Actor.Position, p.Actor.Position, p2sFlowArrows[s].Dir.X, p2sFlowArrows[s].Dir.Y, 50f, 0f, 2.5f))
                    {
                        yield return new("GTFO from imminent flow!", true);
                        break;
                    }
                yield break;
            }
            case "Coherence":
                if (ReferenceEquals(viewer, p2sCoherenceTetherTarget))
                {
                    if (!EwExTank(viewer)) yield return new("Pass tether to tank!", true);
                    else if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 10f)))
                        yield return new("GTFO from raid!", true);
                }
                else if (ReferenceEquals(viewer, p2sCoherenceRayTarget))
                {
                    if (!EwExTank(viewer)) yield return new("Go behind tank!", true);
                    else if (System.Numerics.BitOperations.PopCount(p2sCoherenceInRay) < 7)
                        yield return new("Make sure ray hits everyone!", true);
                }
                else
                {
                    if (EwExTank(viewer)) yield return new("Go in front of raid!", true);
                    else if (slot < 0 || slot >= 64 || (p2sCoherenceInRay & (1UL << slot)) == 0ul)
                        yield return new("Go behind tank!", true);
                }
                yield break;
            case "Dissociation":
                if (p2sDissociationActive && P2SEnemyFirst(0x386Au) is { } dHead && !Arena.Contains(dHead.Actor.Position, 0f))
                {
                    var (s, c) = EwExDir(dHead.Actor.Rotation);
                    if (SbExRectCheck(viewer.Actor.Position, dHead.Actor.Position, s, c, 50f, 0f, 10f))
                        yield return new("GTFO from dissociation!", true);
                }
                yield break;
            case "KampeosHarma":
                if (P2SHarmaSafeZone(slot) is { } safe && !SbExInCircle(viewer.Actor.Position, safe, 2f))
                    yield return new("Go to safe zone!", true);
                yield break;
            case "OminousBubbling":
                var healers = SbExLivingParty().Count(x => EwExHealer(x.Actor) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 6f));
                if (healers > 1) yield return new("Hit by two aoes!", true);
                else if (healers == 0) yield return new("Stack with healer!", true);
                yield break;
            case "PredatoryAvarice":
                if (!P2SAvariceActive || slot is < 0 or >= 8) yield break;
                var bit = 1u << slot;
                if ((p2sAvariceTides & bit) != 0u)
                {
                    if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 10f)))
                        yield return new("GTFO from raid!", true);
                }
                else
                {
                    if ((p2sAvariceInTides & bit) != 0u) yield return new("GTFO from avarice!", true);
                    var warn = (p2sAvariceDepths & bit) != 0u ? System.Numerics.BitOperations.PopCount(p2sAvariceInDepths) < 6 : (p2sAvariceInDepths & bit) == 0u;
                    if (warn) yield return new("Stack with raid!", true);
                }
                yield break;
            case "TaintedFlood":
                if (EwSavCount("TaintedFlood") > 0) yield break;
                if (slot >= 0 && slot < 64 && (p2sFloodIgnored & (1UL << slot)) != 0ul)
                {
                    if (SbExLivingParty().Any(x => x.Slot is >= 0 and < 64 && (p2sFloodIgnored & (1UL << x.Slot)) == 0ul && SbExInCircle(viewer.Actor.Position, x.Actor.Actor.Position, 6f)))
                        yield return new("GTFO from flood!", true);
                }
                else if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                    yield return new("Spread!", true);
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P2SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "SewageDeluge" && p2sDelugeAoeActive && !p2sDelugeHazardPoly.IsEmpty)
        {
            yield return new("p2s/deluge", rule.Component, p2sDelugeActivation, new DtSavClipperSdfTemplate(p2sDelugeHazardPoly, Center, false), Center, 0f);
            yield break;
        }
        if (rule.Component == "DoubledImpact")
            foreach (var z in DtSavSharedTbNavigation(viewer, rule, p2sDoubledImpact, 6f, "p2s/di")) yield return z;
    }

    private IEnumerable<BozjaDamage> P2SDamage(BozjaRule rule)
    {
        if (rule.Component == "DoubledImpact")
            foreach (var d in DtSavSharedTbDamage(p2sDoubledImpact)) yield return d;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P2SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        if (rule.Component == "Coherence" && Primary != null && P2SEnemyFirst(0x359Cu) is { } head)
            foreach (var (_, player) in SbExLivingParty())
                if (head.ObservedTether.Target == player.Actor.Id)
                    yield return (player.Actor.Position, Primary.Actor.Position, false, true);
        if (rule.Component == "KampeosHarma" && P2SHarmaSafeZone(slot) is { } safe && !SbExInCircle(viewer.Actor.Position, safe, 2f))
            yield return (viewer.Actor.Position, safe, false, true);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P2SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DoubledImpact":
                foreach (var (cast, safe) in DtSavSharedTbOutlines(viewer, rule, p2sDoubledImpact, 6f))
                    yield return (cast, safe, false);
                yield break;
            case "Coherence":
                if (P2SEnemyFirst(0x359Cu) is { } head)
                    foreach (var (_, player) in SbExLivingParty())
                        if (head.ObservedTether.Target == player.Actor.Id)
                            yield return (SbExMakeCast(rule, player, P2SAvariceTidesCircle, player.Actor.Position, 0f, default), false, true);
                yield break;
            case "KampeosHarma":
                if (P2SHarmaSafeZone(slot) is { } safePos)
                    yield return (SbExMakeCast(rule, viewer, P2SHarmaSpotCircle, safePos, 0f, default), true, false);
                yield break;
            case "OminousBubbling":
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExHealer(p))
                        yield return (SbExMakeCast(rule, p, P2SBubblingCircle, p.Actor.Position, 0f, default), false, true);
                yield break;
            case "PredatoryAvarice":
                if (!P2SAvariceActive || slot is < 0 or >= 8) yield break;
                var pcTides = (p2sAvariceTides & (1u << slot)) != 0u;
                foreach (var (i, p) in SbExLivingParty())
                {
                    if (i is < 0 or >= 8) continue;
                    var b = 1u << i;
                    if ((p2sAvariceTides & b) != 0u)
                        yield return (SbExMakeCast(rule, p, P2SAvariceTidesCircle, p.Actor.Position, 0f, default), false, true);
                    else if ((p2sAvariceDepths & b) != 0u && !pcTides)
                        yield return (SbExMakeCast(rule, p, P2SAvariceTidesCircle, p.Actor.Position, 0f, default), true, false);
                }
                yield break;
            case "TaintedFlood":
                if (EwSavCount("TaintedFlood") > 0) yield break;
                if (slot >= 0 && slot < 64 && (p2sFloodIgnored & (1UL << slot)) != 0ul)
                {
                    foreach (var (i, p) in SbExLivingParty())
                        if (i is >= 0 and < 64 && (p2sFloodIgnored & (1UL << i)) == 0ul)
                            yield return (SbExMakeCast(rule, p, P2SFloodCircle, p.Actor.Position, 0f, default), false, true);
                }
                else
                {
                    yield return (SbExMakeCast(rule, viewer, P2SFloodCircle, viewer.Actor.Position, 0f, default), false, true);
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P2SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DoubledImpact":
                foreach (var ip in DtSavSharedTbImportantPlayers(p2sDoubledImpact)) yield return ip;
                yield break;
            case "Coherence":
                var head = P2SEnemyFirst(0x359Cu);
                foreach (var (i, p) in SbExLivingParty())
                {
                    if (head?.ObservedTether.Target == p.Actor.Id || ReferenceEquals(p, p2sCoherenceRayTarget))
                        yield return (p, true, null);
                    else if (!ReferenceEquals(p, p2sCoherenceTetherTarget) && i is >= 0 and < 64 && (p2sCoherenceInRay & (1UL << i)) != 0ul)
                        yield return (p, false, null);
                }
                yield break;
            case "OminousBubbling":
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExHealer(p)) yield return (p, true, null);
                yield break;
            case "PredatoryAvarice":
                if (!P2SAvariceActive || slot is < 0 or >= 8) yield break;
                var pcT = (p2sAvariceTides & (1u << slot)) != 0u;
                var pcD = (p2sAvariceDepths & (1u << slot)) != 0u;
                foreach (var (i, p) in SbExLivingParty())
                {
                    if (i is < 0 or >= 8) continue;
                    var b = 1u << i;
                    if ((p2sAvariceTides & b) != 0u || ((p2sAvariceDepths & b) != 0u && !pcT))
                        yield return (p, true, null);
                    else if (pcT || pcD)
                        if (((pcT ? p2sAvariceInTides : p2sAvariceInDepths) & b) != 0u)
                            yield return (p, false, null);
                }
                yield break;
            case "TaintedFlood":
                if (EwSavCount("TaintedFlood") > 0) yield break;
                if (slot >= 0 && slot < 64 && (p2sFloodIgnored & (1UL << slot)) != 0ul)
                {
                    foreach (var (i, p) in SbExLivingParty())
                        if (i is >= 0 and < 64 && (p2sFloodIgnored & (1UL << i)) == 0ul)
                            yield return (p, true, null);
                }
                else
                {
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 6f))
                            yield return (p, false, null);
                }
                yield break;
        }
    }
}
