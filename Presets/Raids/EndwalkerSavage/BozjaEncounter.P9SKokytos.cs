using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P9SCircle3 = new CircleTemplate(3f);
    private static readonly GeometryTemplate P9SCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P9SCircle8 = new CircleTemplate(8f);
    private static readonly GeometryTemplate P9SCircle20 = new CircleTemplate(20f);
    private static readonly GeometryTemplate P9SRect40x8 = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate P9SRect40x16 = RayRectangleTemplate.Symmetric(16f, 40f);
    private static readonly GeometryTemplate P9SDonut8_40 = new DonutTemplate(8f, 40f);
    private static readonly GeometryTemplate P9SDonut14_40 = new DonutTemplate(14f, 40f);
    private static readonly GeometryTemplate P9SCombOut = new CircleTemplate(12f);
    private static readonly GeometryTemplate P9SCombIn = new DonutTemplate(8f, 20f);
    private static readonly GeometryTemplate P9SCombCleave = new FanTemplate(40f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P9SThunderboltCone = new FanTemplate(40f, 45f * MathConstants.DegToRad);

    // ArenaChanges
    private ClipperPolygon p9sArenaPoly = EndwalkerSavageCatalog.P9SDefaultArenaData.Poly;
    private Vector3 p9sArenaPolyCenter = EndwalkerSavageCatalog.P9SDefaultArenaData.Center;
    private (Vector3 Vertex1, Vector3 Vertex2)[]? p9sArenaWalls;

    // Simple counters
    private int p9sGluttonysNumCasts;
    private int p9sSoulSurgeNumCasts;
    private int p9sBeastlyFuryNumCasts;

    // DualityOfDeath
    private int p9sDualityNumCasts;
    private ulong p9sDualityFirstFireTarget;
    private readonly List<BozjaActor> p9sDualityBaits = [];

    // Dualspell
    private bool p9sDualFireActive;
    private readonly List<EwExStackEntry> p9sDualFireStacks = [];
    private bool p9sDualLightningActive;
    private readonly List<(BozjaActor Target, GeometryTemplate Shape)> p9sDualLightningBaits = [];
    private int p9sDualIceNumCasts;
    private int p9sDualIceMechanic; // 0=None, 1=In, 2=Out
    private (GeometryTemplate Shape, Vector3 Origin, DateTime Activation)? p9sDualIceAoe;

    // ArchaicRockbreaker / Combination / Demolish
    private int p9sRockKbNumCasts;
    private DateTime p9sRockKbActivation;
    private readonly List<EwExStackEntry> p9sRockPairsStacks = [];
    internal bool p9sPairsActive => p9sRockPairsStacks.Count > 0;
    private int p9sRockLineNumCasts;
    private readonly List<(BozjaActor Caster, Vector3 Origin, float Rotation, DateTime Activation)> p9sRockLineCasters = [];
    private int p9sCombNumCasts;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> p9sCombAoes = [];
    private readonly List<EwExStackEntry> p9sDemolishStacks = [];
    internal bool p9sDemolishActive => p9sDemolishStacks.Count > 0;

    // LevinstrikeSummoning
    private int p9sIcemeldNumCasts;
    private BozjaActor? p9sIcemeldCurrent;
    private readonly List<BozjaActor> p9sIcemeldPending = [];
    private int p9sFiremeldNumCasts;
    private readonly BozjaActor?[] p9sFiremeldOrder = new BozjaActor?[4];
    private int p9sShockNumCasts;
    internal int p9sShockNumTowers;
    private readonly Vector3[] p9sShockExplodeOrder = new Vector3[4];
    private readonly BozjaActor?[] p9sShockSoakerOrder = new BozjaActor?[4];
    private DateTime p9sShockFirstExplosion;

    // Charibdys / Comets / BeastlyBile / Thunderbolt / EclipticMeteor
    private int p9sCometImpactNumCasts;
    private readonly List<(BozjaActor Caster, DateTime Time)> p9sCharybdisByCast = [];
    private readonly List<(Vector3 Pos, DateTime Time)> p9sCharybdisByEvent = [];
    private int p9sBurstNumCasts;
    private int p9sBeastlyBileNumCasts;
    private DateTime p9sBeastlyBileActivation;
    private ulong p9sBeastlyBileForbidden;
    private readonly List<EwExStackEntry> p9sBeastlyBileStacks = [];
    private int p9sThunderboltNumCasts;
    private ulong p9sThunderboltForbidden;
    private readonly List<BozjaActor> p9sThunderboltTargets = [];
    private int p9sMeteorNumCasts;
    private readonly List<(BozjaCast Safezone, Vector3 Origin)> p9sMeteorSafezones = [];
    private Vector3? p9sMeteorOrigin;
    private readonly List<(Vector3 Center, float Radius)> p9sMeteorBlockers = [];

    // ChimericSuccession
    private int p9sChimericNumCasts;
    private readonly BozjaActor?[] p9sChimericBaitOrder = new BozjaActor?[4];
    private ulong p9sChimericForbiddenStack;
    private DateTime p9sChimericJumpActivation;
    internal bool p9sChimericJumpActive => p9sChimericJumpActivation != default;
    private readonly List<EwExStackEntry> p9sChimericStacks = [];
    private readonly List<EwExSpreadEntry> p9sChimericSpreads = [];

    private void ClearP9S()
    {
        ClearP9SRule("ArenaChanges");
        ClearP9SRule("GluttonysAugur");
        ClearP9SRule("SoulSurge");
        ClearP9SRule("BeastlyFury");
        ClearP9SRule("DualityOfDeath");
        ClearP9SRule("DualspellFire");
        ClearP9SRule("DualspellLightning");
        ClearP9SRule("DualspellIce");
        ClearP9SRule("ArchaicRockbreakerShockwave");
        ClearP9SRule("ArchaicRockbreakerPairs");
        ClearP9SRule("ArchaicRockbreakerLine");
        ClearP9SRule("ArchaicRockbreakerCombination");
        ClearP9SRule("ArchaicDemolish");
        ClearP9SRule("LevinstrikeSummoningIcemeld");
        ClearP9SRule("LevinstrikeSummoningFiremeld");
        ClearP9SRule("LevinstrikeSummoningShock");
        ClearP9SRule("Charibdys");
        ClearP9SRule("CometImpact");
        ClearP9SRule("CometBurst");
        ClearP9SRule("BeastlyBile");
        ClearP9SRule("Thunderbolt");
        ClearP9SRule("EclipticMeteor");
        ClearP9SRule("ChimericSuccession");
    }

    private void ClearP9SRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges":
                p9sArenaPoly = EndwalkerSavageCatalog.P9SDefaultArenaData.Poly;
                p9sArenaPolyCenter = EndwalkerSavageCatalog.P9SDefaultArenaData.Center;
                p9sArenaWalls = null;
                if (IsP9SKokytos)
                {
                    Arena = EndwalkerSavageCatalog.P9SDefaultArenaData.Arena;
                    ewSavSampleRadius = EndwalkerSavageCatalog.P9SDefaultArenaData.Radius;
                }
                break;
            case "GluttonysAugur":
                p9sGluttonysNumCasts = 0;
                break;
            case "SoulSurge":
                p9sSoulSurgeNumCasts = 0;
                break;
            case "BeastlyFury":
                p9sBeastlyFuryNumCasts = 0;
                break;
            case "DualityOfDeath":
                p9sDualityNumCasts = 0;
                p9sDualityFirstFireTarget = 0ul;
                p9sDualityBaits.Clear();
                break;
            case "DualspellFire":
                p9sDualFireActive = false;
                p9sDualFireStacks.Clear();
                break;
            case "DualspellLightning":
                p9sDualLightningActive = false;
                p9sDualLightningBaits.Clear();
                break;
            case "DualspellIce":
                p9sDualIceNumCasts = 0;
                p9sDualIceMechanic = 0;
                p9sDualIceAoe = null;
                break;
            case "ArchaicRockbreakerShockwave":
                p9sRockKbNumCasts = 0;
                p9sRockKbActivation = default;
                break;
            case "ArchaicRockbreakerPairs":
                p9sRockPairsStacks.Clear();
                break;
            case "ArchaicRockbreakerLine":
                p9sRockLineNumCasts = 0;
                p9sRockLineCasters.Clear();
                break;
            case "ArchaicRockbreakerCombination":
                p9sCombNumCasts = 0;
                p9sCombAoes.Clear();
                break;
            case "ArchaicDemolish":
                p9sDemolishStacks.Clear();
                break;
            case "LevinstrikeSummoningIcemeld":
                p9sIcemeldNumCasts = 0;
                p9sIcemeldCurrent = null;
                p9sIcemeldPending.Clear();
                break;
            case "LevinstrikeSummoningFiremeld":
                p9sFiremeldNumCasts = 0;
                Array.Clear(p9sFiremeldOrder);
                break;
            case "LevinstrikeSummoningShock":
                p9sShockNumCasts = 0;
                p9sShockNumTowers = 0;
                Array.Clear(p9sShockExplodeOrder);
                Array.Clear(p9sShockSoakerOrder);
                p9sShockFirstExplosion = default;
                break;
            case "Charibdys":
                p9sCharybdisByCast.Clear();
                p9sCharybdisByEvent.Clear();
                break;
            case "CometImpact":
                p9sCometImpactNumCasts = 0;
                break;
            case "CometBurst":
                p9sBurstNumCasts = 0;
                break;
            case "BeastlyBile":
                p9sBeastlyBileNumCasts = 0;
                p9sBeastlyBileActivation = default;
                p9sBeastlyBileForbidden = 0ul;
                p9sBeastlyBileStacks.Clear();
                break;
            case "Thunderbolt":
                p9sThunderboltNumCasts = 0;
                p9sThunderboltForbidden = 0ul;
                p9sThunderboltTargets.Clear();
                break;
            case "EclipticMeteor":
                p9sMeteorNumCasts = 0;
                p9sMeteorSafezones.Clear();
                p9sMeteorOrigin = null;
                p9sMeteorBlockers.Clear();
                break;
            case "ChimericSuccession":
                p9sChimericNumCasts = 0;
                Array.Clear(p9sChimericBaitOrder);
                p9sChimericForbiddenStack = 0ul;
                p9sChimericJumpActivation = default;
                p9sChimericStacks.Clear();
                p9sChimericSpreads.Clear();
                break;
        }
    }

    private void P9SOnRuleAdded(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArchaicRockbreakerShockwave":
                p9sRockKbActivation = Now.AddSeconds(6.5d);
                break;
            case "ArchaicRockbreakerPairs":
                foreach (var (_, p) in SbExLivingParty())
                    if (EwSavRole(p) is 1 or 2)
                        p9sRockPairsStacks.Add(new(p, 6f, Now.AddSeconds(7.8f), 2, int.MaxValue, 0ul));
                break;
            case "BeastlyBile":
                p9sBeastlyBileActivation = Now.AddSeconds(15);
                UpdateP9SBeastlyBile();
                break;
            case "Thunderbolt":
                UpdateP9SThunderbolt();
                break;
        }
    }

    private void ReplayP9SRule(BozjaRule rule) { }

    private void UpdateP9S()
    {
        if (EwSavHas("Charibdys") && p9sCharybdisByEvent.Count != 0)
        {
            foreach (var s in P9SLiveCharybdisVoidzones())
            {
                for (var i = 0; i < p9sCharybdisByEvent.Count; ++i)
                {
                    if (DistanceSquared(p9sCharybdisByEvent[i].Pos, s.Actor.Position) <= 4f)
                    {
                        p9sCharybdisByEvent.RemoveAt(i);
                        break;
                    }
                }
            }
        }
        if (EwSavHas("BeastlyBile")) UpdateP9SBeastlyBile();
        if (EwSavHas("Thunderbolt")) UpdateP9SThunderbolt();
        if (EwSavHas("ChimericSuccession")) UpdateP9SChimericJump();
    }

    private void UpdateP9SBeastlyBile()
    {
        p9sBeastlyBileStacks.Clear();
        if (p9sBeastlyBileNumCasts >= 2 || Primary == null) return;
        BozjaActor? target = null;
        var bestDist = -1f;
        foreach (var (_, p) in SbExLivingParty().Where(x => !x.Actor.Actor.Dead))
        {
            var d = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
            if (d > bestDist) { bestDist = d; target = p; }
        }
        if (target != null)
            p9sBeastlyBileStacks.Add(new(target, 6f, p9sBeastlyBileActivation, 4, int.MaxValue, p9sBeastlyBileForbidden));
    }

    private void UpdateP9SThunderbolt()
    {
        p9sThunderboltTargets.Clear();
        if (Primary == null) return;
        foreach (var (_, p) in SbExLivingParty()
            .Where(x => !x.Actor.Actor.Dead)
            .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position))
            .Take(4))
            p9sThunderboltTargets.Add(p);
    }

    private void UpdateP9SChimericJump()
    {
        p9sChimericStacks.Clear();
        if (!p9sChimericJumpActive || Primary == null) return;
        BozjaActor? target = null;
        var bestDist = -1f;
        foreach (var (slot, p) in SbExLivingParty().Where(x => !x.Actor.Actor.Dead))
        {
            if (slot is >= 0 and < 64 && (p9sChimericForbiddenStack & (1UL << slot)) != 0ul)
                continue;
            var d = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
            if (d > bestDist) { bestDist = d; target = p; }
        }
        if (target != null)
            p9sChimericStacks.Add(new(target, 6f, p9sChimericJumpActivation, 4, int.MaxValue, p9sChimericForbiddenStack));
    }

    private IEnumerable<BozjaActor> P9SLiveCharybdisVoidzones()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB881u && a.Actor.EventState != 7)
            .OrderBy(a => a.BirthOrder);

    private IEnumerable<BozjaActor> P9SCometActors()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3EDAu && a.Actor.Targetable)
            .OrderBy(a => a.BirthOrder);

    private static bool P9SCometActive(BozjaActor c) => c.Actor.AnimationState2 == 1;
    private static bool P9SCometFinished(BozjaActor c) => c.Actor.Dead || c.Cast != null;

    private BozjaActor? P9SActiveFiremeldTarget()
        => p9sFiremeldNumCasts < p9sFiremeldOrder.Length ? p9sFiremeldOrder[p9sFiremeldNumCasts] : null;

    private void P9SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("ArenaChanges")) return;
        if (state == 0x00080004u && index is 2 or 3)
        {
            p9sArenaPoly = EndwalkerSavageCatalog.P9SDefaultArenaData.Poly;
            p9sArenaPolyCenter = EndwalkerSavageCatalog.P9SDefaultArenaData.Center;
            p9sArenaWalls = null;
            Arena = EndwalkerSavageCatalog.P9SDefaultArenaData.Arena;
            ewSavSampleRadius = EndwalkerSavageCatalog.P9SDefaultArenaData.Radius;
        }
        else if (state == 0x00020001u)
        {
            if (index == 2)
            {
                p9sArenaPoly = EndwalkerSavageCatalog.P9SArenaUplift0Data.Poly;
                p9sArenaPolyCenter = EndwalkerSavageCatalog.P9SArenaUplift0Data.Center;
                p9sArenaWalls = EndwalkerSavageCatalog.P9SWalls0;
                Arena = EndwalkerSavageCatalog.P9SArenaUplift0Data.Arena;
                ewSavSampleRadius = EndwalkerSavageCatalog.P9SArenaUplift0Data.Radius;
            }
            else if (index == 3)
            {
                p9sArenaPoly = EndwalkerSavageCatalog.P9SArenaUplift45Data.Poly;
                p9sArenaPolyCenter = EndwalkerSavageCatalog.P9SArenaUplift45Data.Center;
                p9sArenaWalls = EndwalkerSavageCatalog.P9SWalls45;
                Arena = EndwalkerSavageCatalog.P9SArenaUplift45Data.Arena;
                ewSavSampleRadius = EndwalkerSavageCatalog.P9SArenaUplift45Data.Radius;
            }
        }
    }

    private void P9SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("DualityOfDeath") && icon == 468u)
        {
            p9sDualityBaits.Add(actor);
            p9sDualityFirstFireTarget = Primary?.Actor.TargetId ?? 0ul;
        }
        if (EwSavHas("LevinstrikeSummoningIcemeld") && icon == 330u)
        {
            if (p9sIcemeldCurrent == null) p9sIcemeldCurrent = actor;
            else p9sIcemeldPending.Add(actor);
        }
        if (EwSavHas("LevinstrikeSummoningFiremeld"))
        {
            var fOrder = icon switch { 80u => 0, 82u => 1, 84u => 2, 86u => 3, _ => -1 };
            if (fOrder >= 0) p9sFiremeldOrder[fOrder] = actor;
        }
        if (EwSavHas("LevinstrikeSummoningShock"))
        {
            var (sOrder, isBall) = icon switch
            {
                79u => (0, true),
                81u => (1, true),
                83u => (2, true),
                85u => (3, true),
                80u => (2, false),
                82u => (3, false),
                84u => (0, false),
                86u => (1, false),
                _ => (-1, false),
            };
            if (sOrder >= 0)
            {
                if (isBall)
                {
                    var dx = actor.Actor.Position.X - EndwalkerSavageCatalog.Center.X;
                    var dz = actor.Actor.Position.Z - EndwalkerSavageCatalog.Center.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var dir = len > 1e-6f ? new Vector3(dx / len, 0f, dz / len) : Vector3.Zero;
                    p9sShockExplodeOrder[sOrder] = DungeonEncounter.QuantizedDungeonPosition(EndwalkerSavageCatalog.Center - 16f * dir);
                    p9sShockFirstExplosion = Now.AddSeconds(12.7d);
                }
                else
                {
                    p9sShockSoakerOrder[sOrder] = actor;
                }
            }
        }
        if (EwSavHas("EclipticMeteor") && icon == 435u)
        {
            p9sMeteorOrigin = actor.Actor.Position with { Y = 0f };
            p9sMeteorBlockers.Clear();
            foreach (var c in P9SCometActors())
                if (!ReferenceEquals(c, actor) && !P9SCometFinished(c))
                    p9sMeteorBlockers.Add((c.Actor.Position with { Y = 0f }, c.Actor.HitboxRadius));
        }
        if (EwSavHas("ChimericSuccession"))
        {
            var cOrder = icon switch { 79u => 0, 80u => 1, 81u => 2, 82u => 3, _ => -1 };
            if (cOrder >= 0)
            {
                p9sChimericBaitOrder[cOrder] = actor;
                var slot = PartySlot(actor.Actor.Id);
                if (slot is >= 0 and < 64) p9sChimericForbiddenStack |= 1UL << slot;
                if (cOrder == 0) InitP9SChimericBaits();
            }
        }
    }

    private void InitP9SChimericBaits()
    {
        p9sChimericSpreads.Clear();
        var target = p9sChimericNumCasts < p9sChimericBaitOrder.Length ? p9sChimericBaitOrder[p9sChimericNumCasts] : null;
        if (target != null)
            p9sChimericSpreads.Add(new(target, 20f, Now.AddSeconds(p9sChimericNumCasts == 0 ? 10.1f : 3)));
    }

    private bool StartP9S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DualspellFire":
                if (spell.ActionId is 33108u or 33156u) p9sDualFireActive = true;
                return true;
            case "DualspellLightning":
                if (spell.ActionId is 33109u or 33157u) p9sDualLightningActive = true;
                return true;
            case "ArchaicRockbreakerLine":
                if (spell.ActionId == 33121u)
                    p9sRockLineCasters.Add((actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                return true;
            case "ArchaicRockbreakerCombination":
            {
                var (shape, offset) = spell.ActionId switch
                {
                    33127u => (P9SCombOut, 0f),
                    33128u => (P9SCombIn, 0f),
                    33129u => (P9SCombOut, MathF.PI),
                    33130u => (P9SCombIn, MathF.PI),
                    _ => ((GeometryTemplate?)null, 0f),
                };
                if (shape != null && Primary != null)
                {
                    p9sCombAoes.Add((shape, Primary.Actor.Position, 0f, Now.AddSeconds(6.9d)));
                    p9sCombAoes.Add((P9SCombCleave, Primary.Actor.Position, Primary.Actor.Rotation + offset, Now.AddSeconds(10d)));
                }
                return true;
            }
            case "ArchaicDemolish":
                if (spell.ActionId == 33133u)
                {
                    var act = Activation(actor, 1.2f);
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwSavRole(p) == 2)
                            p9sDemolishStacks.Add(new(p, 6f, act, 4, int.MaxValue, 0ul));
                }
                return true;
            case "Charibdys":
                if (spell.ActionId == 33137u)
                    p9sCharybdisByCast.Add((actor, Activation(actor)));
                return true;
            case "EclipticMeteor":
                if (spell.ActionId == 33160u && p9sMeteorOrigin is { } origin)
                {
                    var blockers = P9SCometActors()
                        .Where(c => !P9SCometFinished(c)
                            && p9sMeteorBlockers.Any(b => b.Center == (c.Actor.Position with { Y = 0f }) && MathF.Abs(b.Radius - c.Actor.HitboxRadius) < 1e-5f))
                        .ToList();
                    p9sMeteorSafezones.Add((new BozjaCast(++serial, rule, actor, EndwalkerSavageCatalog.Center, 0f, Activation(actor))
                    {
                        ShapeOverride = new BozjaMeteorTemplate(new(EndwalkerSavageCatalog.Center, origin, blockers, 60f, excludeHitboxes: true, sourceIndexedDistance: true)),
                    }, origin));
                }
                return true;
            case "ChimericSuccession":
                if (spell.ActionId is 34702u or 34703u)
                {
                    p9sChimericJumpActivation = Activation(actor, 0.4d);
                    UpdateP9SChimericJump();
                }
                return true;
            default:
                return true;
        }
    }

    private bool FinishP9S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ArchaicRockbreakerLine":
                if (spell.ActionId == 33121u)
                    p9sRockLineCasters.RemoveAll(c => ReferenceEquals(c.Caster, actor));
                return true;
            case "Charibdys":
                if (spell.ActionId == 33137u)
                    p9sCharybdisByCast.RemoveAll(c => ReferenceEquals(c.Caster, actor));
                return true;
            case "EclipticMeteor":
                if (spell.ActionId == 33160u && p9sMeteorSafezones.Count != 0)
                    p9sMeteorSafezones.RemoveAt(0);
                return true;
            default:
                return true;
        }
    }

    private void P9SEffect(BozjaActor caster, uint action, ulong target, Vector3 position, IReadOnlyList<ulong>? targets)
    {
        if (EwSavHas("GluttonysAugur") && action == 33101u) ++p9sGluttonysNumCasts;
        if (EwSavHas("SoulSurge") && action == 33051u) ++p9sSoulSurgeNumCasts;
        if (EwSavHas("BeastlyFury") && action == 33159u) ++p9sBeastlyFuryNumCasts;
        if (EwSavHas("DualityOfDeath") && action == 33106u) ++p9sDualityNumCasts;

        if (action is 33058u or 33059u or 33116u)
        {
            if (EwSavHas("DualspellFire") && p9sDualFireActive)
            {
                var radius = action == 33059u ? 6f : action == 33058u ? 12f : 0f;
                if (radius != 0f)
                {
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwSavRole(p) is 1 or 2)
                            p9sDualFireStacks.Add(new(p, radius, Now.AddSeconds(4.5f), 2, 2, 0ul));
                }
            }
            if (EwSavHas("DualspellLightning") && p9sDualLightningActive)
            {
                var halfW = action == 33059u ? 4f : action == 33116u ? 8f : 0f;
                if (halfW != 0f)
                {
                    var shape = halfW == 4f ? P9SRect40x8 : P9SRect40x16;
                    foreach (var (_, p) in SbExLivingParty())
                        p9sDualLightningBaits.Add((p, shape));
                }
            }
            if (EwSavHas("DualspellIce"))
            {
                p9sDualIceMechanic = action == 33059u ? 1 : 2;
                p9sDualIceAoe = (p9sDualIceMechanic == 1 ? P9SDonut8_40 : P9SDonut14_40,
                    Primary?.Actor.Position ?? Center, Now.AddSeconds(4.5d));
            }
        }
        if (EwSavHas("DualspellIce") && action is 33111u or 33113u)
            ++p9sDualIceNumCasts;

        if (EwSavHas("ArchaicRockbreakerShockwave") && action == 33120u)
            ++p9sRockKbNumCasts;
        if (EwSavHas("ArchaicRockbreakerPairs") && action == 33122u)
            p9sRockPairsStacks.Clear();
        if (EwSavHas("ArchaicRockbreakerLine") && action == 33121u)
            ++p9sRockLineNumCasts;

        if (EwSavHas("ArchaicRockbreakerCombination") && Primary != null)
        {
            switch (action)
            {
                case 33336u:
                    ++p9sCombNumCasts;
                    if (p9sCombAoes.Count != 0) p9sCombAoes.RemoveAt(0);
                    p9sCombAoes.Add((P9SCombIn, Primary.Actor.Position, 0f, Now.AddSeconds(6)));
                    break;
                case 33337u:
                    ++p9sCombNumCasts;
                    if (p9sCombAoes.Count != 0) p9sCombAoes.RemoveAt(0);
                    p9sCombAoes.Add((P9SCombOut, Primary.Actor.Position, 0f, Now.AddSeconds(6)));
                    break;
                case 33314u:
                case 33315u:
                    ++p9sCombNumCasts;
                    if (p9sCombAoes.Count != 0) p9sCombAoes.RemoveAt(0);
                    break;
            }
        }

        if (EwSavHas("ArchaicDemolish") && action == 33134u)
            p9sDemolishStacks.Clear();

        if (EwSavHas("LevinstrikeSummoningIcemeld") && action is 33155u or 33168u or 33169u or 33170u)
        {
            ++p9sIcemeldNumCasts;
            p9sIcemeldCurrent = null;
            if (p9sIcemeldPending.Count > 0)
            {
                p9sIcemeldCurrent = p9sIcemeldPending[0];
                p9sIcemeldPending.RemoveAt(0);
            }
        }
        if (EwSavHas("LevinstrikeSummoningFiremeld") && action == 33152u)
            ++p9sFiremeldNumCasts;
        if (EwSavHas("LevinstrikeSummoningShock"))
        {
            if (action == 33151u) ++p9sShockNumCasts;
            else if (action is 33153u or 33154u) ++p9sShockNumTowers;
        }

        if (EwSavHas("Charibdys") && action == 33137u)
        {
            var pos = target != 0ul && Actors.TryGetValue(target, out var ta) ? ta.Actor.Position : position;
            p9sCharybdisByEvent.Add((pos with { Y = 0f }, Now.AddSeconds(0.6f)));
        }
        if (EwSavHas("CometImpact") && action == 33139u)
            ++p9sCometImpactNumCasts;
        if (EwSavHas("CometBurst") && action == 33140u)
            ++p9sBurstNumCasts;
        if (EwSavHas("BeastlyBile") && action == 33144u)
        {
            ++p9sBeastlyBileNumCasts;
            p9sBeastlyBileActivation = Now.AddSeconds(6);
            if (targets != null && targets.Count > 0)
            {
                foreach (var tid in targets)
                {
                    var s = PartySlot(tid);
                    if (s is >= 0 and < 64) p9sBeastlyBileForbidden |= 1UL << s;
                }
            }
            else if (target != 0ul)
            {
                var s = PartySlot(target);
                if (s is >= 0 and < 64) p9sBeastlyBileForbidden |= 1UL << s;
            }
        }
        if (EwSavHas("Thunderbolt") && action == 33146u)
        {
            ++p9sThunderboltNumCasts;
            if (targets != null && targets.Count > 0)
            {
                foreach (var tid in targets)
                {
                    var s = PartySlot(tid);
                    if (s is >= 0 and < 64) p9sThunderboltForbidden |= 1UL << s;
                }
            }
            else if (target != 0ul)
            {
                var s = PartySlot(target);
                if (s is >= 0 and < 64) p9sThunderboltForbidden |= 1UL << s;
            }
        }
        if (EwSavHas("EclipticMeteor") && action == 33160u)
            ++p9sMeteorNumCasts;

        if (EwSavHas("ChimericSuccession"))
        {
            if (action is 33155u or 33168u or 33169u or 33170u)
            {
                ++p9sChimericNumCasts;
                InitP9SChimericBaits();
            }
            else if (action is 34707u or 34708u)
            {
                p9sChimericJumpActivation = default;
            }
        }
    }

    private IEnumerable<BozjaAoe> P9SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DualityOfDeath":
                if (Primary is { Actor.Dead: false })
                    foreach (var b in p9sDualityBaits)
                        if (!ReferenceEquals(b, viewer))
                            yield return new(SbExMakeCast(rule, b, P9SCircle6, b.Actor.Position, 0f, default), false, true);
                yield break;
            case "DualspellLightning":
                if (Primary is { Actor.Dead: false })
                    foreach (var (t, shape) in p9sDualLightningBaits)
                        if (!ReferenceEquals(t, viewer))
                            yield return new(SbExMakeCast(rule, t, shape, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position), default), false, true);
                yield break;
            case "DualspellIce":
                if (p9sDualIceAoe is { } ice)
                    yield return new(SbExMakeCast(rule, Primary ?? viewer, ice.Shape, ice.Origin, 0f, ice.Activation), false, true);
                yield break;
            case "ArchaicRockbreakerLine":
                foreach (var c in p9sRockLineCasters.Take(8))
                    yield return new(SbExMakeCast(rule, c.Caster, P9SCircle8, c.Origin, c.Rotation, c.Activation), false, true);
                yield break;
            case "ArchaicRockbreakerCombination":
                if (p9sCombAoes.Count != 0)
                {
                    var a = p9sCombAoes[0];
                    yield return new(SbExMakeCast(rule, Primary ?? viewer, a.Shape, a.Origin, a.Rotation, a.Activation), false, true);
                }
                yield break;
            case "LevinstrikeSummoningIcemeld":
                if (Primary is { Actor.Dead: false } && p9sIcemeldCurrent != null && !ReferenceEquals(p9sIcemeldCurrent, viewer))
                    yield return new(SbExMakeCast(rule, p9sIcemeldCurrent, P9SCircle20, p9sIcemeldCurrent.Actor.Position, 0f, default), false, true);
                yield break;
            case "LevinstrikeSummoningFiremeld":
                if (Primary is { Actor.Dead: false } && P9SActiveFiremeldTarget() is { } ft && !ReferenceEquals(ft, viewer))
                    yield return new(SbExMakeCast(rule, ft, P9SCircle6, ft.Actor.Position, 0f, default), false, true);
                yield break;
            case "LevinstrikeSummoningShock":
                if (p9sShockNumCasts < p9sShockExplodeOrder.Length)
                    yield return new(SbExMakeCast(rule, Primary ?? viewer, P9SCircle6, p9sShockExplodeOrder[p9sShockNumCasts], 0f,
                        p9sShockFirstExplosion.AddSeconds(p9sShockNumCasts * 5.6d)), false, true);
                yield break;
            case "Charibdys":
                foreach (var p in p9sCharybdisByCast)
                {
                    var origin = p.Caster.Cast is { } sp && sp.TargetId != 0ul && Actors.TryGetValue(sp.TargetId, out var t)
                        ? t.Actor.Position : p.Caster.Cast?.Location ?? p.Caster.Actor.Position;
                    yield return new(SbExMakeCast(rule, p.Caster, P9SCircle6, origin, 0f, p.Time), false, true);
                }
                foreach (var p in p9sCharybdisByEvent)
                    yield return new(SbExMakeCast(rule, viewer, P9SCircle6, p.Pos, 0f, p.Time), false, true);
                foreach (var z in P9SLiveCharybdisVoidzones())
                    yield return new(SbExMakeCast(rule, z, P9SCircle6, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f, default), false, true);
                yield break;
            case "Thunderbolt":
                if (Primary is { Actor.Dead: false })
                    foreach (var t in p9sThunderboltTargets)
                        if (!ReferenceEquals(t, viewer))
                            yield return new(SbExMakeCast(rule, t, P9SThunderboltCone, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position), default), false, true);
                yield break;
            case "EclipticMeteor":
                if (p9sMeteorSafezones.Count != 0)
                    yield return new(p9sMeteorSafezones[0].Safezone, false, true, SafeColor: true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P9SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "DualityOfDeath":
                if (Primary is { Actor.Dead: false })
                {
                    var isTarget = p9sDualityBaits.Any(b => ReferenceEquals(b, viewer));
                    if (isTarget)
                    {
                        if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 36f))
                            yield return new("GTFO from raid!");
                        if (Primary.Actor.TargetId == p9sDualityFirstFireTarget)
                            yield return new(viewer.Actor.Id != p9sDualityFirstFireTarget ? "Taunt!" : "Pass aggro!");
                    }
                    else if (p9sDualityBaits.Any(b => DistanceSquared(viewer.Actor.Position, b.Actor.Position) <= 36f))
                    {
                        yield return new("GTFO from tanks!");
                    }
                }
                yield break;
            case "DualspellFire":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p9sDualFireStacks, [])) yield return h;
                yield break;
            case "DualspellLightning":
                if (Primary is { Actor.Dead: false } && p9sDualLightningBaits.Count != 0)
                {
                    if (p9sDualLightningBaits.Any(b => ReferenceEquals(b.Target, viewer)
                        && SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer)
                            && b.Shape.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null).Contains(x.Actor.Actor.Position))))
                        yield return new("Bait away from raid!");
                    if (p9sDualLightningBaits.Any(b => !ReferenceEquals(b.Target, viewer)
                        && b.Shape.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, b.Target.Actor.Position), null).Contains(viewer.Actor.Position)))
                        yield return new("GTFO from baited aoe!");
                }
                yield break;
            case "ArchaicRockbreakerShockwave":
                if (P9SMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                yield break;
            case "ArchaicRockbreakerPairs":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p9sRockPairsStacks, [])) yield return h;
                yield break;
            case "ArchaicDemolish":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p9sDemolishStacks, [])) yield return h;
                yield break;
            case "LevinstrikeSummoningIcemeld":
                if (Primary is { Actor.Dead: false } && p9sIcemeldCurrent != null)
                {
                    if (ReferenceEquals(p9sIcemeldCurrent, viewer))
                    {
                        if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 400f))
                            yield return new("Bait away from raid!");
                    }
                    else if (DistanceSquared(viewer.Actor.Position, p9sIcemeldCurrent.Actor.Position) <= 400f)
                    {
                        yield return new("GTFO from baited aoe!");
                    }
                }
                yield break;
            case "LevinstrikeSummoningFiremeld":
                if (Primary is { Actor.Dead: false } && P9SActiveFiremeldTarget() is { } ft)
                {
                    if (ReferenceEquals(ft, viewer))
                    {
                        if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && DistanceSquared(x.Actor.Actor.Position, viewer.Actor.Position) <= 36f))
                            yield return new("Bait away from raid!");
                    }
                    else if (DistanceSquared(viewer.Actor.Position, ft.Actor.Position) <= 36f)
                    {
                        yield return new("GTFO from baited aoe!");
                    }
                }
                yield break;
            case "LevinstrikeSummoningShock":
            {
                var hint = Array.IndexOf(p9sShockSoakerOrder, viewer) switch
                {
                    0 => "Tower -> skip -> bait -> skip",
                    1 => "Skip -> tower -> skip -> bait",
                    2 => "Bait -> skip -> tower -> skip",
                    3 => "Skip -> bait -> skip -> tower",
                    _ => "",
                };
                if (hint.Length > 0) yield return new(hint, false);
                if (p9sShockNumTowers < p9sShockNumCasts)
                {
                    var inTower = DistanceSquared(viewer.Actor.Position, p9sShockExplodeOrder[p9sShockNumTowers]) <= 9f;
                    var shouldSoak = ReferenceEquals(p9sShockSoakerOrder[p9sShockNumTowers], viewer);
                    if (shouldSoak != inTower)
                        yield return new(shouldSoak ? "Soak the tower!" : "GTFO from tower!");
                }
                yield break;
            }
            case "BeastlyBile":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p9sBeastlyBileStacks, [])) yield return h;
                if (EwSavHas("Comet") && p9sBeastlyBileStacks.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    var comets = P9SCometActors().ToArray();
                    if (comets.Any(c => !P9SCometActive(c) && DistanceSquared(viewer.Actor.Position, c.Actor.Position) <= 36f))
                        yield return new("GTFO from normal comets!");
                    if (!comets.Any(c => P9SCometActive(c) && DistanceSquared(viewer.Actor.Position, c.Actor.Position) <= 36f))
                        yield return new("Bait to glowing comet!");
                }
                yield break;
            case "Thunderbolt":
                if (Primary is { Actor.Dead: false } && p9sThunderboltTargets.Count != 0)
                {
                    var isForbidden = slot is >= 0 and < 64 && (p9sThunderboltForbidden & (1UL << slot)) != 0ul;
                    var isTarget = p9sThunderboltTargets.Contains(viewer);
                    if (isForbidden)
                    {
                        if (isTarget) yield return new("Avoid baiting!");
                    }
                    else if (isTarget)
                    {
                        var shape = P9SThunderboltCone.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null);
                        if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && shape.Contains(x.Actor.Actor.Position)))
                            yield return new("Bait away from raid!");
                    }
                    if (p9sThunderboltTargets.Any(t => !ReferenceEquals(t, viewer)
                        && P9SThunderboltCone.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position), null).Contains(viewer.Actor.Position)))
                        yield return new("GTFO from baited aoe!");
                    if (isTarget && EwSavHas("Comet"))
                    {
                        var shape = P9SThunderboltCone.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null);
                        if (P9SCometActors().Any(c => shape.Contains(c.Actor.Position)))
                            yield return new("Aim away from comets!");
                    }
                }
                yield break;
            case "EclipticMeteor":
                if (p9sMeteorSafezones.Count != 0 && !p9sMeteorSafezones[0].Safezone.Contains(viewer.Actor.Position)
                    && DistanceSquared(p9sMeteorSafezones[0].Origin, viewer.Actor.Position) < 3600f)
                    yield return new("Hide behind obstacle!");
                yield break;
            case "ChimericSuccession":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p9sChimericStacks, p9sChimericSpreads)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> P9SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DualspellFire":
                if (p9sDualFireActive) yield return "Pairs";
                yield break;
            case "DualspellLightning":
                if (p9sDualLightningActive) yield return "Spread";
                yield break;
            case "DualspellIce":
                if (p9sDualIceMechanic != 0) yield return p9sDualIceMechanic == 1 ? "In" : "Out";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P9SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DualityOfDeath":
                if (Primary is { Actor.Dead: false })
                    foreach (var b in p9sDualityBaits)
                    {
                        if (!ReferenceEquals(b, viewer))
                            yield return new($"p9s/duality/{b.BirthOrder}", rule.Component, default, P9SCircle6, b.Actor.Position, 0f);
                        else
                            foreach (var (_, a) in SbExLivingParty())
                                if (!ReferenceEquals(a, viewer))
                                    yield return new($"p9s/duality/avoid/{a.BirthOrder}", rule.Component, default, P9SCircle6, a.Actor.Position, 0f);
                    }
                yield break;
            case "DualspellFire":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p9sDualFireStacks, [])) yield return z;
                yield break;
            case "DualspellLightning":
                if (Primary is { Actor.Dead: false })
                    foreach (var (t, shape) in p9sDualLightningBaits)
                    {
                        var width = ((RayRectangleTemplate)shape).MaxLocalX;
                        if (!ReferenceEquals(t, viewer))
                            yield return new($"p9s/light/{t.BirthOrder}", rule.Component, default, shape, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position));
                        else
                            foreach (var (_, a) in SbExLivingParty())
                                if (!ReferenceEquals(a, viewer))
                                {
                                    var dist = MathF.Sqrt(DistanceSquared(a.Actor.Position, Primary.Actor.Position));
                                    var halfAng = MathF.Asin(width / dist);
                                    yield return new($"p9s/light/avoid/{a.BirthOrder}", rule.Component, default,
                                        new FanTemplate(100f, 2f * halfAng), Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, a.Actor.Position));
                                }
                    }
                yield break;
            case "DualspellIce":
                if (p9sDualIceAoe is { } ice)
                    yield return new("p9s/ice", rule.Component, ice.Activation, ice.Shape, ice.Origin, 0f);
                yield break;
            case "ArchaicRockbreakerPairs":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p9sRockPairsStacks, [])) yield return z;
                yield break;
            case "ArchaicRockbreakerLine":
                foreach (var c in p9sRockLineCasters.Take(8))
                    yield return new($"p9s/rockline/{c.Caster.BirthOrder}", rule.Component, c.Activation, P9SCircle8, c.Origin, c.Rotation);
                yield break;
            case "ArchaicRockbreakerCombination":
                if (p9sCombAoes.Count != 0)
                {
                    var a = p9sCombAoes[0];
                    yield return new("p9s/comb", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "ArchaicDemolish":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p9sDemolishStacks, [])) yield return z;
                yield break;
            case "LevinstrikeSummoningIcemeld":
                if (Primary is { Actor.Dead: false } && p9sIcemeldCurrent != null)
                {
                    if (!ReferenceEquals(p9sIcemeldCurrent, viewer))
                        yield return new("p9s/icemeld", rule.Component, default, P9SCircle20, p9sIcemeldCurrent.Actor.Position, 0f);
                    else
                        foreach (var (_, a) in SbExLivingParty())
                            if (!ReferenceEquals(a, viewer))
                                yield return new($"p9s/icemeld/avoid/{a.BirthOrder}", rule.Component, default, P9SCircle20, a.Actor.Position, 0f);
                }
                yield break;
            case "LevinstrikeSummoningFiremeld":
                if (Primary is { Actor.Dead: false } && P9SActiveFiremeldTarget() is { } ft)
                {
                    if (!ReferenceEquals(ft, viewer))
                        yield return new("p9s/firemeld", rule.Component, default, P9SCircle6, ft.Actor.Position, 0f);
                    else
                        foreach (var (_, a) in SbExLivingParty())
                            if (!ReferenceEquals(a, viewer))
                                yield return new($"p9s/firemeld/avoid/{a.BirthOrder}", rule.Component, default, P9SCircle6, a.Actor.Position, 0f);
                }
                yield break;
            case "LevinstrikeSummoningShock":
                if (p9sShockNumCasts < p9sShockExplodeOrder.Length)
                    yield return new("p9s/shock", rule.Component, p9sShockFirstExplosion.AddSeconds(p9sShockNumCasts * 5.6d),
                        P9SCircle6, p9sShockExplodeOrder[p9sShockNumCasts], 0f);
                yield break;
            case "Charibdys":
                foreach (var p in p9sCharybdisByCast)
                {
                    var origin = p.Caster.Cast is { } sp && sp.TargetId != 0ul && Actors.TryGetValue(sp.TargetId, out var t)
                        ? t.Actor.Position : p.Caster.Cast?.Location ?? p.Caster.Actor.Position;
                    yield return new($"p9s/charyb/cast/{p.Caster.BirthOrder}", rule.Component, p.Time, P9SCircle6, origin, 0f);
                }
                for (var i = 0; i < p9sCharybdisByEvent.Count; ++i)
                    yield return new($"p9s/charyb/ev/{i}", rule.Component, p9sCharybdisByEvent[i].Time, P9SCircle6, p9sCharybdisByEvent[i].Pos, 0f);
                foreach (var z in P9SLiveCharybdisVoidzones())
                    yield return new($"p9s/charyb/vz/{z.BirthOrder}", rule.Component, default, P9SCircle6,
                        DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f);
                yield break;
            case "BeastlyBile":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p9sBeastlyBileStacks, [])) yield return z;
                yield break;
            case "Thunderbolt":
                if (Primary is { Actor.Dead: false })
                    foreach (var t in p9sThunderboltTargets)
                    {
                        if (!ReferenceEquals(t, viewer))
                            yield return new($"p9s/tbolt/{t.BirthOrder}", rule.Component, default, P9SThunderboltCone, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position));
                        else
                            foreach (var (_, a) in SbExLivingParty())
                                if (!ReferenceEquals(a, viewer))
                                    yield return new($"p9s/tbolt/avoid/{a.BirthOrder}", rule.Component, default,
                                        new FanTemplate(100f, 45f * MathConstants.DegToRad), Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, a.Actor.Position));
                    }
                yield break;
            case "EclipticMeteor":
                if (p9sMeteorSafezones.Count != 0)
                    yield return new($"p9s/meteor/{p9sMeteorSafezones[0].Safezone.Generation}", rule.Component,
                        p9sMeteorSafezones[0].Safezone.Activation, p9sMeteorSafezones[0].Safezone.Shape, p9sMeteorSafezones[0].Safezone.Origin, 0f);
                yield break;
            case "ChimericSuccession":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p9sChimericStacks, p9sChimericSpreads)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> P9SDamage(BozjaRule rule) => rule.Component switch
    {
        "DualspellFire" => EwExUniformStackSpreadDamage(p9sDualFireStacks, []),
        "ArchaicRockbreakerPairs" => EwExUniformStackSpreadDamage(p9sRockPairsStacks, []),
        "ArchaicDemolish" => EwExUniformStackSpreadDamage(p9sDemolishStacks, []),
        "BeastlyBile" => EwExUniformStackSpreadDamage(p9sBeastlyBileStacks, []),
        "ChimericSuccession" => EwExUniformStackSpreadDamage(p9sChimericStacks, p9sChimericSpreads),
        _ => [],
    };

    private IEnumerable<(Vector3 From, Vector3 To)> P9SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ArchaicRockbreakerShockwave" && p9sArenaWalls != null)
        {
            var walls = p9sArenaWalls.Select(w => new WindurstSafeWall(w.Vertex1, w.Vertex2)).ToArray();
            var from = viewer.Actor.Position;
            var dx = from.X - EndwalkerSavageCatalog.Center.X;
            var dz = from.Z - EndwalkerSavageCatalog.Center.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len > 1e-6f)
            {
                var dir = new Vector3(dx / len, 0f, dz / len);
                var mv = WindurstKnockbackHelper.ResolveSafeWallMovement(
                    from, dir, 21f, viewer.Actor.HitboxRadius, walls,
                    (o, d) => p9sArenaPoly.Raycast(o.X - p9sArenaPolyCenter.X, o.Z - p9sArenaPolyCenter.Z, d.X, d.Z));
                if (mv.From != mv.To)
                    yield return mv;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P9SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ArchaicRockbreakerCombination" && p9sCombNumCasts == 0 && p9sCombAoes.Count > 0
            && ReferenceEquals(p9sCombAoes[0].Shape, P9SCombOut) && EwSavHas("ArchaicRockbreakerLine") && p9sRockLineNumCasts == 0)
        {
            foreach (var spot in P9SCombinationSafeSpots(p9sCombAoes[0].Origin))
                yield return (viewer.Actor.Position, spot, true, false);
        }
    }

    private IEnumerable<Vector3> P9SCombinationSafeSpots(Vector3 origin)
    {
        var forbidden = new List<(float Min, float Max)>();
        const float ringRadius = 12f + 0.25f;
        foreach (var line in p9sRockLineCasters.Take(8))
        {
            var oox = line.Origin.X - origin.X;
            var ooz = line.Origin.Z - origin.Z;
            var centerAngle = MathF.Atan2(oox, ooz);
            var lenSq = oox * oox + ooz * ooz;
            var cos = (lenSq + ringRadius * ringRadius - 64f) / (2f * MathF.Sqrt(lenSq) * ringRadius);
            if (cos is <= 1f and >= -1f)
            {
                var halfW = MathF.Acos(cos);
                var min = centerAngle - halfW;
                var max = centerAngle + halfW;
                if (min < -MathF.PI)
                {
                    P9SAddSegment(forbidden, min + MathF.Tau, MathF.PI);
                    min = -MathF.PI;
                }
                if (max > MathF.PI)
                {
                    P9SAddSegment(forbidden, -MathF.PI, max - MathF.Tau);
                    max = MathF.PI;
                }
                P9SAddSegment(forbidden, min, max);
            }
        }
        if (forbidden.Count == 0) yield break;

        var allowed = new List<(float Min, float Max)>();
        var last = forbidden[^1];
        if (forbidden[0].Min > -MathF.PI)
            allowed.Add((last.Max - MathF.Tau, forbidden[0].Min));
        for (var i = 1; i < forbidden.Count; ++i)
            allowed.Add((forbidden[i - 1].Max, forbidden[i].Min));
        if (last.Max < MathF.PI)
            allowed.Add((last.Max, forbidden[0].Min + MathF.Tau));

        foreach (var (min, max) in allowed)
        {
            var mid = (min + max) * 0.5f;
            var (sin, cos) = MathF.SinCos(mid);
            yield return origin + new Vector3(sin * ringRadius, 0f, cos * ringRadius);
        }
    }

    private static void P9SAddSegment(List<(float Min, float Max)> segments, float min, float max)
    {
        if (min >= max) return;
        var idx = 0;
        while (idx < segments.Count && segments[idx].Max < min) ++idx;
        if (idx == segments.Count || segments[idx].Min > max)
        {
            segments.Insert(idx, (min, max));
            return;
        }
        min = MathF.Min(min, segments[idx].Min);
        var removeFrom = idx + 1;
        var lastOverlap = idx;
        while (lastOverlap + 1 < segments.Count && segments[lastOverlap + 1].Min <= max) ++lastOverlap;
        max = MathF.Max(max, segments[lastOverlap].Max);
        segments[idx] = (min, max);
        if (lastOverlap > idx)
            segments.RemoveRange(removeFrom, lastOverlap - idx);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P9SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DualityOfDeath":
                if (Primary is { Actor.Dead: false } && p9sDualityBaits.Any(b => ReferenceEquals(b, viewer)))
                    yield return (SbExMakeCast(rule, viewer, P9SCircle6, viewer.Actor.Position, 0f, default), false, false);
                yield break;
            case "DualspellFire":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p9sDualFireStacks, [])) yield return (cast, safe, false);
                yield break;
            case "DualspellLightning":
                if (Primary is { Actor.Dead: false })
                    foreach (var (t, shape) in p9sDualLightningBaits)
                        if (ReferenceEquals(t, viewer))
                            yield return (SbExMakeCast(rule, viewer, shape, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), default), false, false);
                yield break;
            case "ArchaicRockbreakerPairs":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p9sRockPairsStacks, [])) yield return (cast, safe, false);
                yield break;
            case "ArchaicDemolish":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p9sDemolishStacks, [])) yield return (cast, safe, false);
                yield break;
            case "LevinstrikeSummoningIcemeld":
                if (Primary is { Actor.Dead: false } && ReferenceEquals(p9sIcemeldCurrent, viewer))
                    yield return (SbExMakeCast(rule, viewer, P9SCircle20, viewer.Actor.Position, 0f, default), false, false);
                yield break;
            case "LevinstrikeSummoningFiremeld":
                if (Primary is { Actor.Dead: false } && ReferenceEquals(P9SActiveFiremeldTarget(), viewer))
                    yield return (SbExMakeCast(rule, viewer, P9SCircle6, viewer.Actor.Position, 0f, default), false, false);
                yield break;
            case "LevinstrikeSummoningShock":
                if (p9sShockNumTowers < p9sShockNumCasts)
                    yield return (SbExMakeCast(rule, viewer, P9SCircle3, p9sShockExplodeOrder[p9sShockNumTowers], 0f, default),
                        ReferenceEquals(p9sShockSoakerOrder[p9sShockNumTowers], viewer), false);
                yield break;
            case "BeastlyBile":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p9sBeastlyBileStacks, [])) yield return (cast, safe, false);
                yield break;
            case "Thunderbolt":
                if (Primary is { Actor.Dead: false } && p9sThunderboltTargets.Contains(viewer))
                    yield return (SbExMakeCast(rule, viewer, P9SThunderboltCone, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), default), false, false);
                yield break;
            case "ChimericSuccession":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p9sChimericStacks, p9sChimericSpreads)) yield return (cast, safe, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P9SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DualityOfDeath":
                if (Primary is { Actor.Dead: false })
                    foreach (var b in p9sDualityBaits)
                        yield return (b, false, false);
                yield break;
            case "DualspellFire":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p9sDualFireStacks, [])) yield return p;
                yield break;
            case "DualspellLightning":
                if (Primary is { Actor.Dead: false })
                    foreach (var (t, _) in p9sDualLightningBaits)
                        yield return (t, false, false);
                yield break;
            case "ArchaicRockbreakerPairs":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p9sRockPairsStacks, [])) yield return p;
                yield break;
            case "ArchaicDemolish":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p9sDemolishStacks, [])) yield return p;
                yield break;
            case "LevinstrikeSummoningIcemeld":
                if (Primary is { Actor.Dead: false } && p9sIcemeldCurrent != null)
                    yield return (p9sIcemeldCurrent, false, false);
                yield break;
            case "LevinstrikeSummoningFiremeld":
                if (Primary is { Actor.Dead: false } && P9SActiveFiremeldTarget() is { } ft)
                    yield return (ft, false, false);
                yield break;
            case "BeastlyBile":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p9sBeastlyBileStacks, [])) yield return p;
                yield break;
            case "Thunderbolt":
                if (Primary is { Actor.Dead: false })
                    foreach (var t in p9sThunderboltTargets)
                        yield return (t, false, false);
                yield break;
            case "ChimericSuccession":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p9sChimericStacks, p9sChimericSpreads)) yield return p;
                yield break;
        }
    }
}
