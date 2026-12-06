using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P12S2PalladianGraspRect = new RectangleTemplate(20f, 30f);
    private static readonly GeometryTemplate P12S2GeoLineRect = RayRectangleTemplate.Symmetric(4f, 20f);
    private static readonly GeometryTemplate P12S2Circle1 = new CircleTemplate(1f);
    private static readonly GeometryTemplate P12S2Circle2 = new CircleTemplate(2f);
    private static readonly GeometryTemplate P12S2Circle3 = new CircleTemplate(3f);
    private static readonly GeometryTemplate P12S2Circle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P12S2Circle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P12S2Circle20 = new CircleTemplate(20f);
    private static readonly GeometryTemplate P12S2Donut3_7 = new DonutTemplate(3f, 7f);
    private static readonly GeometryTemplate P12S2UltimaBlowRect = RayRectangleTemplate.Symmetric(6f, 20f);
    private static readonly GeometryTemplate P12S2PalladianRayCone = new FanTemplate(100f, 30f * MathConstants.DegToRad);

    private static readonly Vector3[] P12S2RayDummies = [new(92f, 0f, 92f), new(108f, 0f, 92f)];

    // PalladianGrasp
    private ulong p12s2PalladianFirstTargetId;
    private int p12s2PalladianNumCasts;

    // CrushHelm
    internal int p12s2CrushSmallHits;
    internal int p12s2CrushLargeHits;
    private DateTime p12s2CrushLastSmallHit;

    // MissingLink (Chains)
    internal bool p12s2MissingLinkAssigned;
    private readonly BozjaActor?[] p12s2MissingLinkPartner = new BozjaActor?[8];
    private int p12s2MissingLinkNumCasts;

    // Geocentrism
    internal int p12s2GeoConcurrent;
    private int p12s2GeoNumCasts;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> p12s2GeoAoes = [];

    // DivineExcoriation
    private readonly List<EwExSpreadEntry> p12s2DivineSpreads = [];
    internal bool p12s2DivineActive => p12s2DivineSpreads.Count > 0;

    // GaiaochosEnd
    internal bool p12s2GaiaochosFinished;

    // UltimaRay / DemiParhelion / Implode / EkpyrosisProximity counters
    private int p12s2UltimaRayNumCasts;
    private int p12s2DemiParhelionNumCasts;
    internal int p12s2ImplodeCasters => Casts.Count(c => c.Rule.Component == "Implode");
    private int p12s2ImplodeNumCasts;
    private int p12s2EkpyrosisProxVNumCasts;
    private int p12s2EkpyrosisProxHNumCasts;

    // UltimaBlow
    private readonly List<(BozjaActor Source, BozjaActor Target)> p12s2UltimaBlowTethers = [];
    private ulong p12s2UltimaBlowVuln;
    private int p12s2UltimaBlowNumCasts;

    // ClassicalConcepts 1 & 2
    private bool p12s2ClassicalInvert;
    internal int p12s2NumPlayerTethers;
    internal int p12s2NumShapeTethers;
    private bool p12s2ClassicalShowShapes = true;
    private bool p12s2ClassicalShowTethers = true;
    private readonly (Vector3 Hexa, Vector3 Tri, Vector3 Sq)[] p12s2ClassicalResolved = new (Vector3, Vector3, Vector3)[4];
    private readonly (int Column, int Debuff /* 0=None, 1=Alpha, 2=Beta */, int PartnerSlot)[] p12s2ClassicalStates = new (int, int, int)[8];

    // PalladianRay
    private int p12s2RayBaitNumCasts;
    private readonly List<(Vector3 Origin, float Rotation)> p12s2RayAoes = [];
    private int p12s2RayAoeNumCasts;
    internal int p12s2RayConcurrent => p12s2RayAoes.Count;

    // CaloricTheory 1
    private ulong p12s2Caloric1InitialMarkers;
    private readonly List<EwExStackEntry> p12s2Caloric1Part1Stacks = [];
    private readonly List<EwExSpreadEntry> p12s2Caloric1Part1Spreads = [];
    private readonly List<EwExStackEntry> p12s2Caloric1Part2Stacks = [];
    internal bool p12s2Caloric1Part2Active => p12s2Caloric1Part2Stacks.Count > 0;
    private ulong p12s2Caloric1Part3SpreadsMask;
    private readonly List<EwExStackEntry> p12s2Caloric1Part3StacksList = [];
    private readonly List<EwExSpreadEntry> p12s2Caloric1Part3SpreadsList = [];
    internal int p12s2Caloric1Part3Stacks => p12s2Caloric1Part3StacksList.Count;
    internal bool p12s2Caloric1Part3Active => p12s2Caloric1Part3StacksList.Count > 0 || p12s2Caloric1Part3SpreadsList.Count > 0;

    // CaloricTheory 2
    private readonly List<EwExStackEntry> p12s2Caloric2Part1Stacks = [];
    private readonly List<EwExSpreadEntry> p12s2Caloric2Part1Spreads = [];
    private readonly List<EwExStackEntry> p12s2Caloric2Part2Stacks = [];
    private readonly List<EwExSpreadEntry> p12s2Caloric2Part2Spreads = [];
    internal bool p12s2Caloric2Part2Done;

    // Ekpyrosis
    private readonly List<(Vector3 Next, Vector3 Advance, DateTime NextExp, int Left)> p12s2EkpyrosisLines = [];
    private readonly List<(Vector3 Origin, DateTime Activation, bool Danger)> p12s2EkpyrosisPublished = [];
    private int p12s2EkpyrosisVersion;
    private int p12s2EkpyrosisLastVersion;
    private int p12s2EkpyrosisLastCount;
    private int p12s2EkpyrosisExaNumCasts;
    private readonly List<EwExSpreadEntry> p12s2EkpyrosisSpreads = [];
    internal bool p12s2EkpyrosisSpreadActive => p12s2EkpyrosisSpreads.Count > 0;

    // Pangenesis
    private readonly (int UnstableCount, int Color /* 0=None, 1=Light, 2=Dark */, DateTime ColorExpire, int AssignedSide, bool SoakedPrimary)[] p12s2PangStates = new (int, int, DateTime, int, bool)[8];
    private readonly List<(BozjaCast Cast, int Color, ulong Forbidden)> p12s2PangTowers = [];
    private int p12s2PangFirstLeftTower;
    private int p12s2PangNumCasts;

    // FactorIn
    private readonly List<(BozjaActor Source, BozjaActor Target)> p12s2FactorSlimes = [];
    private ulong p12s2FactorForbidden;
    private int p12s2FactorNumCasts;

    internal void P12S2SetArenaSmall()
    {
        Center = EndwalkerSavageCatalog.P12S2SmallCenter;
        Arena = EndwalkerSavageCatalog.P12S2SmallArena;
        ewSavSampleRadius = 7f;
    }

    internal void P12S2SetArenaDefault()
    {
        Center = EndwalkerSavageCatalog.P12S2DefaultCenter;
        Arena = EndwalkerSavageCatalog.P12S2DefaultArena;
        ewSavSampleRadius = 20f;
    }

    private void ClearP12S2()
    {
        ClearP12S2Rule("PalladianGrasp");
        ClearP12S2Rule("CrushHelm");
        ClearP12S2Rule("MissingLink");
        ClearP12S2Rule("UltimaRay");
        ClearP12S2Rule("DemiParhelion");
        ClearP12S2Rule("Geocentrism");
        ClearP12S2Rule("DivineExcoriation");
        ClearP12S2Rule("GaiaochosEnd");
        ClearP12S2Rule("UltimaBlow");
        ClearP12S2Rule("ClassicalConcepts1");
        ClearP12S2Rule("Implode");
        ClearP12S2Rule("PalladianRayBait");
        ClearP12S2Rule("PalladianRayAOE");
        ClearP12S2Rule("CaloricTheory1Part1");
        ClearP12S2Rule("CaloricTheory1Part2");
        ClearP12S2Rule("CaloricTheory1Part3");
        ClearP12S2Rule("CaloricTheory2Part1");
        ClearP12S2Rule("CaloricTheory2Part2");
        ClearP12S2Rule("EkpyrosisProximityH");
        ClearP12S2Rule("EkpyrosisProximityV");
        ClearP12S2Rule("EkpyrosisExaflare");
        ClearP12S2Rule("EkpyrosisSpread");
        ClearP12S2Rule("Pangenesis");
        ClearP12S2Rule("FactorIn");
    }

    private void ClearP12S2Rule(string component)
    {
        switch (component)
        {
            case "PalladianGrasp":
                p12s2PalladianFirstTargetId = 0;
                p12s2PalladianNumCasts = 0;
                break;
            case "CrushHelm":
                p12s2CrushSmallHits = 0;
                p12s2CrushLargeHits = 0;
                p12s2CrushLastSmallHit = default;
                break;
            case "MissingLink":
                p12s2MissingLinkAssigned = false;
                Array.Clear(p12s2MissingLinkPartner);
                p12s2MissingLinkNumCasts = 0;
                break;
            case "UltimaRay":
                p12s2UltimaRayNumCasts = 0;
                break;
            case "DemiParhelion":
                p12s2DemiParhelionNumCasts = 0;
                break;
            case "Geocentrism":
                p12s2GeoConcurrent = 0;
                p12s2GeoNumCasts = 0;
                p12s2GeoAoes.Clear();
                break;
            case "DivineExcoriation":
                p12s2DivineSpreads.Clear();
                break;
            case "GaiaochosEnd":
                p12s2GaiaochosFinished = false;
                break;
            case "UltimaBlow":
                p12s2UltimaBlowTethers.Clear();
                p12s2UltimaBlowVuln = 0;
                p12s2UltimaBlowNumCasts = 0;
                break;
            case "ClassicalConcepts1":
            case "ClassicalConcepts2":
                p12s2ClassicalInvert = false;
                p12s2NumPlayerTethers = 0;
                p12s2NumShapeTethers = 0;
                p12s2ClassicalShowShapes = true;
                p12s2ClassicalShowTethers = true;
                Array.Clear(p12s2ClassicalResolved);
                for (var i = 0; i < p12s2ClassicalStates.Length; ++i)
                    p12s2ClassicalStates[i] = (-1, 0, -1);
                break;
            case "Implode":
                p12s2ImplodeNumCasts = 0;
                break;
            case "PalladianRayBait":
                p12s2RayBaitNumCasts = 0;
                break;
            case "PalladianRayAOE":
                p12s2RayAoes.Clear();
                p12s2RayAoeNumCasts = 0;
                break;
            case "CaloricTheory1Part1":
                p12s2Caloric1InitialMarkers = 0;
                p12s2Caloric1Part1Stacks.Clear();
                p12s2Caloric1Part1Spreads.Clear();
                break;
            case "CaloricTheory1Part2":
                p12s2Caloric1Part2Stacks.Clear();
                break;
            case "CaloricTheory1Part3":
                p12s2Caloric1Part3SpreadsMask = 0;
                p12s2Caloric1Part3StacksList.Clear();
                p12s2Caloric1Part3SpreadsList.Clear();
                break;
            case "CaloricTheory2Part1":
                p12s2Caloric2Part1Stacks.Clear();
                p12s2Caloric2Part1Spreads.Clear();
                break;
            case "CaloricTheory2Part2":
                p12s2Caloric2Part2Stacks.Clear();
                p12s2Caloric2Part2Spreads.Clear();
                p12s2Caloric2Part2Done = false;
                break;
            case "EkpyrosisProximityH":
                p12s2EkpyrosisProxHNumCasts = 0;
                break;
            case "EkpyrosisProximityV":
                p12s2EkpyrosisProxVNumCasts = 0;
                break;
            case "EkpyrosisExaflare":
                p12s2EkpyrosisLines.Clear();
                p12s2EkpyrosisPublished.Clear();
                p12s2EkpyrosisVersion = p12s2EkpyrosisLastVersion = p12s2EkpyrosisLastCount = 0;
                p12s2EkpyrosisExaNumCasts = 0;
                break;
            case "EkpyrosisSpread":
                p12s2EkpyrosisSpreads.Clear();
                break;
            case "Pangenesis":
                Array.Clear(p12s2PangStates);
                p12s2PangTowers.Clear();
                p12s2PangFirstLeftTower = 0;
                p12s2PangNumCasts = 0;
                break;
            case "FactorIn":
                p12s2FactorSlimes.Clear();
                p12s2FactorForbidden = 0;
                p12s2FactorNumCasts = 0;
                break;
        }
    }

    private void P12S2OnRuleAdded(BozjaRule rule)
    {
        if (rule.Component == "ClassicalConcepts1")
        {
            p12s2ClassicalInvert = false;
            p12s2ClassicalShowShapes = true;
            p12s2ClassicalShowTethers = true;
            P12S2TryResolveClassicalShapes();
        }
        else if (rule.Component == "ClassicalConcepts2")
        {
            p12s2ClassicalInvert = true;
            p12s2ClassicalShowShapes = true;
            p12s2ClassicalShowTethers = true;
            P12S2TryResolveClassicalShapes();
        }
        else if (rule.Component == "EkpyrosisSpread")
        {
            var act = EndwalkerSavageTimeline?.NextTransitionWithFlag(Scripting.ScriptTimelineHint.Raidwide) ?? DateTime.MaxValue;
            foreach (var (_, p) in SbExLivingParty(true))
                p12s2EkpyrosisSpreads.Add(new(p, 6f, act));
        }
    }

    private void ReplayP12S2Rule(BozjaRule rule)
    {
        if (rule.Component is "ClassicalConcepts1" or "ClassicalConcepts2")
            P12S2TryResolveClassicalShapes();
    }

    private void P12S2Created(BozjaActor actor)
    {
        if ((EwSavHas("ClassicalConcepts1") || EwSavHas("ClassicalConcepts2")) && actor.Actor.Oid is 0x3F37u or 0x3F38u or 0x3F39u)
            P12S2TryResolveClassicalShapes();
    }

    private static bool P12S2ShapesAreNeighbours(BozjaActor l, BozjaActor r)
        => MathF.Abs(MathF.Abs(l.Actor.Position.X - r.Actor.Position.X) + MathF.Abs(l.Actor.Position.Z - r.Actor.Position.Z) - 8f) <= 1f;

    private void P12S2TryResolveClassicalShapes()
    {
        var hexa = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F38u).ToList();
        var tri = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F37u).ToList();
        var sq = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F39u).ToList();
        if (hexa.Count + tri.Count + sq.Count != 12) return;

        for (var col = 0; col < 4; ++col)
        {
            var h = hexa.FirstOrDefault(x => MathF.Abs(x.Actor.Position.X - (88f + col * 8f)) <= 1f);
            if (h == null) continue;
            var t = tri.Where(s => P12S2ShapesAreNeighbours(s, h)).MinBy(s => hexa.Count(hx => P12S2ShapesAreNeighbours(hx, s)));
            var s2 = sq.Where(s => P12S2ShapesAreNeighbours(s, h)).MinBy(s => hexa.Count(hx => P12S2ShapesAreNeighbours(hx, s)));
            p12s2ClassicalResolved[col] = (h.Actor.Position, t?.Actor.Position ?? default, s2?.Actor.Position ?? default);
        }
    }

    private void UpdateP12S2()
    {
        if (EwSavHas("EkpyrosisExaflare"))
            P12S2RebuildEkpyrosisCache();
    }

    private void P12S2RebuildEkpyrosisCache()
    {
        if (p12s2EkpyrosisLastCount == p12s2EkpyrosisLines.Count && p12s2EkpyrosisVersion == p12s2EkpyrosisLastVersion)
            return;
        p12s2EkpyrosisPublished.Clear();
        for (var i = 0; i < p12s2EkpyrosisLines.Count; ++i)
        {
            var line = p12s2EkpyrosisLines[i];
            var num = Math.Min(line.Left, 2);
            var pos = line.Next;
            var time = line.NextExp > Now ? line.NextExp : Now;
            for (var j = 1; j < num; ++j)
            {
                pos += line.Advance;
                time = time.AddSeconds(2.1d);
                p12s2EkpyrosisPublished.Add((SbExQuantized(pos), time, false));
            }
        }
        for (var i = 0; i < p12s2EkpyrosisLines.Count; ++i)
        {
            var line = p12s2EkpyrosisLines[i];
            if (line.Left != 0)
                p12s2EkpyrosisPublished.Add((SbExQuantized(line.Next), line.NextExp, true));
        }
        p12s2EkpyrosisLastCount = p12s2EkpyrosisLines.Count;
        p12s2EkpyrosisLastVersion = p12s2EkpyrosisVersion;
    }

    private void P12S2MapEffect(byte index, uint state)
    {
        if (EwSavHas("GaiaochosEnd") && index == 9 && state == 0x02000001u)
            p12s2GaiaochosFinished = true;
    }

    private void P12S2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        var slot = PartySlot(actor.Actor.Id);
        if (gain)
        {
            if ((onlyRule == null || onlyRule.Component is "ClassicalConcepts1" or "ClassicalConcepts2")
                && (EwSavHas("ClassicalConcepts1") || EwSavHas("ClassicalConcepts2")) && slot is >= 0 and < 8)
            {
                var debuff = status.Id switch
                {
                    3560u => 1,
                    3561u => 2,
                    _ => 0,
                };
                if (debuff != 0)
                    p12s2ClassicalStates[slot].Debuff = debuff;
            }
            if ((onlyRule == null || onlyRule.Component == "CaloricTheory1Part2") && EwSavHas("CaloricTheory1Part2") && status.Id == 3590u)
                p12s2Caloric1Part2Stacks.Add(new(actor, 7f, status.ExpiresAt, 2, int.MaxValue, 0ul));
            if ((onlyRule == null || onlyRule.Component == "CaloricTheory1Part3") && EwSavHas("CaloricTheory1Part3"))
            {
                switch (status.Id)
                {
                    case 3590u:
                        if (status.ExpiresAt > Now.AddSeconds(1d))
                            p12s2Caloric1Part3StacksList.Add(new(actor, 7f, status.ExpiresAt, 2, int.MaxValue, p12s2Caloric1Part3SpreadsMask));
                        break;
                    case 3591u:
                        p12s2Caloric1Part3SpreadsList.Add(new(actor, 7f, status.ExpiresAt));
                        if (slot is >= 0 and < 64) p12s2Caloric1Part3SpreadsMask |= 1UL << slot;
                        break;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "CaloricTheory2Part2") && EwSavHas("CaloricTheory2Part2") && status.Id == 3592u)
            {
                if (status.Param > 1) p12s2Caloric2Part2Stacks.Add(new(actor, 7f, default, 2, int.MaxValue, 0ul));
                else p12s2Caloric2Part2Spreads.Add(new(actor, 7f, default));
            }
            if ((onlyRule == null || onlyRule.Component == "Pangenesis") && EwSavHas("Pangenesis") && slot is >= 0 and < 8)
            {
                switch (status.Id)
                {
                    case 3593u:
                        p12s2PangStates[slot].UnstableCount = status.Param;
                        break;
                    case 3576u or 3577u:
                        var col = status.Id == 3576u ? 1 : 2;
                        p12s2PangStates[slot].Color = col;
                        p12s2PangStates[slot].ColorExpire = status.ExpiresAt;
                        var isLeft = actor.Actor.Position.X < Center.X;
                        for (var i = 0; i < p12s2PangTowers.Count; ++i)
                        {
                            var tw = p12s2PangTowers[i];
                            if ((tw.Cast.Origin.X < Center.X) == isLeft)
                            {
                                var f = tw.Forbidden;
                                if (col == tw.Color) f |= 1UL << slot;
                                else f &= ~(1UL << slot);
                                p12s2PangTowers[i] = (tw.Cast, tw.Color, f);
                            }
                        }
                        break;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "FactorIn") && EwSavHas("FactorIn") && status.Id == 3594u && slot is >= 0 and < 64)
                p12s2FactorForbidden |= 1UL << slot;
        }
        else
        {
            if ((onlyRule == null || onlyRule.Component == "CaloricTheory2Part2") && EwSavHas("CaloricTheory2Part2") && status.Id == 3592u)
            {
                p12s2Caloric2Part2Stacks.RemoveAll(s => ReferenceEquals(s.Target, actor));
                p12s2Caloric2Part2Spreads.Add(new(actor, 7f, default));
            }
        }
    }

    private void P12S2Icon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("DivineExcoriation") && icon == 22u)
            p12s2DivineSpreads.Add(new(actor, 1f, Now.AddSeconds(3.1d)));
        if (EwSavHas("ClassicalConcepts1") || EwSavHas("ClassicalConcepts2"))
        {
            var col = icon switch
            {
                370u => 0,
                369u => 1,
                367u => 2,
                368u => 3,
                _ => -1,
            };
            var slot = PartySlot(actor.Actor.Id);
            if (col >= 0 && slot is >= 0 and < 8)
            {
                var partner = Array.FindIndex(p12s2ClassicalStates, s => s.Column == col);
                p12s2ClassicalStates[slot].Column = col;
                if (partner >= 0)
                {
                    p12s2ClassicalStates[slot].PartnerSlot = partner;
                    p12s2ClassicalStates[partner].PartnerSlot = slot;
                }
            }
        }
        if (EwSavHas("CaloricTheory1Part1") && icon == 303u)
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 64) p12s2Caloric1InitialMarkers |= 1UL << slot;
        }
    }

    private void P12S2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if (!cancel)
        {
            if ((onlyRule == null || onlyRule.Component == "MissingLink") && EwSavHas("MissingLink") && tether.Id == 9u)
            {
                p12s2MissingLinkAssigned = true;
                if (Actors.GetValueOrDefault(tether.Target) is { } target)
                {
                    P12S2SetMissingLink(source.Actor.Id, target);
                    P12S2SetMissingLink(target.Actor.Id, source);
                }
            }
            if ((onlyRule == null || onlyRule.Component == "UltimaBlow") && EwSavHas("UltimaBlow") && tether.Id == 1u)
            {
                if (Actors.GetValueOrDefault(tether.Target) is { } target)
                {
                    p12s2UltimaBlowTethers.Add((source, target));
                    var ts = PartySlot(tether.Target);
                    if (ts is >= 0 and < 64) p12s2UltimaBlowVuln |= 1UL << ts;
                }
            }
            if ((onlyRule == null || onlyRule.Component is "ClassicalConcepts1" or "ClassicalConcepts2")
                && (EwSavHas("ClassicalConcepts1") || EwSavHas("ClassicalConcepts2")))
            {
                if (tether.Id == 129u) ++p12s2NumPlayerTethers;
                else if (tether.Id == 1u)
                {
                    p12s2ClassicalShowShapes = false;
                    ++p12s2NumShapeTethers;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "FactorIn") && EwSavHas("FactorIn") && tether.Id == 84u)
            {
                if (Actors.GetValueOrDefault(tether.Target) is { } target)
                    p12s2FactorSlimes.Add((source, target));
            }
        }
        else
        {
            if ((onlyRule == null || onlyRule.Component == "MissingLink") && EwSavHas("MissingLink") && tether.Id == 9u)
            {
                P12S2SetMissingLink(source.Actor.Id, null);
                P12S2SetMissingLink(tether.Target, null);
            }
            if ((onlyRule == null || onlyRule.Component is "ClassicalConcepts1" or "ClassicalConcepts2")
                && (EwSavHas("ClassicalConcepts1") || EwSavHas("ClassicalConcepts2")))
            {
                if (tether.Id == 129u)
                {
                    --p12s2NumPlayerTethers;
                    p12s2ClassicalShowTethers = false;
                }
                else if (tether.Id == 1u)
                {
                    --p12s2NumShapeTethers;
                }
            }
            if ((onlyRule == null || onlyRule.Component == "FactorIn") && EwSavHas("FactorIn") && tether.Id == 84u)
            {
                p12s2FactorSlimes.RemoveAll(s => ReferenceEquals(s.Source, source));
            }
        }
    }

    private void P12S2SetMissingLink(ulong id, BozjaActor? partner)
    {
        var s = PartySlot(id);
        if (s is >= 0 and < 8) p12s2MissingLinkPartner[s] = partner;
    }

    private bool StartP12S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "PalladianGrasp":
                if (spell.ActionId == 33562u) p12s2PalladianFirstTargetId = actor.Actor.TargetId;
                return true;
            case "Geocentrism":
            {
                var geoAct = Activation(actor, 0.6f);
                void AddGeo(GeometryTemplate shape, Vector3 origin, float rot)
                    => p12s2GeoAoes.Add((shape, SbExQuantized(origin), rot, geoAct));
                switch (spell.ActionId)
                {
                    case 33577u:
                    {
                        var ang = -0.003f * MathConstants.DegToRad;
                        AddGeo(P12S2GeoLineRect, new(95f, 0f, 83f), ang);
                        AddGeo(P12S2GeoLineRect, new(100f, 0f, 83f), ang);
                        AddGeo(P12S2GeoLineRect, new(105f, 0f, 83f), ang);
                        p12s2GeoConcurrent = 3;
                        break;
                    }
                    case 33578u:
                    {
                        var pos = new Vector3(100f, 0f, 90f);
                        AddGeo(P12S2Circle2, pos, 0f);
                        AddGeo(P12S2Donut3_7, pos, 0f);
                        p12s2GeoConcurrent = 2;
                        break;
                    }
                    case 33579u:
                    {
                        var ang = 89.999f * MathConstants.DegToRad;
                        AddGeo(P12S2GeoLineRect, new(93f, 0f, 85f), ang);
                        AddGeo(P12S2GeoLineRect, new(93f, 0f, 90f), ang);
                        AddGeo(P12S2GeoLineRect, new(93f, 0f, 95f), ang);
                        p12s2GeoConcurrent = 3;
                        break;
                    }
                }
                return true;
            }
            case "CaloricTheory1Part1":
                if (spell.ActionId == 33597u && Actors.GetValueOrDefault(spell.TargetId) is { } fireTarget)
                {
                    var act = Activation(actor);
                    p12s2Caloric1Part1Stacks.Add(new(fireTarget, 7f, act, 2, int.MaxValue, 0ul));
                    foreach (var (ps, p) in SbExLivingParty(true))
                        if (ps < 0 || ps >= 64 || (p12s2Caloric1InitialMarkers & (1UL << ps)) == 0ul)
                            p12s2Caloric1Part1Spreads.Add(new(p, 7f, act));
                }
                return true;
            case "CaloricTheory2Part1":
                if (spell.ActionId == 34706u && Actors.GetValueOrDefault(spell.TargetId) is { } fTarget)
                    p12s2Caloric2Part1Stacks.Add(new(fTarget, 7f, Activation(actor), 1, 1, 0ul));
                else if (spell.ActionId == 33598u && Actors.GetValueOrDefault(spell.TargetId) is { } wTarget)
                    p12s2Caloric2Part1Spreads.Add(new(wTarget, 7f, Activation(actor)));
                return true;
            case "EkpyrosisExaflare":
                if (spell.ActionId == 33567u)
                {
                    p12s2EkpyrosisLines.Add((actor.Actor.Position, 8f * EwSavSinCos(spell.Rotation ?? actor.Actor.Rotation), Activation(actor), 5));
                    ++p12s2EkpyrosisVersion;
                }
                return true;
            case "Pangenesis":
                if (spell.ActionId is 33603u or 33604u)
                {
                    var isLight = spell.ActionId == 33603u;
                    var isLeft = actor.Actor.Position.X < Center.X;
                    var isPrimary = actor.Actor.Position.Z > 90f;
                    var towerColor = isLight ? 1 : 2;
                    if (p12s2PangFirstLeftTower == 0)
                    {
                        p12s2PangFirstLeftTower = isLeft == isLight ? 1 : 2;
                        for (var i = 0; i < 8; ++i)
                        {
                            p12s2PangStates[i].AssignedSide = p12s2PangStates[i].Color switch
                            {
                                1 => p12s2PangFirstLeftTower == 1 ? +1 : -1,
                                2 => p12s2PangFirstLeftTower == 1 ? -1 : +1,
                                _ => 0,
                            };
                        }
                    }
                    ulong mask = 0;
                    var actCheck = Activation(actor, 4d);
                    for (var i = 0; i < 8; ++i)
                    {
                        var st = p12s2PangStates[i];
                        var forbidden = isLeft ? st.AssignedSide > 0 : st.AssignedSide < 0;
                        forbidden |= st.Color == towerColor;
                        forbidden |= p12s2PangNumCasts switch
                        {
                            < 2 => st.UnstableCount == 0 || st.ColorExpire > actCheck,
                            < 6 => st.Color == 0 && isPrimary == (st.UnstableCount == 0),
                            _ => st.SoakedPrimary != isPrimary,
                        };
                        if (forbidden) mask |= 1UL << i;
                    }
                    p12s2PangTowers.Add((SbExMakeCast(rule, actor, P12S2Circle3, actor.Actor.Position, 0f, default), towerColor, mask));
                }
                return true;
            default:
                return true;
        }
    }

    private bool FinishP12S2(BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "CaloricTheory1Part1" && spell.ActionId == 33597u)
        {
            p12s2Caloric1Part1Stacks.Clear();
            p12s2Caloric1Part1Spreads.Clear();
            return true;
        }
        if (rule.Component == "CaloricTheory2Part1" && spell.ActionId is 34706u or 33598u)
        {
            p12s2Caloric2Part1Stacks.Clear();
            p12s2Caloric2Part1Spreads.Clear();
            return true;
        }
        return true;
    }

    private void P12S2Effect(BozjaActor caster, uint action, IReadOnlyList<ulong>? targets)
    {
        if (EwSavHas("PalladianGrasp") && action is 33564u or 33565u)
            ++p12s2PalladianNumCasts;
        if (EwSavHas("CrushHelm"))
        {
            if (action == 33560u && Now > p12s2CrushLastSmallHit.AddSeconds(0.2d))
            {
                ++p12s2CrushSmallHits;
                p12s2CrushLastSmallHit = Now;
            }
            else if (action == 33561u)
            {
                ++p12s2CrushLargeHits;
            }
        }
        if (EwSavHas("MissingLink") && action == 34182u)
            ++p12s2MissingLinkNumCasts;
        if (EwSavHas("UltimaRay") && action == 33584u)
            ++p12s2UltimaRayNumCasts;
        if (EwSavHas("DemiParhelion") && action == 33576u)
            ++p12s2DemiParhelionNumCasts;
        if (EwSavHas("Geocentrism") && action is 33580u or 33581u or 33620u)
            ++p12s2GeoNumCasts;
        if (EwSavHas("DivineExcoriation") && action == 33582u)
            p12s2DivineSpreads.Clear();
        if (EwSavHas("UltimaBlow") && action == 33608u)
            ++p12s2UltimaBlowNumCasts;
        if (EwSavHas("Implode") && action == 33587u)
            ++p12s2ImplodeNumCasts;
        if (EwSavHas("PalladianRayBait") && action == 33572u)
            ++p12s2RayBaitNumCasts;
        if (EwSavHas("PalladianRayAOE"))
        {
            if (action == 33572u)
                p12s2RayAoes.Add((SbExQuantized(caster.Actor.Position), caster.Actor.Rotation));
            else if (action == 33573u)
                ++p12s2RayAoeNumCasts;
        }
        if (EwSavHas("CaloricTheory1Part2") && action == 33594u)
            p12s2Caloric1Part2Stacks.Clear();
        if (EwSavHas("CaloricTheory1Part3"))
        {
            if (action == 33594u) p12s2Caloric1Part3StacksList.Clear();
            else if (action == 33595u) p12s2Caloric1Part3SpreadsList.Clear();
        }
        if (EwSavHas("CaloricTheory2Part2") && action == 33595u)
            p12s2Caloric2Part2Done = true;
        if (EwSavHas("EkpyrosisProximityH") && action == 34435u)
            ++p12s2EkpyrosisProxHNumCasts;
        if (EwSavHas("EkpyrosisProximityV") && action == 33569u)
            ++p12s2EkpyrosisProxVNumCasts;
        if (EwSavHas("EkpyrosisExaflare") && action is 33567u or 33568u)
        {
            ++p12s2EkpyrosisExaNumCasts;
            var pos = caster.Actor.Position;
            for (var i = 0; i < p12s2EkpyrosisLines.Count; ++i)
            {
                var l = p12s2EkpyrosisLines[i];
                if (P12S1AlmostEqualXZ(l.Next, pos, 1f))
                {
                    var left = l.Left - 1;
                    if (left <= 0)
                        p12s2EkpyrosisLines.RemoveAt(i);
                    else
                        p12s2EkpyrosisLines[i] = (pos + l.Advance, l.Advance, Now.AddSeconds(2.1d), left);
                    ++p12s2EkpyrosisVersion;
                    break;
                }
            }
        }
        if (EwSavHas("EkpyrosisSpread") && action == 33570u)
            p12s2EkpyrosisSpreads.Clear();
        if (EwSavHas("Pangenesis") && action is 33603u or 33604u)
        {
            ++p12s2PangNumCasts;
            var idx = p12s2PangTowers.FindIndex(t => P12S1AlmostEqualXZ(t.Cast.Origin, caster.Actor.Position, 1f));
            if (idx >= 0) p12s2PangTowers.RemoveAt(idx);
            if (targets != null)
            {
                foreach (var tid in targets)
                {
                    var slot = PartySlot(tid);
                    if (slot is >= 0 and < 8)
                    {
                        p12s2PangStates[slot].Color = 0;
                        p12s2PangStates[slot].AssignedSide = caster.Actor.Position.X < Center.X ? -1 : 1;
                        p12s2PangStates[slot].SoakedPrimary = caster.Actor.Position.Z > 90f;
                    }
                }
            }
        }
        if (EwSavHas("FactorIn") && action == 33607u)
            ++p12s2FactorNumCasts;
    }

    private BozjaActor? P12S2PalladianTarget()
        => Actors.GetValueOrDefault(p12s2PalladianNumCasts == 0 ? p12s2PalladianFirstTargetId : Primary?.Actor.TargetId ?? 0);

    private Vector3 P12S2PalladianOrigin(BozjaActor target)
        => Center + new Vector3(target.Actor.Position.X < Center.X ? -10f : 10f, 0f, 0f);

    private static Vector3 P12S2InvertPos(Vector3 p) => new(200f - p.X, 0f, 184f - p.Z);

    private (Vector3 Hexa, Vector3 Linked) P12S2ClassicalPlayerShapes(int slot)
    {
        if (!p12s2ClassicalShowShapes || slot is < 0 or >= 8) return (default, default);
        var st = p12s2ClassicalStates[slot];
        if (st.Column < 0 || st.Debuff == 0) return (default, default);
        var res = p12s2ClassicalResolved[st.Column];
        var linked = st.Debuff == 1 ? res.Tri : res.Sq;
        return p12s2ClassicalInvert ? (P12S2InvertPos(res.Hexa), P12S2InvertPos(linked)) : (res.Hexa, linked);
    }

    private IEnumerable<(Vector3 Origin, BozjaActor Target)> P12S2PalladianRayBaits()
    {
        for (var d = 0; d < P12S2RayDummies.Length; ++d)
        {
            var dummy = P12S2RayDummies[d];
            var count = 0;
            foreach (var (_, p) in SbExLivingParty().OrderBy(x => DistanceSquared(x.Actor.Actor.Position, dummy)).ThenBy(x => x.Slot))
            {
                if (count++ >= 4) break;
                yield return (dummy, p);
            }
        }
    }

    private IEnumerable<EwExBait> P12S2FactorActiveBaits()
    {
        var seenTargets = new HashSet<BozjaActor>();
        for (var i = 0; i < p12s2FactorSlimes.Count; ++i)
        {
            var (src, tgt) = p12s2FactorSlimes[i];
            if (src.Destroyed || !seenTargets.Add(tgt)) continue;
            yield return new(src, tgt, P12S2Circle20, default);
        }
    }

    private IEnumerable<BozjaAoe> P12S2Visible(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "PalladianGrasp":
                if (P12S2PalladianTarget() is { } pt)
                    yield return new(SbExMakeCast(rule, Primary, P12S2PalladianGraspRect, P12S2PalladianOrigin(pt), 0f, default), false, true, SafeColor: ReferenceEquals(pt, viewer));
                yield break;
            case "Geocentrism":
                foreach (var a in p12s2GeoAoes)
                    yield return new(SbExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false, true);
                yield break;
            case "UltimaBlow":
                if (PartySlot(viewer.Actor.Id) is var slot && slot >= 0 && slot < 64 && (p12s2UltimaBlowVuln & (1UL << slot)) != 0ul)
                    foreach (var (src, tgt) in p12s2UltimaBlowTethers)
                        if (!ReferenceEquals(tgt, viewer))
                            yield return new(SbExMakeCast(rule, src, P12S2UltimaBlowRect, src.Actor.Position, EwSavAngle(src.Actor.Position, tgt.Actor.Position), default), false, true);
                yield break;
            case "PalladianRayBait":
                foreach (var (dummy, tgt) in P12S2PalladianRayBaits())
                    if (!ReferenceEquals(tgt, viewer))
                        yield return new(SbExMakeCast(rule, Primary, P12S2PalladianRayCone, dummy, EwSavAngle(dummy, tgt.Actor.Position), default), false, true);
                yield break;
            case "PalladianRayAOE":
                foreach (var a in p12s2RayAoes)
                    yield return new(SbExMakeCast(rule, Primary, P12S2PalladianRayCone, a.Origin, a.Rotation, default), false, true);
                yield break;
            case "EkpyrosisExaflare":
                P12S2RebuildEkpyrosisCache();
                for (var i = 0; i < p12s2EkpyrosisPublished.Count; ++i)
                {
                    var (origin, act, danger) = p12s2EkpyrosisPublished[i];
                    yield return new(SbExMakeCast(rule, Primary, P12S2Circle6, origin, 0f, act), danger, true);
                }
                yield break;
            case "Pangenesis":
            {
                var pSlot = PartySlot(viewer.Actor.Id);
                var living = SbExLivingParty(true).ToArray();
                for (var i = 0; i < p12s2PangTowers.Count; ++i)
                {
                    var (cast, _, forbidden) = p12s2PangTowers[i];
                    var isForbidden = pSlot >= 0 && pSlot < 64 && (forbidden & (1UL << pSlot)) != 0ul;
                    if (isForbidden || (!cast.Contains(viewer.Actor.Position) && living.Count(p => cast.Contains(p.Actor.Actor.Position)) >= 2))
                        yield return new(cast, false, true);
                }
                yield break;
            }
            case "FactorIn":
                foreach (var a in EwExBaitVisible(viewer, rule, P12S2FactorActiveBaits(), true)) yield return a;
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P12S2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "PalladianGrasp":
                if (Primary != null)
                {
                    if (Primary.Actor.TargetId == p12s2PalladianFirstTargetId && EwSavRole(viewer) == 1)
                        yield return new(viewer.Actor.Id != p12s2PalladianFirstTargetId ? "Taunt!" : "Pass aggro!", true);
                    if (P12S2PalladianTarget() is { } pt)
                    {
                        var origin = P12S2PalladianOrigin(pt);
                        if (ReferenceEquals(viewer, pt))
                        {
                            if (SbExLivingParty().Any(p => !ReferenceEquals(p.Actor, viewer) && P12S2InHalfRect(p.Actor.Actor.Position, origin)))
                                yield return new("Bait away from raid!", true);
                        }
                        else if (P12S2InHalfRect(viewer.Actor.Position, origin))
                        {
                            yield return new("GTFO from cleaved side!", true);
                        }
                    }
                }
                yield break;
            case "MissingLink":
                if (slot is >= 0 and < 8 && p12s2MissingLinkPartner[slot] != null)
                    yield return new("Break the chains!", true);
                yield break;
            case "DivineExcoriation":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p12s2DivineSpreads)) yield return h;
                yield break;
            case "UltimaBlow":
                if (slot is >= 0 and < 64 && (p12s2UltimaBlowVuln & (1UL << slot)) != 0ul)
                {
                    var src = p12s2UltimaBlowTethers.FirstOrDefault(t => ReferenceEquals(t.Target, viewer)).Source;
                    var numHit = 0;
                    if (src != null)
                    {
                        var (sin, cos) = EwExDir(EwSavAngle(src.Actor.Position, viewer.Actor.Position));
                        numHit = SbExLivingParty().Count(p => !ReferenceEquals(p.Actor, viewer) && SbExRectCheck(p.Actor.Actor.Position, src.Actor.Position, sin, cos, 20f, 0f, 3f));
                    }
                    if (numHit == 0) yield return new("Hide behind partner!", true);
                    else if (numHit > 1) yield return new("Bait away from raid!", true);
                }
                else if (p12s2UltimaBlowTethers.Count > 0)
                {
                    var numHit = 0;
                    foreach (var (src, tgt) in p12s2UltimaBlowTethers)
                    {
                        var (sin, cos) = EwExDir(EwSavAngle(src.Actor.Position, tgt.Actor.Position));
                        if (SbExRectCheck(viewer.Actor.Position, src.Actor.Position, sin, cos, 20f, 0f, 3f))
                            ++numHit;
                    }
                    if (numHit == 0) yield return new("Intercept the charge!", true);
                    else if (numHit > 1) yield return new("GTFO from other charges!", true);
                }
                yield break;
            case "ClassicalConcepts1":
            case "ClassicalConcepts2":
            {
                var (hexa, linked) = P12S2ClassicalPlayerShapes(slot);
                if (hexa != default && linked != default)
                {
                    var soffX = linked.X - hexa.X;
                    var soffZ = linked.Z - hexa.Z;
                    var lenSq = soffX * soffX + soffZ * soffZ;
                    var len = MathF.Sqrt(lenSq);
                    if (len > 0.001f)
                    {
                        var dirX = soffX / len;
                        var dirZ = soffZ / len;
                        var poffX = viewer.Actor.Position.X - hexa.X;
                        var poffZ = viewer.Actor.Position.Z - hexa.Z;
                        var dot = poffX * dirX + poffZ * dirZ;
                        var ortho = -dirZ * poffX + dirX * poffZ;
                        if (dot < 0f || dot * dot > lenSq || MathF.Abs(ortho) > 1f)
                            yield return new("Stand between assigned shapes!", true);
                    }
                }
                yield break;
            }
            case "PalladianRayBait":
            {
                var baits = P12S2PalladianRayBaits().ToArray();
                foreach (var (dummy, tgt) in baits)
                {
                    if (!ReferenceEquals(tgt, viewer)) continue;
                    var rot = EwSavAngle(dummy, tgt.Actor.Position);
                    if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExConeCheck(p.Actor.Actor.Position, dummy, 100f, rot, 15f * MathConstants.DegToRad)))
                    {
                        yield return new("Bait away from raid!", true);
                        break;
                    }
                }
                foreach (var (dummy, tgt) in baits)
                {
                    if (ReferenceEquals(tgt, viewer)) continue;
                    if (SbExConeCheck(viewer.Actor.Position, dummy, 100f, EwSavAngle(dummy, tgt.Actor.Position), 15f * MathConstants.DegToRad))
                    {
                        yield return new("GTFO from baited aoe!", true);
                        break;
                    }
                }
                yield break;
            }
            case "CaloricTheory1Part1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p12s2Caloric1Part1Stacks, p12s2Caloric1Part1Spreads)) yield return h;
                yield break;
            case "CaloricTheory1Part2":
                if (p12s2Caloric1Part2Stacks.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return new("Stay still!", false);
                else
                    foreach (var h in EwExUniformStackSpreadHints(viewer, p12s2Caloric1Part2Stacks, [])) yield return h;
                yield break;
            case "CaloricTheory1Part3":
                if (p12s2Caloric1Part3SpreadsList.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    yield return new("Stay still!", false);
                }
                else
                {
                    yield return new(p12s2Caloric1Part3StacksList.Any(s => ReferenceEquals(s.Target, viewer)) ? "Stack with non-debuffed!" : "Stack with fire!", false);
                    foreach (var h in EwExUniformStackSpreadHints(viewer, p12s2Caloric1Part3StacksList, p12s2Caloric1Part3SpreadsList)) yield return h;
                }
                yield break;
            case "CaloricTheory2Part1":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p12s2Caloric2Part1Stacks, p12s2Caloric2Part1Spreads)) yield return h;
                yield break;
            case "CaloricTheory2Part2":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p12s2Caloric2Part2Stacks, p12s2Caloric2Part2Spreads)) yield return h;
                yield break;
            case "EkpyrosisSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p12s2EkpyrosisSpreads)) yield return h;
                yield break;
            case "Pangenesis":
                if (p12s2PangTowers.Count != 0)
                {
                    var living = SbExLivingParty(true).ToArray();
                    var gtfo = false;
                    var soak = false;
                    for (var i = 0; i < p12s2PangTowers.Count; ++i)
                    {
                        var (cast, _, forbidden) = p12s2PangTowers[i];
                        if (!cast.Contains(viewer.Actor.Position)) continue;
                        var isForbidden = slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul;
                        if (isForbidden || living.Count(p => cast.Contains(p.Actor.Actor.Position)) > 2)
                        {
                            gtfo = true;
                            break;
                        }
                        soak = true;
                    }
                    if (gtfo) yield return new("GTFO from tower!", true);
                    else if (soak) yield return new("Soak the tower!", false);
                    else if (p12s2PangTowers.Any(t => living.Count(p => t.Cast.Contains(p.Actor.Actor.Position)) < 2)
                        && p12s2PangTowers.Any(t => slot < 0 || slot >= 64 || (t.Forbidden & (1UL << slot)) == 0ul))
                        yield return new("Soak the tower!", true);
                }
                yield break;
            case "FactorIn":
                foreach (var h in EwExBaitHints(viewer, P12S2FactorActiveBaits(), true, p12s2FactorForbidden)) yield return h;
                yield break;
        }
    }

    private static bool P12S2InHalfRect(Vector3 p, Vector3 origin)
        => MathF.Abs(p.X - origin.X) <= 10f && MathF.Abs(p.Z - origin.Z) <= 15f;

    private IEnumerable<BozjaZone> P12S2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "MissingLink":
                if (slot is >= 0 and < 8 && p12s2MissingLinkPartner[slot] is { } mp)
                {
                    var delta = mp.Actor.Position - viewer.Actor.Position;
                    var dist = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    yield return new("p12s2/missinglink", rule.Component, Now.AddSeconds(10d),
                        new CircleTemplate(dist + 1f), mp.Actor.Position, 0f);
                }
                yield break;
            case "Geocentrism":
                for (var i = 0; i < p12s2GeoAoes.Count; ++i)
                {
                    var a = p12s2GeoAoes[i];
                    yield return new($"p12s2/geo/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "DivineExcoriation":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p12s2DivineSpreads)) yield return z;
                yield break;
            case "PalladianRayBait":
            {
                var living = SbExLivingParty().ToArray();
                var i = 0;
                foreach (var (dummy, tgt) in P12S2PalladianRayBaits())
                {
                    if (!ReferenceEquals(tgt, viewer))
                    {
                        yield return new($"p12s2/raybait/{i}", rule.Component, default, P12S2PalladianRayCone, dummy, EwSavAngle(dummy, tgt.Actor.Position));
                    }
                    else
                    {
                        foreach (var (_, a) in living)
                        {
                            if (ReferenceEquals(a, viewer)) continue;
                            yield return new($"p12s2/raybait/self/{i}/{a.BirthOrder}", rule.Component, default,
                                new SbExConeSdfTemplate(dummy, 100f, (float)Math.Atan2(a.Actor.Position.X - dummy.X, a.Actor.Position.Z - dummy.Z), 15f * MathConstants.DegToRad), dummy, 0f);
                        }
                    }
                    ++i;
                }
                yield break;
            }
            case "PalladianRayAOE":
                for (var i = 0; i < p12s2RayAoes.Count; ++i)
                    yield return new($"p12s2/rayaoe/{i}", rule.Component, default, P12S2PalladianRayCone, p12s2RayAoes[i].Origin, p12s2RayAoes[i].Rotation);
                yield break;
            case "CaloricTheory1Part1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s2Caloric1Part1Stacks, p12s2Caloric1Part1Spreads)) yield return z;
                yield break;
            case "CaloricTheory1Part2":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s2Caloric1Part2Stacks, [])) yield return z;
                yield break;
            case "CaloricTheory1Part3":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s2Caloric1Part3StacksList, p12s2Caloric1Part3SpreadsList)) yield return z;
                yield break;
            case "CaloricTheory2Part1":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s2Caloric2Part1Stacks, p12s2Caloric2Part1Spreads)) yield return z;
                yield break;
            case "CaloricTheory2Part2":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p12s2Caloric2Part2Stacks, p12s2Caloric2Part2Spreads)) yield return z;
                yield break;
            case "EkpyrosisExaflare":
                P12S2RebuildEkpyrosisCache();
                for (var i = 0; i < p12s2EkpyrosisPublished.Count; ++i)
                {
                    var (origin, act, danger) = p12s2EkpyrosisPublished[i];
                    yield return new($"p12s2/ekp/{(danger ? "i" : "f")}/{i}", rule.Component, act, P12S2Circle6, origin, 0f);
                }
                yield break;
            case "EkpyrosisSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p12s2EkpyrosisSpreads)) yield return z;
                yield break;
            case "Pangenesis" when p12s2PangTowers.Count != 0:
            {
                var living = SbExLivingParty().ToArray();
                var inTower = false;
                for (var i = 0; i < p12s2PangTowers.Count; ++i)
                {
                    var (cast, _, _) = p12s2PangTowers[i];
                    if (cast.Contains(viewer.Actor.Position) && living.Count(p => cast.Contains(p.Actor.Actor.Position)) == 2)
                    {
                        inTower = true;
                        break;
                    }
                }
                var missingSoakers = !inTower && p12s2PangTowers.Any(t => living.Count(p => t.Cast.Contains(p.Actor.Actor.Position)) < 2);
                var join = new List<Vector3>();
                var avoid = new List<BozjaCast>();
                for (var i = 0; i < p12s2PangTowers.Count; ++i)
                {
                    var (cast, _, forbidden) = p12s2PangTowers[i];
                    var inside = cast.Contains(viewer.Actor.Position);
                    var num = living.Count(p => cast.Contains(p.Actor.Actor.Position));
                    var forbiddenSlot = slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul;
                    if (!forbiddenSlot && (num < 2 || (inside && num == 2)))
                        join.Add(cast.Origin);
                    else if (forbiddenSlot || num > 2 || (!inside && num == 2))
                        avoid.Add(cast);
                }
                if ((avoid.Count == 0 || inTower || missingSoakers) && join.Count > 0)
                    yield return new("p12s2/pang/join", rule.Component, p12s2PangTowers[0].Cast.Activation, null, default, 0f, [.. join], JoinRadius: 3f);
                else if (avoid.Count > 0 && !inTower)
                    for (var i = 0; i < avoid.Count; ++i)
                        yield return new($"p12s2/pang/avoid/{i}", rule.Component, p12s2PangTowers[0].Cast.Activation, avoid[i].Shape, avoid[i].Origin, 0f);
                yield break;
            }
            case "FactorIn":
                foreach (var z in EwExBaitNavigation(viewer, rule, P12S2FactorActiveBaits(), true)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> P12S2Damage(BozjaRule rule) => rule.Component switch
    {
        "DivineExcoriation" => EwExUniformStackSpreadDamage([], p12s2DivineSpreads),
        "CaloricTheory1Part1" => EwExUniformStackSpreadDamage(p12s2Caloric1Part1Stacks, p12s2Caloric1Part1Spreads),
        "CaloricTheory1Part2" => EwExUniformStackSpreadDamage(p12s2Caloric1Part2Stacks, []),
        "CaloricTheory1Part3" => EwExUniformStackSpreadDamage(p12s2Caloric1Part3StacksList, p12s2Caloric1Part3SpreadsList),
        "CaloricTheory2Part1" => EwExUniformStackSpreadDamage(p12s2Caloric2Part1Stacks, p12s2Caloric2Part1Spreads),
        "CaloricTheory2Part2" => EwExUniformStackSpreadDamage(p12s2Caloric2Part2Stacks, p12s2Caloric2Part2Spreads),
        "EkpyrosisSpread" => EwExUniformStackSpreadDamage([], p12s2EkpyrosisSpreads),
        "Pangenesis" => P12S2PangDamage(),
        _ => [],
    };

    private IEnumerable<BozjaDamage> P12S2PangDamage()
    {
        if (p12s2PangTowers.Count == 0) yield break;
        ulong mask = 0;
        foreach (var (slot, a) in SbExLivingParty())
        {
            if (slot >= 64) continue;
            for (var i = 0; i < p12s2PangTowers.Count; ++i)
            {
                var (cast, _, forbidden) = p12s2PangTowers[i];
                if ((forbidden & (1UL << slot)) == 0ul && cast.Contains(a.Actor.Position))
                    mask |= 1UL << slot;
            }
        }
        yield return new(mask, p12s2PangTowers[0].Cast.Activation, "Raidwide");
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P12S2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        if (rule.Component == "MissingLink")
        {
            if (slot is >= 0 and < 8 && p12s2MissingLinkPartner[slot] is { } mp)
                yield return (viewer.Actor.Position, mp.Actor.Position, false, false);
        }
        else if (rule.Component == "UltimaBlow")
        {
            foreach (var (src, tgt) in p12s2UltimaBlowTethers)
                yield return (src.Actor.Position, tgt.Actor.Position, false, false);
        }
        else if (rule.Component is "ClassicalConcepts1" or "ClassicalConcepts2")
        {
            if (p12s2ClassicalShowTethers && slot is >= 0 and < 8)
            {
                var partnerSlot = p12s2ClassicalStates[slot].PartnerSlot;
                if (partnerSlot >= 0 && Party.FirstOrDefault(p => p.Slot == partnerSlot) is { } pm && Actors.GetValueOrDefault(pm.EntityId) is { } partner)
                    yield return (viewer.Actor.Position, partner.Actor.Position, true, false);
            }
        }
        else if (rule.Component == "FactorIn")
        {
            foreach (var (src, tgt) in p12s2FactorSlimes)
                yield return (src.Actor.Position, tgt.Actor.Position, false, false);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P12S2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "DivineExcoriation":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, [], p12s2DivineSpreads)) yield return (c, s, false);
                yield break;
            case "UltimaBlow":
                if (slot >= 0)
                {
                    var isVuln = slot < 64 && (p12s2UltimaBlowVuln & (1UL << slot)) != 0ul;
                    foreach (var (src, tgt) in p12s2UltimaBlowTethers)
                        if (ReferenceEquals(tgt, viewer) || !isVuln)
                            yield return (SbExMakeCast(rule, src, P12S2UltimaBlowRect, src.Actor.Position, EwSavAngle(src.Actor.Position, tgt.Actor.Position), default), ReferenceEquals(tgt, viewer), false);
                }
                yield break;
            case "ClassicalConcepts1":
            case "ClassicalConcepts2":
            {
                var (hexa, linked) = P12S2ClassicalPlayerShapes(slot);
                if (hexa != default && linked != default)
                {
                    var safespot = hexa + (linked - hexa) / 3f;
                    yield return (SbExMakeCast(rule, viewer, P12S2Circle1, safespot, 0f, default), true, false);
                    if (p12s2ClassicalInvert)
                        yield return (SbExMakeCast(rule, viewer, P12S2Circle1, P12S2InvertPos(safespot), 0f, default), false, false);
                }
                yield break;
            }
            case "PalladianRayBait":
                foreach (var (dummy, tgt) in P12S2PalladianRayBaits())
                    if (ReferenceEquals(tgt, viewer))
                        yield return (SbExMakeCast(rule, viewer, P12S2PalladianRayCone, dummy, EwSavAngle(dummy, tgt.Actor.Position), default), false, false);
                yield break;
            case "CaloricTheory1Part1":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s2Caloric1Part1Stacks, p12s2Caloric1Part1Spreads)) yield return (c, s, false);
                yield break;
            case "CaloricTheory1Part2":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s2Caloric1Part2Stacks, [])) yield return (c, s, false);
                yield break;
            case "CaloricTheory1Part3":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s2Caloric1Part3StacksList, p12s2Caloric1Part3SpreadsList)) yield return (c, s, false);
                yield break;
            case "CaloricTheory2Part1":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s2Caloric2Part1Stacks, p12s2Caloric2Part1Spreads)) yield return (c, s, false);
                yield break;
            case "CaloricTheory2Part2":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, p12s2Caloric2Part2Stacks, p12s2Caloric2Part2Spreads)) yield return (c, s, false);
                yield break;
            case "EkpyrosisSpread":
                foreach (var (c, s) in EwExUniformStackSpreadOutlines(viewer, rule, [], p12s2EkpyrosisSpreads)) yield return (c, s, false);
                yield break;
            case "Pangenesis":
            {
                var living = SbExLivingParty(true).ToArray();
                for (var i = 0; i < p12s2PangTowers.Count; ++i)
                {
                    var (cast, _, forbidden) = p12s2PangTowers[i];
                    if (slot >= 0 && slot < 64 && (forbidden & (1UL << slot)) != 0ul)
                        continue;
                    var inside = cast.Contains(viewer.Actor.Position);
                    var num = living.Count(p => cast.Contains(p.Actor.Actor.Position));
                    if (num < 2 || (inside && num <= 2))
                        yield return (cast, true, false);
                    else if (inside && num > 2)
                        yield return (cast, false, false);
                }
                yield break;
            }
            case "FactorIn":
                foreach (var (c, s) in EwExBaitOutlines(viewer, rule, P12S2FactorActiveBaits(), true)) yield return (c, s, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P12S2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "PalladianGrasp":
                if (P12S2PalladianTarget() is { } pt) yield return (pt, true, false);
                yield break;
            case "MissingLink":
                if (slot is >= 0 and < 8 && p12s2MissingLinkPartner[slot] is { } mp)
                    yield return (mp, true, false);
                yield break;
            case "DivineExcoriation":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, [], p12s2DivineSpreads)) yield return ip;
                yield break;
            case "UltimaBlow":
                foreach (var (_, tgt) in p12s2UltimaBlowTethers)
                    yield return (tgt, true, false);
                yield break;
            case "ClassicalConcepts1":
            case "ClassicalConcepts2":
                if (slot is >= 0 and < 8 && p12s2ClassicalStates[slot].PartnerSlot is >= 0 and var pSlot
                    && Party.FirstOrDefault(p => p.Slot == pSlot) is { } pm && Actors.GetValueOrDefault(pm.EntityId) is { } partner)
                    yield return (partner, true, false);
                yield break;
            case "PalladianRayBait":
                foreach (var (_, tgt) in P12S2PalladianRayBaits())
                    yield return (tgt, false, false);
                yield break;
            case "CaloricTheory1Part1":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s2Caloric1Part1Stacks, p12s2Caloric1Part1Spreads)) yield return ip;
                yield break;
            case "CaloricTheory1Part2":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s2Caloric1Part2Stacks, [])) yield return ip;
                yield break;
            case "CaloricTheory1Part3":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s2Caloric1Part3StacksList, p12s2Caloric1Part3SpreadsList)) yield return ip;
                yield break;
            case "CaloricTheory2Part1":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s2Caloric2Part1Stacks, p12s2Caloric2Part1Spreads)) yield return ip;
                yield break;
            case "CaloricTheory2Part2":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, p12s2Caloric2Part2Stacks, p12s2Caloric2Part2Spreads)) yield return ip;
                yield break;
            case "EkpyrosisSpread":
                foreach (var ip in DtSavUniformStackSpreadImportantPlayers(viewer, [], p12s2EkpyrosisSpreads)) yield return ip;
                yield break;
            case "FactorIn":
                foreach (var ip in EwExBaitImportantPlayers(P12S2FactorActiveBaits())) yield return ip;
                yield break;
        }
    }
}
