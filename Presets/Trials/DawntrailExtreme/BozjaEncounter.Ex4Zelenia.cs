using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate DtEx4ArenaCenterCircle = new CircleTemplate(2f);
    private static readonly GeometryTemplate DtEx4ShockCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx4ShockDonut = new DonutTemplate(1f, 6f);
    private static readonly GeometryTemplate DtEx4TowerCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate DtEx4SpecterCone = new FanTemplate(48f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4EscelonCone = new FanTemplate(24f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4StockCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate DtEx4SpearpointBaitRect = new EwExCustomLengthRectTemplate(74f, 32f, 1f);
    private static readonly GeometryTemplate DtEx4SpearpointSafeCircle = new CircleTemplate(1f);
    private static readonly GeometryTemplate DtEx4TileConeInner = new FanTemplate(8f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4TileDonutOuter = new PtDonutSectorTemplate(8f, 16f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4TileDonutInner = new PtDonutSectorTemplate(2f, 8f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4ThunderIICone = new FanTemplate(24f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4ThunderIISafeSector = new PtDonutSectorTemplate(2f, 8f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4ThunderIIISpreadCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx4ThunderSlashCone = new FanTemplate(24f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx4ThunderIVCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate DtEx4ThunderIVDonut = new DonutTemplate(8f, 24f);
    private static readonly GeometryTemplate DtEx4BanishCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DtEx4VineSafeCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate DtEx4ValorousRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate DtEx4HolyHazardCone = new FanTemplate(24f, 120f * MathConstants.DegToRad);

    private sealed record EwExCustomLengthRectTemplate(float Width, float LenFront, float LenBack) : GeometryTemplate
    {
        public override GeometryKind Kind => GeometryKind.Rectangle;
        public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        {
            var lenFront = lengthOverride ?? LenFront;
            var totalLen = lenFront + LenBack;
            var (sin, cos) = MathF.SinCos(rotation);
            var shift = (lenFront - LenBack) * 0.5f;
            var center = position + new Vector3(sin * shift, 0f, cos * shift);
            return new RectangleGeometry(center, rotation, Width, totalLen);
        }
    }

    private static readonly float[] DtEx4TileAngles = Enumerable.Range(0, 8)
        .Select(i => (157.5f - 45f * i) * MathConstants.DegToRad)
        .ToArray();

    private static readonly Vector3[] DtEx4TileDirs = Enumerable.Range(0, 8)
        .Select(i =>
        {
            var (s, c) = MathF.SinCos(DtEx4TileAngles[i]);
            return new Vector3(s, 0f, c);
        })
        .ToArray();

    private static readonly IGeometryShape DtEx4DefaultArena = new CircleGeometry(DawntrailExtremeCatalog.DtExCenter, 16f);
    private static readonly IGeometryShape DtEx4DonutArena = BuildDtEx4DonutArena();

    private static Vector2[] DtEx4CircleContour(float cx, float cz, float radius, int segments)
    {
        var pts = new Vector2[segments];
        var step = MathF.Tau / segments;
        for (var i = 0; i < segments; ++i)
        {
            var (s, c) = MathF.SinCos(i * step);
            pts[i] = new(cx + radius * s, cz + radius * c);
        }
        return pts;
    }

    private static Vector2[] DtEx4DonutSegmentContour(float cx, float cz, float innerR, float outerR, float centerAngle, float halfAngle, int segments = 8)
    {
        var pts = new Vector2[(segments + 1) * 2];
        var start = centerAngle - halfAngle;
        var step = 2f * halfAngle / segments;
        var indexInner = 2 * segments + 1;
        for (var i = 0; i <= segments; ++i)
        {
            var (sd, cd) = Math.SinCos(start + i * step);
            float s = (float)sd, c = (float)cd;
            pts[i] = new(cx + outerR * s, cz + outerR * c);
            pts[indexInner - i] = new(cx + innerR * s, cz + innerR * c);
        }
        return pts;
    }

    private static IGeometryShape BuildDtEx4DonutArena()
    {
        var outer = DtEx4CircleContour(100f, 100f, 16f, 64);
        var inner = DtEx4CircleContour(100f, 100f, 2f, 64);
        var poly = ClipperPolygon.Difference([outer], [inner], out var center, out _, out _, out _);
        return poly.ToArenaGeometry(center);
    }

    private (DateTime Activation, bool HasAoe) dtEx4ArenaAoe;
    private readonly bool[] dtEx4InnerTiles = new bool[8];
    private readonly bool[] dtEx4OuterTiles = new bool[8];
    private readonly List<(GeometryTemplate Shape, float Rotation, DateTime Activation)> dtEx4ActiveTileAoes = [];
    private DateTime dtEx4ActiveTileActivation;

    private readonly List<SbExTower> dtEx4Towers1 = [];
    private ulong dtEx4Towers1Forbidden;
    private int dtEx4Towers1Casts;
    private readonly List<EwExBait> dtEx4ShockBaits = [];
    private int dtEx4ShockSpreadCasts;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin)> dtEx4ShockAoes = [];
    private int dtEx4ShockCircles;
    private int dtEx4ShockDonuts;
    private int dtEx4ShockAoeCasts;
    private bool dtEx4ShockAoeDone;

    private readonly List<(BozjaActor Player, BozjaActor Enemy)> dtEx4SpecterTethers = [];
    private ulong dtEx4SpecterPlayers;
    private ulong dtEx4SpecterInAnyAoe;
    private DateTime dtEx4SpecterActivation;
    private int dtEx4SpecterCasts;

    private int dtEx4EscelonsCur; // 0=None,1=Near,2=Far
    private readonly List<int> dtEx4EscelonsOrder = [];
    private DateTime dtEx4EscelonsActivation;
    private ulong dtEx4EscelonsForbidden;
    private readonly List<EwExBait> dtEx4EscelonsBaits = [];
    private int dtEx4EscelonsCasts;

    private readonly List<EwExStackEntry> dtEx4StockStacks = [];
    private int dtEx4StockCasts;

    private readonly List<SbExTower> dtEx4Towers2 = [];
    private ulong dtEx4Towers2Forbidden;
    private float dtEx4SpearpointOffset;
    private readonly List<EwExBait> dtEx4SpearpointBaits = [];

    private float dtEx4ThunderIIInc;
    private DateTime dtEx4ThunderIIAct;
    private readonly List<float> dtEx4ThunderIIRots = [];
    private bool? dtEx4ThunderIIClockwise;
    private readonly List<(Vector3 Origin, float Rotation, float Inc, DateTime NextAct, float Interval, int Remaining, int MaxShown)> dtEx4ThunderIISequences = [];
    private int dtEx4ThunderIICasts;

    private readonly List<EwExSpreadEntry> dtEx4ThunderIIISpreads = [];
    private int dtEx4ThunderIIIFinishedSpreads;
    private int dtEx4ThunderIIIOrderCasts;

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx4ThunderSlashAoes = [];
    private int dtEx4ThunderSlashCasts;

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> dtEx4ThunderIVAoes = [];
    private int dtEx4ThunderIVCasts;

    private readonly List<(GeometryTemplate DrawShape, GeometryTemplate AvoidShape, GeometryTemplate JoinShape, Vector3 Center, float RotationRad, DateTime Activation, ulong ForbiddenMask, int MinSoakers, int MaxSoakers, bool IsInner, int TileIdx)> dtEx4DonutTowers = [];
    private ulong dtEx4DonutTowersForbidden;
    private int dtEx4DonutTowersEmblazonCount;
    private int dtEx4DonutTowersEnvcCount;
    private int dtEx4DonutTowersCasts;

    private readonly List<(GeometryTemplate Shape, float Rotation, DateTime Activation, ulong ForbiddenMask)> dtEx4EmblazonTowers = [];
    private ulong dtEx4EmblazonAllowed;
    private ulong dtEx4EmblazonForbiddenBanish;
    private bool? dtEx4EmblazonMechanic;
    private Vector3 dtEx4EmblazonWedgeCenterDir;
    private int dtEx4EmblazonCount;
    private bool dtEx4EmblazonPattern;
    private int dtEx4EmblazonCasts;

    private readonly List<EwExStackEntry> dtEx4BanishIIStacks = [];

    private bool dtEx4VineAssigned;
    private readonly BozjaActor?[] dtEx4VinePartners = new BozjaActor?[64];
    private int dtEx4VineCasts;

    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, GeometryTemplate DrawShape, ClipperPolygon Poly, Vector3 PolyCenter, float PolyRadius)> dtEx4BanishIIIBaits = [];
    private int dtEx4BanishIIICasts;
    private int dtEx4BanishIIIHintSlot = -1;
    private (GeometryTemplate DrawShape, GeometryTemplate NavShape, Vector3 Center, DateTime Activation)? dtEx4BanishIIIHint;

    private int dtEx4PowerBreakCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx4ValorousRects = [];
    private int dtEx4ValorousRectCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> dtEx4HolyHazardAoes = [];
    private int dtEx4HolyHazardCasts;

    private void ClearDtEx4()
    {
        dtEx4ArenaAoe = default;
        Array.Clear(dtEx4InnerTiles);
        Array.Clear(dtEx4OuterTiles);
        dtEx4ActiveTileAoes.Clear();
        dtEx4ActiveTileActivation = default;
        dtEx4Towers1.Clear();
        dtEx4Towers1Forbidden = 0;
        dtEx4Towers1Casts = 0;
        dtEx4ShockBaits.Clear();
        dtEx4ShockSpreadCasts = 0;
        dtEx4ShockAoes.Clear();
        dtEx4ShockCircles = 0;
        dtEx4ShockDonuts = 0;
        dtEx4ShockAoeCasts = 0;
        dtEx4ShockAoeDone = false;
        dtEx4SpecterTethers.Clear();
        dtEx4SpecterPlayers = 0;
        dtEx4SpecterInAnyAoe = 0;
        dtEx4SpecterActivation = default;
        dtEx4SpecterCasts = 0;
        dtEx4EscelonsCur = 0;
        dtEx4EscelonsOrder.Clear();
        dtEx4EscelonsActivation = default;
        dtEx4EscelonsForbidden = 0;
        dtEx4EscelonsBaits.Clear();
        dtEx4EscelonsCasts = 0;
        dtEx4StockStacks.Clear();
        dtEx4StockCasts = 0;
        dtEx4Towers2.Clear();
        dtEx4Towers2Forbidden = 0;
        dtEx4SpearpointOffset = 0f;
        dtEx4SpearpointBaits.Clear();
        dtEx4ThunderIIInc = 0f;
        dtEx4ThunderIIAct = default;
        dtEx4ThunderIIRots.Clear();
        dtEx4ThunderIIClockwise = null;
        dtEx4ThunderIISequences.Clear();
        dtEx4ThunderIICasts = 0;
        dtEx4ThunderIIISpreads.Clear();
        dtEx4ThunderIIIFinishedSpreads = 0;
        dtEx4ThunderIIIOrderCasts = 0;
        dtEx4ThunderSlashAoes.Clear();
        dtEx4ThunderSlashCasts = 0;
        dtEx4ThunderIVAoes.Clear();
        dtEx4ThunderIVCasts = 0;
        dtEx4DonutTowers.Clear();
        dtEx4DonutTowersForbidden = 0;
        dtEx4DonutTowersEmblazonCount = 0;
        dtEx4DonutTowersEnvcCount = 0;
        dtEx4DonutTowersCasts = 0;
        dtEx4EmblazonTowers.Clear();
        dtEx4EmblazonAllowed = 0;
        dtEx4EmblazonForbiddenBanish = 0;
        dtEx4EmblazonMechanic = null;
        dtEx4EmblazonWedgeCenterDir = default;
        dtEx4EmblazonCount = 0;
        dtEx4EmblazonPattern = false;
        dtEx4EmblazonCasts = 0;
        dtEx4BanishIIStacks.Clear();
        dtEx4VineAssigned = false;
        Array.Clear(dtEx4VinePartners);
        dtEx4VineCasts = 0;
        dtEx4BanishIIIBaits.Clear();
        dtEx4BanishIIICasts = 0;
        dtEx4BanishIIIHintSlot = -1;
        dtEx4BanishIIIHint = null;
        dtEx4PowerBreakCasts = 0;
        dtEx4ValorousRects.Clear();
        dtEx4ValorousRectCasts = 0;
        dtEx4HolyHazardAoes.Clear();
        dtEx4HolyHazardCasts = 0;
    }

    private void ClearDtEx4Rule(string name)
    {
        switch (name)
        {
            case "ArenaChanges": dtEx4ArenaAoe = default; break;
            case "FloorTiles": Array.Clear(dtEx4InnerTiles); Array.Clear(dtEx4OuterTiles); break;
            case "ActiveTiles": dtEx4ActiveTileAoes.Clear(); dtEx4ActiveTileActivation = default; break;
            case "Towers1": dtEx4Towers1.Clear(); dtEx4Towers1Forbidden = 0; dtEx4Towers1Casts = 0; break;
            case "ShockSpread": dtEx4ShockBaits.Clear(); dtEx4ShockSpreadCasts = 0; break;
            case "ShockAOE": dtEx4ShockAoes.Clear(); dtEx4ShockCircles = 0; dtEx4ShockDonuts = 0; dtEx4ShockAoeCasts = 0; dtEx4ShockAoeDone = false; break;
            case "SpecterOfTheLost": dtEx4SpecterTethers.Clear(); dtEx4SpecterPlayers = 0; dtEx4SpecterInAnyAoe = 0; dtEx4SpecterActivation = default; dtEx4SpecterCasts = 0; break;
            case "EscelonsFall": dtEx4EscelonsCur = 0; dtEx4EscelonsOrder.Clear(); dtEx4EscelonsActivation = default; dtEx4EscelonsForbidden = 0; dtEx4EscelonsBaits.Clear(); dtEx4EscelonsCasts = 0; break;
            case "StockBreak": dtEx4StockStacks.Clear(); dtEx4StockCasts = 0; break;
            case "Towers2": dtEx4Towers2.Clear(); dtEx4Towers2Forbidden = 0; break;
            case "SpearpointPushBait": dtEx4SpearpointOffset = 0f; dtEx4SpearpointBaits.Clear(); break;
            case "AlexandrianThunderII": dtEx4ThunderIIInc = 0f; dtEx4ThunderIIAct = default; dtEx4ThunderIIRots.Clear(); dtEx4ThunderIIClockwise = null; dtEx4ThunderIISequences.Clear(); dtEx4ThunderIICasts = 0; break;
            case "AlexandrianThunderIIISpread": dtEx4ThunderIIISpreads.Clear(); dtEx4ThunderIIIFinishedSpreads = 0; break;
            case "AlexandrianThunderIIIAOE": dtEx4ThunderIIIOrderCasts = 0; break;
            case "ThunderSlash": dtEx4ThunderSlashAoes.Clear(); dtEx4ThunderSlashCasts = 0; break;
            case "AlexandrianThunderIV": dtEx4ThunderIVAoes.Clear(); dtEx4ThunderIVCasts = 0; break;
            case "DonutSectorTowers": dtEx4DonutTowers.Clear(); dtEx4DonutTowersForbidden = 0; dtEx4DonutTowersEmblazonCount = 0; dtEx4DonutTowersEnvcCount = 0; dtEx4DonutTowersCasts = 0; break;
            case "Emblazon": dtEx4EmblazonTowers.Clear(); dtEx4EmblazonAllowed = 0; dtEx4EmblazonForbiddenBanish = 0; dtEx4EmblazonMechanic = null; dtEx4EmblazonWedgeCenterDir = default; dtEx4EmblazonCount = 0; dtEx4EmblazonCasts = 0; break;
            case "AlexandrianBanishII": dtEx4BanishIIStacks.Clear(); break;
            case "ThornyVine": dtEx4VineAssigned = false; Array.Clear(dtEx4VinePartners); dtEx4VineCasts = 0; break;
            case "AlexandrianBanishIII": dtEx4BanishIIIBaits.Clear(); dtEx4BanishIIICasts = 0; break;
            case "AlexandrianBanishIIITargetHint": dtEx4BanishIIIHintSlot = -1; dtEx4BanishIIIHint = null; break;
            case "PowerBreak": dtEx4PowerBreakCasts = 0; break;
            case "ValorousAscensionRect": dtEx4ValorousRects.Clear(); dtEx4ValorousRectCasts = 0; break;
            case "HolyHazard": dtEx4HolyHazardAoes.Clear(); dtEx4HolyHazardCasts = 0; break;
        }
    }

    private void ReplayDtEx4Rule(BozjaRule rule) { }

    private void UpdateDtEx4()
    {
        if (EndwalkerExtremePhase == 0 && (Primary == null || Primary.Destroyed || Primary.Actor.Dead || Primary.Cast?.ActionId == 43189u))
        {
            TransitionEwExPhase(1);
            return;
        }
        if (EndwalkerExtremePhase == 1 && (Primary == null || Primary.Destroyed || Primary.Actor.Dead || Primary.Cast?.ActionId == 43191u))
        {
            TransitionEwExPhase(2);
            return;
        }

        if (EwExHas("SpecterOfTheLost"))
        {
            dtEx4SpecterInAnyAoe = 0;
            if (dtEx4SpecterTethers.Count != 0)
            {
                foreach (var (slot, p) in SbExLivingParty())
                {
                    foreach (var t in dtEx4SpecterTethers)
                    {
                        if (ReferenceEquals(t.Player, p)) continue;
                        var dir = SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                        if (SbExConeCheck(p.Actor.Position, t.Enemy.Actor.Position, 48f, dir, 22.5f * MathConstants.DegToRad))
                            dtEx4SpecterInAnyAoe |= 1UL << slot;
                    }
                }
            }
        }

        if (EwExHas("EscelonsFall") && dtEx4EscelonsCur != 0 && Primary != null)
        {
            dtEx4EscelonsBaits.Clear();
            var party = SbExLivingParty().ToArray();
            var candidates = new (BozjaActor Actor, float DistSq)[party.Length];
            for (var i = 0; i < party.Length; ++i)
                candidates[i] = (party[i].Actor, DistanceSquared(party[i].Actor.Actor.Position, Center));
            var isNear = dtEx4EscelonsCur == 1;
            var targets = Math.Min(4, candidates.Length);
            for (var i = 0; i < targets; ++i)
            {
                var sel = i;
                for (var j = i + 1; j < candidates.Length; ++j)
                {
                    var better = isNear ? candidates[j].DistSq < candidates[sel].DistSq : candidates[j].DistSq > candidates[sel].DistSq;
                    if (better) sel = j;
                }
                if (sel != i)
                    (candidates[sel], candidates[i]) = (candidates[i], candidates[sel]);
                dtEx4EscelonsBaits.Add(new(Primary, candidates[i].Actor, DtEx4EscelonCone, dtEx4EscelonsActivation));
            }
        }

        if (EwExHas("SpearpointPushBait") && dtEx4SpearpointBaits.Count != 0)
        {
            for (var i = 0; i < dtEx4SpearpointBaits.Count; ++i)
            {
                var b = dtEx4SpearpointBaits[i];
                dtEx4SpearpointBaits[i] = b with { CustomRotation = b.Source.Actor.Rotation + dtEx4SpearpointOffset };
            }
        }

        if (EwExHas("AlexandrianBanishIII") && dtEx4BanishIIIBaits.Count != 0)
        {
            var b = dtEx4BanishIIIBaits[0];
            var loc = b.Target.Actor.Position;
            var contours = new List<Vector2[]> { DtEx4CircleContour(loc.X - Center.X, loc.Z - Center.Z, 4f, 25) };
            var active = new bool[16];
            var intersects = new bool[16];
            var visited = new bool[16];
            var halfAngle = 22.5f * MathConstants.DegToRad;
            for (var i = 0; i < 8; ++i)
            {
                active[i] = dtEx4InnerTiles[i];
                active[i + 8] = dtEx4OuterTiles[i];
                var a = DtEx4TileAngles[i];
                intersects[i] = DtEx4CircleIntersectsDonutSector(loc, 4f, Center, 2f, 8f, a, halfAngle);
                intersects[i + 8] = DtEx4CircleIntersectsDonutSector(loc, 4f, Center, 8f, 16f, a, halfAngle);
            }
            var stack = new Stack<(int Ring, int Idx)>();
            for (var i = 0; i < 8; ++i)
            {
                for (var ring = 0; ring <= 1; ++ring)
                {
                    var tid = ring == 0 ? i : i + 8;
                    if (visited[tid] || !active[tid] || !intersects[tid]) continue;
                    stack.Clear();
                    stack.Push((ring, i));
                    while (stack.Count > 0)
                    {
                        var (r, j) = stack.Pop();
                        var id = r == 0 ? j : j + 8;
                        if (visited[id] || !active[id]) continue;
                        visited[id] = true;
                        contours.Add(DtEx4DonutSegmentContour(0f, 0f, r == 0 ? 2f : 8f, r == 0 ? 8f : 16f, DtEx4TileAngles[j], halfAngle, 8));
                        foreach (var n in new[] { (j + 7) & 7, (j + 1) & 7 })
                        {
                            var nid = r == 0 ? n : n + 8;
                            if (!visited[nid] && active[nid]) stack.Push((r, n));
                        }
                        var or = 1 - r;
                        var oid = or == 0 ? j : j + 8;
                        if (!visited[oid] && active[oid]) stack.Push((or, j));
                    }
                }
            }
            var poly = JeunoClipperHelper.BuildFromRelative(contours);
            dtEx4BanishIIIBaits[0] = b with { DrawShape = new JeunoClipperPolygonTemplate(poly, Center), Poly = poly, PolyCenter = Center, PolyRadius = 20f };
        }
    }

    private static bool DtEx4CircleIntersectsDonutSector(Vector3 circlePos, float circleR, Vector3 sectorCenter, float innerR, float outerR, float centerAngle, float halfAngle)
    {
        var dx = circlePos.X - sectorCenter.X;
        var dz = circlePos.Z - sectorCenter.Z;
        var distSq = dx * dx + dz * dz;
        var dist = MathF.Sqrt(distSq);
        if (dist > outerR + circleR || dist < MathF.Max(0f, innerR - circleR))
            return false;
        var (sd, cd) = MathF.SinCos(centerAngle);
        var proj = dx * sd + dz * cd;
        var ortho = MathF.Abs(dx * cd - dz * sd);
        if (proj >= 0f && ortho <= dist * MathF.Sin(halfAngle) + circleR)
            return true;
        foreach (var edgeAng in new[] { centerAngle - halfAngle, centerAngle + halfAngle })
        {
            var (es, ec) = MathF.SinCos(edgeAng);
            var t = Math.Clamp(dx * es + dz * ec, innerR, outerR);
            var px = dx - t * es;
            var pz = dz - t * ec;
            if (px * px + pz * pz <= circleR * circleR)
                return true;
        }
        return false;
    }

    private void DtEx4ActorCreated(BozjaActor actor) { }

    private void DtEx4MapEffect(byte index, uint state)
    {
        if (EwExHas("ArenaChanges") && index == 0x01)
        {
            if (state == 0x00020001u)
            {
                dtEx4ArenaAoe = default;
                Arena = DtEx4DonutArena;
            }
            else if (state == 0x00080004u)
            {
                Arena = DtEx4DefaultArena;
            }
        }

        if (EwExHas("FloorTiles"))
        {
            if (index is >= 0x04 and <= 0x0B)
            {
                if (state is 0x00400100u or 0x00800040u) dtEx4InnerTiles[index - 0x04] = true;
                else if (state == 0x00040020u) dtEx4InnerTiles[index - 0x04] = false;
            }
            else if (index is >= 0x0C and <= 0x13)
            {
                if (state is 0x00400100u or 0x00800040u) dtEx4OuterTiles[index - 0x0C] = true;
                else if (state == 0x00040020u) dtEx4OuterTiles[index - 0x0C] = false;
            }
        }

        if (EwExHas("ActiveTiles") && state == 0x00800040u && index is >= 0x04 and <= 0x13)
        {
            dtEx4ActiveTileAoes.Clear();
            DtEx4AddActiveTileAoes();
        }

        if (EwExHas("Emblazon") && index == 0x2F && state == 0x00020001u)
            dtEx4EmblazonPattern = true;

        if (EwExHas("DonutSectorTowers"))
        {
            if (state == 0x00020001u)
            {
                if (index is >= 0x14 and <= 0x1B)
                    DtEx4AddInitialDonutTower(false, index - 0x14);
                else if (index is >= 0x2D and <= 0x34)
                    DtEx4AddInitialDonutTower(true, index - 0x2D);
            }
            else if (state is 0x00800040u or 0x80000040u && ++dtEx4DonutTowersEnvcCount == 4)
            {
                DtEx4FloodDonutTowers();
            }
        }
    }

    private void DtEx4AddActiveTileAoes()
    {
        for (var i = 0; i < 8; ++i)
        {
            if (dtEx4InnerTiles[i])
                dtEx4ActiveTileAoes.Add((DtEx4TileConeInner, DtEx4TileAngles[i], dtEx4ActiveTileActivation));
            if (dtEx4OuterTiles[i])
                dtEx4ActiveTileAoes.Add((DtEx4TileDonutOuter, DtEx4TileAngles[i], dtEx4ActiveTileActivation));
        }
    }

    private void DtEx4AddInitialDonutTower(bool isInner, int tileIdx)
    {
        var rotRad = DtEx4TileAngles[tileIdx];
        var draw = isInner ? DtEx4TileDonutInner : DtEx4TileDonutOuter;
        var inner = isInner ? 2f : 8f;
        var outer = isInner ? 8f : 16f;
        var avoid = new DtExDonutSectorSdfTemplate(Center, inner, outer, rotRad, 22.5f * MathConstants.DegToRad, false);
        var join = new DtExDonutSectorSdfTemplate(Center, inner, outer, rotRad, 22.5f * MathConstants.DegToRad, true);
        dtEx4DonutTowers.Add((draw, avoid, join, Center, rotRad, Now.AddSeconds(13d), dtEx4DonutTowersForbidden, 1, 1, isInner, tileIdx));
    }

    private void DtEx4FloodDonutTowers()
    {
        var active = new bool[16];
        var visited = new bool[16];
        var halfAngle = 22.5001f * MathConstants.DegToRad;
        for (var i = 0; i < 8; ++i)
        {
            active[i] = dtEx4InnerTiles[i];
            active[i + 8] = dtEx4OuterTiles[i];
        }
        var stack = new Stack<(int Ring, int Idx)>();
        for (var t = 0; t < dtEx4DonutTowers.Count; ++t)
        {
            var tw = dtEx4DonutTowers[t];
            var contours = new List<Vector2[]>();
            Array.Clear(visited);
            for (var ring = 0; ring <= 1; ++ring)
            {
                var id = ring == 0 ? tw.TileIdx : tw.TileIdx + 8;
                if (!active[id]) continue;
                stack.Clear();
                stack.Push((ring, tw.TileIdx));
                while (stack.Count > 0)
                {
                    var (r, j) = stack.Pop();
                    var tid = r == 0 ? j : j + 8;
                    if (visited[tid] || !active[tid]) continue;
                    visited[tid] = true;
                    contours.Add(DtEx4DonutSegmentContour(0f, 0f, r == 0 ? 2f : 8f, r == 0 ? 8f : 16f, DtEx4TileAngles[j], halfAngle, 8));
                    foreach (var n in new[] { (j + 7) & 7, (j + 1) & 7 })
                    {
                        var nid = r == 0 ? n : n + 8;
                        if (!visited[nid] && active[nid]) stack.Push((r, n));
                    }
                    var or = 1 - r;
                    var oid = or == 0 ? j : j + 8;
                    if (!visited[oid] && active[oid]) stack.Push((or, j));
                }
                break;
            }
            if (contours.Count > 0)
            {
                var poly = JeunoClipperHelper.BuildFromRelative(contours);
                var shape = new JeunoClipperPolygonTemplate(poly, Center);
                var join = new JeunoInvertedPolygonTemplate(poly, Center, 16f);
                dtEx4DonutTowers[t] = tw with { DrawShape = shape, AvoidShape = shape, JoinShape = join, Center = Center, RotationRad = 0f };
            }
        }
    }

    private void DtEx4PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (EwExHas("SpearpointPushBait") && actor.Actor.Oid == 0x47CAu)
        {
            dtEx4SpearpointOffset = id switch
            {
                0x0C90 => -90f * MathConstants.DegToRad,
                0x0C91 => 90f * MathConstants.DegToRad,
                _ => 0f,
            };
        }

        if (EwExHas("ValorousAscensionRect") && id == 0x11DB && actor.Actor.Oid == 0x47C7u)
            dtEx4ValorousRects.Add((SbExQuantized(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(10.9d)));
    }

    private void DtEx4Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? EwExHas(name) : onlyRule.Component == name;
        if (Handle("EscelonsFall") && gain && status.Id == 2970u)
        {
            dtEx4EscelonsActivation = status.ExpiresAt.AddSeconds(12.9d);
            var mech = status.Param switch
            {
                0x2F6 => 1,
                0x2F7 => 2,
                _ => 0,
            };
            if (mech != 0)
            {
                dtEx4EscelonsOrder.Add(mech);
                if (dtEx4EscelonsCur == 0)
                    dtEx4EscelonsCur = mech;
            }
        }
    }

    private void DtEx4Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        bool Handle(string name) => onlyRule == null ? EwExHas(name) : onlyRule.Component == name;

        if (Handle("SpecterOfTheLost") && tether.Id == 89u)
        {
            if (Actors.GetValueOrDefault(tether.Target) is { } target)
            {
                var sourceIsPlayer = Party.Any(m => m.EntityId == source.Actor.Id);
                var (player, enemy) = sourceIsPlayer ? (source, target) : (target, source);
                var pSlot = SbExSlot(player);
                if (!lost)
                {
                    dtEx4SpecterTethers.Add((player, enemy));
                    if (pSlot is >= 0 and < 64) dtEx4SpecterPlayers |= 1UL << pSlot;
                    if (dtEx4SpecterActivation == default) dtEx4SpecterActivation = Now.AddSeconds(7.8d);
                }
                else
                {
                    dtEx4SpecterTethers.Remove((player, enemy));
                    if (pSlot is >= 0 and < 64) dtEx4SpecterPlayers &= ~(1UL << pSlot);
                }
            }
        }

        if (Handle("SpearpointPushBait") && !lost && tether.Id == 17u)
        {
            if (Actors.GetValueOrDefault(tether.Target) is { } target)
                dtEx4SpearpointBaits.Add(new(source, target, DtEx4SpearpointBaitRect, Now.AddSeconds(6.7d)));
        }

        if (Handle("ThornyVine") && tether.Id == 18u)
        {
            if (!lost)
            {
                dtEx4VineAssigned = true;
                if (Actors.GetValueOrDefault(tether.Target) is { } target)
                {
                    var sSlot = SbExSlot(source);
                    var tSlot = SbExSlot(target);
                    if (sSlot is >= 0 and < 64) dtEx4VinePartners[sSlot] = target;
                    if (tSlot is >= 0 and < 64) dtEx4VinePartners[tSlot] = source;
                }
            }
            else
            {
                ++dtEx4VineCasts;
                var sSlot = SbExSlot(source);
                if (sSlot is >= 0 and < 64) dtEx4VinePartners[sSlot] = null;
                if (Actors.GetValueOrDefault(tether.Target) is { } target && SbExSlot(target) is var tSlot and >= 0 and < 64)
                    dtEx4VinePartners[tSlot] = null;
            }
        }
    }

    private void DtEx4Icon(BozjaActor actor, uint icon, ulong targetId)
    {
        var tActor = targetId != 0 ? Actors.GetValueOrDefault(targetId) ?? actor : actor;
        var tSlot = SbExSlot(tActor);

        if (EwExHas("Towers1") && icon == 581u && tSlot is >= 0 and < 64)
            dtEx4Towers1Forbidden |= 1UL << tSlot;

        if (EwExHas("ShockSpread") && icon is 580u or 581u)
        {
            var shape = icon == 581u ? DtEx4ShockCircle : DtEx4ShockDonut;
            if (Primary != null)
                dtEx4ShockBaits.Add(new(Primary, actor, shape, Now.AddSeconds(8d)));
        }

        if (EwExHas("StockBreak") && icon == 590u)
            dtEx4StockStacks.Add(new(actor, 6f, Now.AddSeconds(8.2d), 8, 8, 0UL));

        if (EwExHas("Towers2") && icon == 23u && tSlot is >= 0 and < 64)
            dtEx4Towers2Forbidden |= 1UL << tSlot;

        if (EwExHas("AlexandrianThunderII") && icon is 167u or 168u)
        {
            dtEx4ThunderIIInc = icon == 167u ? -10f * MathConstants.DegToRad : 10f * MathConstants.DegToRad;
            dtEx4ThunderIIAct = Now.AddSeconds(5.7d);
            dtEx4ThunderIIClockwise = icon == 167u;
            DtEx4TryInitThunderII();
        }

        if (EwExHas("DonutSectorTowers") && icon == 592u && tSlot is >= 0 and < 64)
        {
            dtEx4DonutTowersForbidden |= 1UL << tSlot;
            if (++dtEx4DonutTowersEmblazonCount == 4)
            {
                for (var i = 0; i < dtEx4DonutTowers.Count; ++i)
                    dtEx4DonutTowers[i] = dtEx4DonutTowers[i] with { ForbiddenMask = dtEx4DonutTowersForbidden };
            }
        }

        if (EwExHas("Emblazon"))
        {
            if (icon == 592u && tSlot is >= 0 and < 64)
            {
                dtEx4EmblazonAllowed |= 1UL << tSlot;
                if (dtEx4EmblazonMechanic != true)
                {
                    if (++dtEx4EmblazonCount == 4)
                    {
                        var forb = ~dtEx4EmblazonAllowed;
                        for (var i = 0; i < dtEx4EmblazonTowers.Count; ++i)
                            dtEx4EmblazonTowers[i] = (dtEx4EmblazonTowers[i].Shape, dtEx4EmblazonTowers[i].Rotation, dtEx4EmblazonTowers[i].Activation, forb);
                    }
                    if (dtEx4EmblazonTowers.Count == 0)
                    {
                        var act = Now.AddSeconds(6.8d);
                        if (dtEx4EmblazonMechanic == null)
                        {
                            DtEx4AnalyzeOuterTowers(dtEx4InnerTiles, out var mid, out var o1, out var o2, out var oMid);
                            foreach (var idx in new[] { mid, o1, o2, oMid })
                                dtEx4EmblazonTowers.Add((DtEx4TileDonutInner, DtEx4TileAngles[idx], act, 0UL));
                        }
                        else
                        {
                            if (DtEx4Find4Inactive(dtEx4InnerTiles, dtEx4OuterTiles, out var innerRes, out var outerRes))
                            {
                                for (var i = 0; i < 2; ++i)
                                {
                                    dtEx4EmblazonTowers.Add((DtEx4TileDonutInner, DtEx4TileAngles[innerRes[i]], act, 0UL));
                                    dtEx4EmblazonTowers.Add((DtEx4TileDonutOuter, DtEx4TileAngles[outerRes[i]], act, 0UL));
                                }
                                var (s1, c1) = MathF.SinCos(DtEx4TileAngles[innerRes[0]]);
                                var (s2, c2) = MathF.SinCos(DtEx4TileAngles[innerRes[1]]);
                                var ax = (s1 + s2) * 0.5f;
                                var az = (c1 + c2) * 0.5f;
                                var al = MathF.Sqrt(ax * ax + az * az);
                                dtEx4EmblazonWedgeCenterDir = al > 0f ? new(ax / al, 0f, az / al) : default;
                            }
                        }
                    }
                }
            }
            else if (icon == 596u && tSlot is >= 0 and < 64)
            {
                dtEx4EmblazonForbiddenBanish |= 1UL << tSlot;
            }
        }

        if (EwExHas("AlexandrianBanishII") && icon == 93u)
            dtEx4BanishIIStacks.Add(new(actor, 4f, Now.AddSeconds(5.8f), 4, 4, 0UL));

        if (EwExHas("AlexandrianBanishIII") && icon == 597u)
        {
            var dummyPoly = JeunoClipperHelper.BuildFromRelative([DtEx4CircleContour(actor.Actor.Position.X - Center.X, actor.Actor.Position.Z - Center.Z, 4f, 25)]);
            dtEx4BanishIIIBaits.Add((Primary ?? actor, actor, Now.AddSeconds(4.1d), new JeunoClipperPolygonTemplate(dummyPoly, Center), dummyPoly, Center, 20f));
        }

        if (EwExHas("AlexandrianBanishIIITargetHint") && icon == 597u)
        {
            dtEx4BanishIIIHintSlot = tSlot;
            DtEx4LongestActiveChain(dtEx4InnerTiles, dtEx4OuterTiles, out var lIn, out var lOut);
            var contours = new List<Vector2[]>();
            var ha = 22.5f * MathConstants.DegToRad;
            foreach (var idx in lIn)
                contours.Add(DtEx4DonutSegmentContour(0f, 0f, 2f, 8f, DtEx4TileAngles[idx], ha, 8));
            foreach (var idx in lOut)
                contours.Add(DtEx4DonutSegmentContour(0f, 0f, 8f, 16f, DtEx4TileAngles[idx], ha, 8));
            if (contours.Count > 0)
            {
                var poly = JeunoClipperHelper.BuildFromRelative(contours);
                dtEx4BanishIIIHint = (new JeunoClipperPolygonTemplate(poly, Center), new JeunoInvertedPolygonTemplate(poly, Center, 16f), Center, Now.AddSeconds(4.1d));
            }
        }
    }

    private void DtEx4TryInitThunderII()
    {
        if (dtEx4ThunderIIRots.Count == 3 && dtEx4ThunderIIInc != 0f)
        {
            var origin = SbExQuantized(Center);
            for (var i = 0; i < 3; ++i)
                dtEx4ThunderIISequences.Add((origin, dtEx4ThunderIIRots[i], dtEx4ThunderIIInc, dtEx4ThunderIIAct, 1f, 15, 2));
            dtEx4ThunderIIRots.Clear();
            dtEx4ThunderIIInc = 0f;
        }
    }

    private static void DtEx4AnalyzeOuterTowers(bool[] ring, out int midTile, out int opp1, out int opp2, out int oppMid)
    {
        var active = new List<int>();
        for (var i = 0; i < 8; ++i)
            if (ring[i]) active.Add(i);
        if (active.Count < 2)
        {
            midTile = opp1 = opp2 = oppMid = 0;
            return;
        }
        var i1 = active[0];
        var i2 = active[1];
        if (((i2 - i1 + 8) & 7) == 6)
            (i1, i2) = (i2, i1);
        midTile = (i1 + 1) & 7;
        opp1 = (i1 + 4) & 7;
        opp2 = (i2 + 4) & 7;
        oppMid = (midTile + 4) & 7;
    }

    private static bool DtEx4Find4Inactive(bool[] inner, bool[] outer, out int[] innerTiles, out int[] outerTiles)
    {
        for (var i = 0; i < 8; ++i)
        {
            var next = (i + 1) & 7;
            if (!inner[i] && !outer[i] && !inner[next] && !outer[next])
            {
                innerTiles = [i, next];
                outerTiles = [i, next];
                return true;
            }
        }
        innerTiles = [];
        outerTiles = [];
        return false;
    }

    private static void DtEx4LongestActiveChain(bool[] inner, bool[] outer, out int[] innerResult, out int[] outerResult)
    {
        var visited = new bool[8, 2];
        var bestInner = new List<int>();
        var bestOuter = new List<int>();
        var stack = new Stack<(int Idx, int Ring)>();
        for (var i = 0; i < 8; ++i)
        {
            for (var ring = 0; ring < 2; ++ring)
            {
                if (visited[i, ring] || !(ring == 0 ? inner[i] : outer[i])) continue;
                var curIn = new List<int>();
                var curOut = new List<int>();
                stack.Push((i, ring));
                while (stack.Count > 0)
                {
                    var (idx, r) = stack.Pop();
                    if (visited[idx, r]) continue;
                    visited[idx, r] = true;
                    if (r == 0) curIn.Add(idx); else curOut.Add(idx);
                    if (!visited[idx, 1 - r] && (1 - r == 0 ? inner[idx] : outer[idx]))
                        stack.Push((idx, 1 - r));
                    var prev = (idx + 7) & 7;
                    if (!visited[prev, r] && (r == 0 ? inner[prev] : outer[prev]))
                        stack.Push((prev, r));
                    var next = (idx + 1) & 7;
                    if (!visited[next, r] && (r == 0 ? inner[next] : outer[next]))
                        stack.Push((next, r));
                }
                if (curIn.Count + curOut.Count > bestInner.Count + bestOuter.Count)
                {
                    bestInner = curIn;
                    bestOuter = curOut;
                }
            }
        }
        innerResult = [.. bestInner];
        outerResult = [.. bestOuter];
    }

    private bool StartDtEx4Rule(BozjaActor actor, BozjaRule rule)
    {
        var aid = actor.Cast!.ActionId;
        switch (rule.Component)
        {
            case "ArenaChanges" when aid == 43194u:
                dtEx4ArenaAoe = (AllianceRaidwideActivation(actor, 0.1d), true);
                return true;
            case "ActiveTiles" when dtEx4ActiveTileAoes.Count == 0 && aid is 43199u or 43236u or 43238u or 43450u or 43451u:
                dtEx4ActiveTileActivation = AllianceRaidwideActivation(actor);
                DtEx4AddActiveTileAoes();
                return true;
            case "Towers1" when aid == 43226u:
                dtEx4Towers1.Add(new(actor.Cast.Location, 3f, 1, 1, dtEx4Towers1Forbidden, AllianceRaidwideActivation(actor)));
                return true;
            case "Towers2":
                if (aid == 43068u)
                    dtEx4Towers2.Add(new(actor.Cast.Location, 3f, 3, 3, dtEx4Towers2Forbidden, AllianceRaidwideActivation(actor)));
                else if (aid is 43187u or 43188u)
                    dtEx4Towers2Forbidden = 0;
                return true;
            case "SpearpointPushBait" when aid is 43187u or 43188u:
                dtEx4SpearpointBaits.Clear();
                return true;
            case "AlexandrianThunderII" when aid == 43199u:
                dtEx4ThunderIIRots.Add(actor.Cast.Rotation ?? actor.Actor.Rotation);
                DtEx4TryInitThunderII();
                return true;
            case "AlexandrianThunderIIISpread" when aid == 43236u:
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } target)
                    dtEx4ThunderIIISpreads.Add(new(target, 4f, AllianceRaidwideActivation(actor)));
                return true;
            case "ThunderSlash" when aid == 43216u:
                dtEx4ThunderSlashAoes.Add((actor.Cast.Location, actor.Cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor)));
                return true;
            case "AlexandrianThunderIV" when aid is 43450u or 43451u:
                dtEx4ThunderIVAoes.Add((aid == 43450u ? DtEx4ThunderIVCircle : DtEx4ThunderIVDonut, actor.Cast.Location, AllianceRaidwideActivation(actor)));
                return true;
            case "Emblazon" when aid is 43231u or 43233u:
            {
                var act = AllianceRaidwideActivation(actor, 4.5d);
                var forb = ~dtEx4EmblazonAllowed;
                if (aid == 43231u)
                {
                    if (!dtEx4EmblazonPattern)
                    {
                        int[] indices = [0, 7, 4, 3];
                        foreach (var idx in indices)
                            dtEx4EmblazonTowers.Add((DtEx4TileDonutInner, DtEx4TileAngles[idx], act, forb));
                    }
                    else
                    {
                        int[] indices = [0, 7, 4, 3];
                        foreach (var idx in indices)
                            dtEx4EmblazonTowers.Add((DtEx4TileDonutOuter, DtEx4TileAngles[idx], act, forb));
                    }
                }
                else
                {
                    if (dtEx4EmblazonPattern)
                    {
                        int[] indices = [3, 4, 7, 0];
                        foreach (var idx in indices)
                            dtEx4EmblazonTowers.Add((DtEx4TileDonutInner, DtEx4TileAngles[idx], act, forb));
                    }
                    else
                    {
                        int[] indices = [3, 4, 7, 0];
                        foreach (var idx in indices)
                            dtEx4EmblazonTowers.Add((DtEx4TileDonutOuter, DtEx4TileAngles[idx], act, forb));
                    }
                }
                return true;
            }
            case "HolyHazard" when aid == 43234u:
                dtEx4HolyHazardAoes.Add((actor.Cast.Location, actor.Cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor)));
                return true;
        }
        return false;
    }

    private bool FinishDtEx4Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Towers1" when aid == 43226u:
                ++dtEx4Towers1Casts;
                return true;
            case "Towers2" when aid == 43068u:
                dtEx4Towers2.Clear();
                return true;
            case "SpearpointPushAOE" when aid is 43187u or 43188u:
                Casts.RemoveAll(c => c.Rule == rule);
                return true;
            case "AlexandrianThunderIIISpread" when aid == 43236u:
            {
                var idx = dtEx4ThunderIIISpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idx >= 0)
                {
                    ++dtEx4ThunderIIIFinishedSpreads;
                    dtEx4ThunderIIISpreads.RemoveAt(idx);
                }
                return true;
            }
            case "AlexandrianThunderIIIAOE" when aid == 43238u:
                ++dtEx4ThunderIIIOrderCasts;
                return true;
            case "ThunderSlash" when aid == 43216u:
                ++dtEx4ThunderSlashCasts;
                if (dtEx4ThunderSlashAoes.Count != 0) dtEx4ThunderSlashAoes.RemoveAt(0);
                return true;
            case "AlexandrianThunderIV" when aid is 43450u or 43451u:
                ++dtEx4ThunderIVCasts;
                if (dtEx4ThunderIVAoes.Count != 0) dtEx4ThunderIVAoes.RemoveAt(0);
                return true;
            case "ValorousAscensionRect" when aid == 43210u:
                ++dtEx4ValorousRectCasts;
                if (dtEx4ValorousRects.Count != 0) dtEx4ValorousRects.RemoveAt(0);
                return true;
            case "HolyHazard" when aid == 43234u:
                ++dtEx4HolyHazardCasts;
                if (dtEx4HolyHazardAoes.Count != 0) dtEx4HolyHazardAoes.RemoveAt(0);
                return true;
        }
        return false;
    }

    private void DtEx4Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        if (EwExHas("ShockSpread") && action == 43177u)
            ++dtEx4ShockSpreadCasts;

        if (EwExHas("ShockAOE"))
        {
            if (action is 43170u or 43177u)
            {
                var isDonut = action == 43177u;
                dtEx4ShockAoes.Add((isDonut ? DtEx4ShockDonut : DtEx4ShockCircle, SbExQuantized(caster.Actor.Position)));
                if (isDonut) ++dtEx4ShockDonuts; else ++dtEx4ShockCircles;
            }
            else if (action is 43176u or 43178u or 43179u)
            {
                if (++dtEx4ShockAoeCasts == 2 * dtEx4ShockCircles + 11 * dtEx4ShockDonuts)
                    dtEx4ShockAoeDone = true;
            }
        }

        if (EwExHas("SpecterOfTheLost") && action == 43168u)
        {
            ++dtEx4SpecterCasts;
            dtEx4SpecterActivation = default;
        }

        if (EwExHas("EscelonsFall") && action == 43183u)
        {
            ++dtEx4EscelonsCasts;
            if ((dtEx4EscelonsCasts & 3) == 0)
            {
                if (dtEx4EscelonsOrder.Count != 0) dtEx4EscelonsOrder.RemoveAt(0);
                dtEx4EscelonsForbidden = 0;
                dtEx4EscelonsCur = dtEx4EscelonsOrder.Count != 0 ? dtEx4EscelonsOrder[0] : 0;
            }
            if (Actors.TryGetValue(target, out var targ) && SbExSlot(targ) is var s and >= 0 and < 64)
                dtEx4EscelonsForbidden |= 1UL << s;
            dtEx4EscelonsActivation = Now.AddSeconds(3d);
        }

        if (EwExHas("StockBreak") && action is 43222u or 43225u)
            ++dtEx4StockCasts;

        if (EwExHas("AlexandrianThunderII") && action is 43199u or 43064u)
        {
            var pos = caster.Actor.Position;
            var bestIdx = -1;
            var bestScore = float.MaxValue;
            for (var i = 0; i < dtEx4ThunderIISequences.Count; ++i)
            {
                var s = dtEx4ThunderIISequences[i];
                var dOrigin = DistanceSquared(s.Origin, pos);
                if (dOrigin > 1f) continue;
                var diff = MathF.Abs(MathF.IEEERemainder(s.Rotation - caster.Actor.Rotation, MathF.Tau));
                var score = dOrigin + diff;
                if (diff < 0.05f && score < bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                ++dtEx4ThunderIICasts;
                var s = dtEx4ThunderIISequences[bestIdx];
                var rem = s.Remaining - 1;
                if (rem <= 0)
                    dtEx4ThunderIISequences.RemoveAt(bestIdx);
                else
                    dtEx4ThunderIISequences[bestIdx] = (s.Origin, s.Rotation + s.Inc, s.Inc, Now.AddSeconds(s.Interval), s.Interval, rem, s.MaxShown);
            }
        }

        if (EwExHas("DonutSectorTowers") && action == 43201u)
            ++dtEx4DonutTowersCasts;

        if (EwExHas("Emblazon") && action == 43040u)
            ++dtEx4EmblazonCasts;

        if (EwExHas("AlexandrianBanishII") && action == 43218u)
        {
            dtEx4BanishIIStacks.Clear();
        }

        if (EwExHas("AlexandrianBanishIII") && action == 43241u)
            ++dtEx4BanishIIICasts;

        if (EwExHas("PowerBreak") && action is 43184u or 43185u)
            ++dtEx4PowerBreakCasts;

        if (EwExHas("ValorousAscension") && action is 43207u or 43208u or 43209u)
            IncEwExCount("ValorousAscension");
    }

    private Vector3 DtEx4SpearpointSafeSpot(in EwExBait b)
    {
        var pos = b.Source.Actor.Position;
        var a90 = 90f * MathConstants.DegToRad;
        var offsetDir = pos.X < 100f
            ? (MathF.Abs(dtEx4SpearpointOffset + a90) < 0.05f ? 1f : -1f)
            : (MathF.Abs(dtEx4SpearpointOffset - a90) < 0.05f ? 1f : -1f);
        return (pos + new Vector3(0f, 0f, offsetDir * 8f)) with { Y = 0f };
    }

    private static float DtEx4EmblazonHalfAngle(GeometryTemplate shape)
        => shape is PtDonutSectorTemplate ds ? ds.Angle * 0.5f : 22.5f * MathConstants.DegToRad;

    private static (float Inner, float Outer) DtEx4EmblazonRadii(GeometryTemplate shape)
        => shape is PtDonutSectorTemplate ds ? (ds.Inner, ds.Outer) : (2f, 8f);

    private static bool DtEx4InEmblazonTower(Vector3 pos, Vector3 center, GeometryTemplate shape, float rotRad)
    {
        var (inner, outer) = DtEx4EmblazonRadii(shape);
        var dSq = (pos.X - center.X) * (pos.X - center.X) + (pos.Z - center.Z) * (pos.Z - center.Z);
        if (dSq < inner * inner || dSq > outer * outer) return false;
        return SbExConeCheck(pos, center, outer, rotRad, DtEx4EmblazonHalfAngle(shape));
    }

    private IEnumerable<BozjaAoe> DtEx4Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        var slot = viewer != null ? SbExSlot(viewer) : -1;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (dtEx4ArenaAoe.HasAoe)
                    yield return new(EwExMakeCast(rule, Primary, DtEx4ArenaCenterCircle, Center, 0f, dtEx4ArenaAoe.Activation), false);
                yield break;
            case "ActiveTiles":
                foreach (var t in dtEx4ActiveTileAoes)
                    yield return new(EwExMakeCast(rule, Primary, t.Shape, Center, t.Rotation, t.Activation), false);
                yield break;
            case "Towers1":
                foreach (var a in EwExTowersVisible(viewer, rule, dtEx4Towers1)) yield return a;
                yield break;
            case "ShockSpread":
                foreach (var a in EwExBaitVisible(viewer, rule, dtEx4ShockBaits, true)) yield return a;
                yield break;
            case "ShockAOE":
                foreach (var a in dtEx4ShockAoes)
                    yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, 0f, default), false);
                yield break;
            case "SpecterOfTheLost":
                foreach (var t in dtEx4SpecterTethers)
                {
                    if (ReferenceEquals(t.Player, viewer)) continue;
                    var rot = SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                    yield return new(EwExMakeCast(rule, t.Enemy, DtEx4SpecterCone, t.Enemy.Actor.Position, rot, dtEx4SpecterActivation), false);
                }
                yield break;
            case "EscelonsFall":
                foreach (var a in EwExBaitVisible(viewer, rule, dtEx4EscelonsBaits, false)) yield return a;
                yield break;
            case "Towers2":
                foreach (var a in EwExTowersVisible(viewer, rule, dtEx4Towers2)) yield return a;
                yield break;
            case "AlexandrianThunderII":
                foreach (var s in dtEx4ThunderIISequences)
                {
                    var lim = Math.Min(s.Remaining, s.MaxShown);
                    var baseTime = s.NextAct > Now ? s.NextAct : Now;
                    for (var i = 1; i < lim; ++i)
                        yield return new(EwExMakeCast(rule, Primary, DtEx4ThunderIICone, s.Origin, s.Rotation + s.Inc * i, baseTime.AddSeconds(s.Interval * i)), false, true);
                    if (s.Remaining != 0)
                    {
                        var danger = s.Remaining > 1;
                        yield return new(EwExMakeCast(rule, Primary, DtEx4ThunderIICone, s.Origin, s.Rotation, s.NextAct), danger, true);
                    }
                }
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var s in dtEx4ThunderIIISpreads)
                    if (!ReferenceEquals(s.Target, viewer))
                        yield return new(EwExMakeCast(rule, s.Target, DtEx4ThunderIIISpreadCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "ThunderSlash":
                var thunderSlashDanger = dtEx4ThunderSlashAoes.Count > 2;
                for (var i = 0; i < dtEx4ThunderSlashAoes.Count && i < 2; ++i)
                    yield return new(EwExMakeCast(rule, Primary, DtEx4ThunderSlashCone, dtEx4ThunderSlashAoes[i].Origin, dtEx4ThunderSlashAoes[i].Rotation, dtEx4ThunderSlashAoes[i].Activation), thunderSlashDanger);
                yield break;
            case "AlexandrianThunderIV":
                if (dtEx4ThunderIVAoes.Count != 0)
                    yield return new(EwExMakeCast(rule, Primary, dtEx4ThunderIVAoes[0].Shape, dtEx4ThunderIVAoes[0].Origin, 0f, dtEx4ThunderIVAoes[0].Activation), false);
                yield break;
            case "DonutSectorTowers":
                if (viewer != null && dtEx4DonutTowers.Count != 0)
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4DonutTowers)
                    {
                        var geom = t.DrawShape.Resolve(t.Center, t.RotationRad, null);
                        var inside = geom.Contains(pos);
                        var forb = slot >= 0 && (t.ForbiddenMask & (1UL << slot)) != 0;
                        var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && geom.Contains(lp.Actor.Actor.Position));
                        if (forb || (!inside && cnt >= t.MaxSoakers))
                            yield return new(EwExMakeCast(rule, Primary, t.DrawShape, t.Center, t.RotationRad, t.Activation), false);
                    }
                }
                yield break;
            case "Emblazon":
                if (viewer != null && slot is >= 0 and < 64 && (((dtEx4EmblazonAllowed & (1UL << slot)) != 0) || ((dtEx4EmblazonForbiddenBanish & (1UL << slot)) != 0)))
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4EmblazonTowers)
                    {
                        var inside = DtEx4InEmblazonTower(pos, Center, t.Shape, t.Rotation);
                        var forb = (t.ForbiddenMask & (1UL << slot)) != 0;
                        var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && DtEx4InEmblazonTower(lp.Actor.Actor.Position, Center, t.Shape, t.Rotation));
                        if (forb || (!inside && cnt >= 1))
                            yield return new(EwExMakeCast(rule, Primary, t.Shape, Center, t.Rotation, t.Activation), false);
                    }
                }
                yield break;
            case "AlexandrianBanishIII":
                if (viewer != null && dtEx4BanishIIIBaits.Count != 0)
                {
                    var b = dtEx4BanishIIIBaits[0];
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new(EwExMakeCast(rule, b.Source, b.DrawShape, b.PolyCenter, 0f, b.Activation), false, SafeColor: true);
                }
                yield break;
            case "AlexandrianBanishIIITargetHint":
                if (dtEx4BanishIIIHint is { } hint && slot >= 0 && slot == dtEx4BanishIIIHintSlot)
                    yield return new(EwExMakeCast(rule, Primary, hint.DrawShape, hint.Center, 0f, hint.Activation), false, true, SafeColor: true);
                yield break;
            case "ValorousAscensionRect":
                if (dtEx4ValorousRects.Count > 1)
                    for (var i = 0; i < 2; ++i)
                        yield return new(EwExMakeCast(rule, Primary, DtEx4ValorousRect, dtEx4ValorousRects[i].Origin, dtEx4ValorousRects[i].Rotation, dtEx4ValorousRects[i].Activation), false);
                yield break;
            case "HolyHazard":
                for (var i = 0; i < dtEx4HolyHazardAoes.Count && i < 2; ++i)
                    yield return new(EwExMakeCast(rule, Primary, DtEx4HolyHazardCone, dtEx4HolyHazardAoes[i].Origin, dtEx4HolyHazardAoes[i].Rotation, dtEx4HolyHazardAoes[i].Activation), false);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> DtEx4Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "Towers1":
                foreach (var h in EwExTowersHints(viewer, dtEx4Towers1)) yield return h;
                yield break;
            case "ShockSpread":
                foreach (var h in EwExBaitHints(viewer, dtEx4ShockBaits, true, 0UL)) yield return h;
                yield break;
            case "SpecterOfTheLost":
                if (dtEx4SpecterPlayers == 0 || slot < 0) yield break;
                if (EwExTank(viewer))
                {
                    if ((dtEx4SpecterPlayers & (1UL << slot)) == 0)
                    {
                        yield return new("Grab the tether!", true);
                        yield break;
                    }
                    foreach (var (_, p) in SbExLivingParty(true))
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        var clipped = false;
                        foreach (var t in dtEx4SpecterTethers)
                        {
                            if (ReferenceEquals(t.Player, viewer)) continue;
                            var dir = SbExAngleFromDirection(p.Actor.Position.X - t.Enemy.Actor.Position.X, p.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                            if (SbExConeCheck(p.Actor.Position, t.Enemy.Actor.Position, 48f, dir, 22.5f * MathConstants.DegToRad))
                            { clipped = true; break; }
                        }
                        if (clipped) { yield return new("GTFO from raid!", true); yield break; }
                    }
                }
                else
                {
                    if ((dtEx4SpecterPlayers & (1UL << slot)) != 0) yield return new("Hit by tankbuster", true);
                    if ((dtEx4SpecterInAnyAoe & (1UL << slot)) != 0) yield return new("GTFO from tankbuster!", true);
                }
                yield break;
            case "EscelonsFall":
                foreach (var h in EwExBaitHints(viewer, dtEx4EscelonsBaits, false, dtEx4EscelonsForbidden)) yield return h;
                yield break;
            case "StockBreak":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx4StockStacks, [])) yield return h;
                yield break;
            case "Towers2":
                foreach (var h in EwExTowersHints(viewer, dtEx4Towers2)) yield return h;
                yield break;
            case "SpearpointPushBait":
                if (dtEx4SpearpointBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                    yield return new("Bait away at marked spot!", true);
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var s in dtEx4ThunderIIISpreads)
                    if (!ReferenceEquals(s.Target, viewer) && SbExInCircle(viewer.Actor.Position, SbExQuantized(s.Target.Actor.Position), 4f))
                    {
                        yield return new("GTFO from spreads!", true);
                        yield break;
                    }
                yield break;
            case "DonutSectorTowers":
                if (slot >= 0 && dtEx4DonutTowers.Count != 0)
                {
                    var pos = viewer.Actor.Position;
                    if (dtEx4DonutTowers.Any(t => (t.ForbiddenMask & (1UL << slot)) != 0 && t.AvoidShape.Resolve(t.Center, t.RotationRad, null).Contains(pos)))
                    {
                        yield return new("GTFO from tower!", true);
                        yield break;
                    }
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4DonutTowers)
                    {
                        var geom = t.DrawShape.Resolve(t.Center, t.RotationRad, null);
                        if ((t.ForbiddenMask & (1UL << slot)) == 0 && geom.Contains(pos))
                        {
                            var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && geom.Contains(lp.Actor.Actor.Position));
                            if (cnt < t.MinSoakers) yield return new("Too few soakers in the tower!", true);
                            else if (cnt > t.MaxSoakers) yield return new("Too many soakers in the tower!", true);
                            else yield return new("Soak the tower!", false);
                            yield break;
                        }
                    }
                    foreach (var t in dtEx4DonutTowers)
                        if ((t.ForbiddenMask & (1UL << slot)) == 0)
                        {
                            var geom = t.DrawShape.Resolve(t.Center, t.RotationRad, null);
                            var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && geom.Contains(lp.Actor.Actor.Position));
                            if (cnt < t.MaxSoakers)
                            {
                                yield return new("Soak the tower!", true);
                                yield break;
                            }
                        }
                }
                yield break;
            case "Emblazon":
                if (slot is >= 0 and < 64 && dtEx4EmblazonTowers.Count != 0 && (((dtEx4EmblazonAllowed & (1UL << slot)) != 0) || ((dtEx4EmblazonForbiddenBanish & (1UL << slot)) != 0)))
                {
                    var pos = viewer.Actor.Position;
                    if (dtEx4EmblazonTowers.Any(t => (t.ForbiddenMask & (1UL << slot)) != 0 && DtEx4InEmblazonTower(pos, Center, t.Shape, t.Rotation)))
                    {
                        yield return new("GTFO from tower!", true);
                        yield break;
                    }
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4EmblazonTowers)
                        if ((t.ForbiddenMask & (1UL << slot)) == 0 && DtEx4InEmblazonTower(pos, Center, t.Shape, t.Rotation))
                        {
                            var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && DtEx4InEmblazonTower(lp.Actor.Actor.Position, Center, t.Shape, t.Rotation));
                            if (cnt < 1) yield return new("Too few soakers in the tower!", true);
                            else if (cnt > 1) yield return new("Too many soakers in the tower!", true);
                            else yield return new("Soak the tower!", false);
                            yield break;
                        }
                    foreach (var t in dtEx4EmblazonTowers)
                        if ((t.ForbiddenMask & (1UL << slot)) == 0)
                        {
                            var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && DtEx4InEmblazonTower(lp.Actor.Actor.Position, Center, t.Shape, t.Rotation));
                            if (cnt < 1) { yield return new("Soak the tower!", true); yield break; }
                        }
                }
                yield break;
            case "AlexandrianBanishII":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx4BanishIIStacks, [])) yield return h;
                yield break;
            case "ThornyVine":
                if (!dtEx4VineAssigned && dtEx4EmblazonWedgeCenterDir != default)
                    yield return new("Meet at marked spot for chains!", true);
                else if (slot is >= 0 and < 64 && dtEx4VinePartners[slot] != null)
                    yield return new("Break the chains!", true);
                yield break;
            case "AlexandrianBanishIII":
                if (dtEx4BanishIIIBaits.Count != 0)
                {
                    var b = dtEx4BanishIIIBaits[0];
                    if (ReferenceEquals(b.Target, viewer))
                    {
                        yield return new("Intersect marked tiles to share damage over distance!", true);
                    }
                    else
                    {
                        var inside = b.Poly.Contains(viewer.Actor.Position.X - b.PolyCenter.X, viewer.Actor.Position.Z - b.PolyCenter.Z);
                        yield return new("Stack!", !inside);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<string> DtEx4GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "EscelonsFall" && dtEx4EscelonsOrder.Count != 0)
            yield return string.Join(" -> ", dtEx4EscelonsOrder.Select(m => m == 1 ? "Near" : "Far"));
        if (rule.Component == "AlexandrianThunderII" && dtEx4ThunderIICasts == 0 && dtEx4ThunderIIClockwise != null)
            yield return "Go to marked area for rotation start!";
    }

    private IEnumerable<BozjaZone> DtEx4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (dtEx4ArenaAoe.HasAoe)
                    yield return new("dtex4/arena", rule.Component, dtEx4ArenaAoe.Activation, DtEx4ArenaCenterCircle, Center, 0f);
                yield break;
            case "ActiveTiles":
                for (var i = 0; i < dtEx4ActiveTileAoes.Count; ++i)
                    yield return new($"dtex4/tile/{i}", rule.Component, dtEx4ActiveTileAoes[i].Activation, dtEx4ActiveTileAoes[i].Shape, Center, dtEx4ActiveTileAoes[i].Rotation);
                yield break;
            case "Towers1":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx4Towers1, "dtex4/t1")) yield return z;
                yield break;
            case "ShockSpread":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx4ShockBaits, true)) yield return z;
                yield break;
            case "ShockAOE":
                for (var i = 0; i < dtEx4ShockAoes.Count; ++i)
                    yield return new($"dtex4/shock/{i}", rule.Component, default, dtEx4ShockAoes[i].Shape, dtEx4ShockAoes[i].Origin, 0f);
                yield break;
            case "SpecterOfTheLost":
                if (dtEx4SpecterPlayers != 0)
                {
                    foreach (var t in dtEx4SpecterTethers)
                    {
                        if (!ReferenceEquals(t.Player, viewer))
                        {
                            var rot = SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                            yield return new($"dtex4/specter/other/{t.Player.BirthOrder}", rule.Component, dtEx4SpecterActivation, DtEx4SpecterCone, t.Enemy.Actor.Position, rot);
                        }
                        else if (EwExTank(t.Player))
                        {
                            foreach (var (_, p) in SbExLivingParty())
                            {
                                if (ReferenceEquals(p, t.Player)) continue;
                                var rot = SbExAngleFromDirection(p.Actor.Position.X - t.Enemy.Actor.Position.X, p.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                                yield return new($"dtex4/specter/self/{p.BirthOrder}", rule.Component, dtEx4SpecterActivation,
                                    new SbExConeSdfTemplate(t.Enemy.Actor.Position with { Y = 0f }, 100f, rot, 22.5f * MathConstants.DegToRad), t.Enemy.Actor.Position, rot);
                            }
                        }
                    }
                }
                yield break;
            case "EscelonsFall":
                foreach (var z in EwExBaitNavigation(viewer, rule, dtEx4EscelonsBaits, false)) yield return z;
                yield break;
            case "StockBreak":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx4StockStacks, [])) yield return z;
                yield break;
            case "Towers2":
                foreach (var z in EwExTowersNavigation(viewer, rule, dtEx4Towers2, "dtex4/t2")) yield return z;
                yield break;
            case "SpearpointPushBait":
            {
                var selfBait = dtEx4SpearpointBaits.FirstOrDefault(b => ReferenceEquals(b.Target, viewer));
                if (selfBait != null)
                {
                    yield return new("dtex4/spbait/self", rule.Component, default,
                        new SbExInvertedCircleSdfTemplate(DtEx4SpearpointSafeSpot(selfBait), 1f), DtEx4SpearpointSafeSpot(selfBait), 0f);
                }
                else
                {
                    for (var i = 0; i < dtEx4SpearpointBaits.Count; ++i)
                    {
                        var b = dtEx4SpearpointBaits[i];
                        if (b.Source.Actor.Dead || ReferenceEquals(b.Target, viewer)) continue;
                        var rot = EwExBaitRotation(b);
                        var (sin, cos) = EwExDir(rot);
                        yield return new($"dtex4/spbait/other/{i}", rule.Component, b.Activation,
                            new EwExRectSdfTemplate(b.Source.Actor.Position with { Y = 0f }, sin, cos, 32f, 1f, 37f), b.Source.Actor.Position, rot);
                    }
                }
                yield break;
            }
            case "AlexandrianThunderII":
                for (var j = 0; j < dtEx4ThunderIISequences.Count; ++j)
                {
                    var s = dtEx4ThunderIISequences[j];
                    var lim = Math.Min(s.Remaining, s.MaxShown);
                    for (var i = 1; i < lim; ++i)
                        yield return new($"dtex4/t2seq/{j}/{i}", rule.Component, s.NextAct.AddSeconds(s.Interval * i), DtEx4ThunderIICone, s.Origin, s.Rotation + s.Inc * i);
                    if (s.Remaining != 0)
                        yield return new($"dtex4/t2seq/{j}/0", rule.Component, s.NextAct, DtEx4ThunderIICone, s.Origin, s.Rotation);
                }
                if (dtEx4ThunderIICasts == 0 && dtEx4ThunderIIClockwise is { } cw)
                {
                    var act = dtEx4ThunderIISequences.Count != 0 ? dtEx4ThunderIISequences[0].NextAct : DateTime.MaxValue;
                    var a75 = 7.5f * MathConstants.DegToRad;
                    var rot = cw ? DtEx4TileAngles[2] + a75 : DtEx4TileAngles[7] - a75;
                    yield return new("dtex4/t2safe", rule.Component, act,
                        new DtExDonutSectorSdfTemplate(Center, 2f, 8f, rot, 15f * MathConstants.DegToRad, true), Center, rot);
                }
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx4ThunderIIISpreads)) yield return z;
                yield break;
            case "ThunderSlash":
                for (var i = 0; i < dtEx4ThunderSlashAoes.Count && i < 2; ++i)
                    yield return new($"dtex4/tslash/{i}", rule.Component, dtEx4ThunderSlashAoes[i].Activation, DtEx4ThunderSlashCone, dtEx4ThunderSlashAoes[i].Origin, dtEx4ThunderSlashAoes[i].Rotation);
                yield break;
            case "AlexandrianThunderIV":
                if (dtEx4ThunderIVAoes.Count != 0)
                    yield return new("dtex4/t4", rule.Component, dtEx4ThunderIVAoes[0].Activation, dtEx4ThunderIVAoes[0].Shape, dtEx4ThunderIVAoes[0].Origin, 0f);
                yield break;
            case "DonutSectorTowers":
                if (slot >= 0 && dtEx4DonutTowers.Count != 0)
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    var joins = new List<GeometryTemplate>();
                    var avoids = new List<(GeometryTemplate Shape, Vector3 Center, float Rot, DateTime Act)>();
                    foreach (var t in dtEx4DonutTowers)
                    {
                        var geom = t.DrawShape.Resolve(t.Center, t.RotationRad, null);
                        var forb = (t.ForbiddenMask & (1UL << slot)) != 0;
                        var inside = geom.Contains(pos);
                        var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && geom.Contains(lp.Actor.Actor.Position));
                        var correct = cnt >= t.MinSoakers && cnt <= t.MaxSoakers;
                        if (!forb && (cnt < t.MaxSoakers || (inside && correct)))
                            joins.Add(t.JoinShape);
                        else if (forb || cnt > t.MaxSoakers || (!inside && correct))
                            avoids.Add((t.AvoidShape, t.Center, t.RotationRad, t.Activation));
                    }
                    if (joins.Count == 1)
                    {
                        yield return new("dtex4/dtower/join", rule.Component, dtEx4DonutTowers[0].Activation, joins[0], dtEx4DonutTowers[0].Center, 0f);
                    }
                    else if (joins.Count > 1)
                    {
                        var sdfs = joins.Select(j => j is ISbExDistanceTemplate s ? s : new DtExInvertedPolySdfAdapter((JeunoInvertedPolygonTemplate)j)).ToArray();
                        yield return new("dtex4/dtower/join", rule.Component, dtEx4DonutTowers[0].Activation, new SbExIntersectionSdfTemplate(sdfs), Center, 0f);
                    }
                    else
                    {
                        var act = dtEx4DonutTowers[0].Activation;
                        for (var i = 0; i < avoids.Count; ++i)
                            yield return new($"dtex4/dtower/avoid/{i}", rule.Component, act, avoids[i].Shape, avoids[i].Center, avoids[i].Rot);
                    }
                }
                yield break;
            case "Emblazon":
                if (slot is >= 0 and < 64 && dtEx4EmblazonTowers.Count != 0 && (((dtEx4EmblazonAllowed & (1UL << slot)) != 0) || ((dtEx4EmblazonForbiddenBanish & (1UL << slot)) != 0)))
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    var joins = new List<ISbExDistanceTemplate>();
                    var avoids = new List<(GeometryTemplate Shape, float Rot, DateTime Act)>();
                    foreach (var t in dtEx4EmblazonTowers)
                    {
                        var forb = (t.ForbiddenMask & (1UL << slot)) != 0;
                        var inside = DtEx4InEmblazonTower(pos, Center, t.Shape, t.Rotation);
                        var cnt = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && DtEx4InEmblazonTower(lp.Actor.Actor.Position, Center, t.Shape, t.Rotation));
                        var correct = cnt == 1;
                        var (inner, outer) = DtEx4EmblazonRadii(t.Shape);
                        var halfAngle = DtEx4EmblazonHalfAngle(t.Shape);
                        if (!forb && (cnt < 1 || (inside && correct)))
                            joins.Add(new DtExDonutSectorSdfTemplate(Center, inner, outer, t.Rotation, halfAngle, true));
                        else if (forb || cnt > 1 || (!inside && correct))
                            avoids.Add((new DtExDonutSectorSdfTemplate(Center, inner, outer, t.Rotation, halfAngle, false), t.Rotation, t.Activation));
                    }
                    if (joins.Count == 1)
                    {
                        yield return new("dtex4/emblazon/join", rule.Component, dtEx4EmblazonTowers[0].Activation, (GeometryTemplate)joins[0], Center, 0f);
                    }
                    else if (joins.Count > 1)
                    {
                        yield return new("dtex4/emblazon/join", rule.Component, dtEx4EmblazonTowers[0].Activation, new SbExIntersectionSdfTemplate([.. joins]), Center, 0f);
                    }
                    else
                    {
                        var act = dtEx4EmblazonTowers[0].Activation;
                        for (var i = 0; i < avoids.Count; ++i)
                            yield return new($"dtex4/emblazon/avoid/{i}", rule.Component, act, avoids[i].Shape, Center, avoids[i].Rot);
                    }
                }
                yield break;
            case "AlexandrianBanishII":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dtEx4BanishIIStacks, [])) yield return z;
                yield break;
            case "ThornyVine":
                if (slot is >= 0 and < 64 && dtEx4VinePartners[slot] is { } partner)
                {
                    var dist = MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position));
                    yield return new("dtex4/vine", rule.Component, Now.AddSeconds(10d), new SbExCircleSdfTemplate(partner.Actor.Position with { Y = 0f }, dist + 1f), partner.Actor.Position, 0f);
                }
                yield break;
            case "AlexandrianBanishIII":
                if (dtEx4BanishIIIBaits.Count != 0)
                {
                    var b = dtEx4BanishIIIBaits[0];
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new("dtex4/banish3", rule.Component, b.Activation, new JeunoInvertedPolygonTemplate(b.Poly, b.PolyCenter, b.PolyRadius), b.PolyCenter, 0f);
                }
                yield break;
            case "AlexandrianBanishIIITargetHint":
                if (dtEx4BanishIIIHint is { } hint && slot >= 0 && slot == dtEx4BanishIIIHintSlot)
                    yield return new("dtex4/banish3hint", rule.Component, hint.Activation, hint.NavShape, hint.Center, 0f);
                yield break;
            case "ValorousAscensionRect":
                if (dtEx4ValorousRects.Count > 1)
                    for (var i = 0; i < 2; ++i)
                        yield return new($"dtex4/valrect/{i}", rule.Component, dtEx4ValorousRects[i].Activation, DtEx4ValorousRect, dtEx4ValorousRects[i].Origin, dtEx4ValorousRects[i].Rotation);
                yield break;
            case "HolyHazard":
                for (var i = 0; i < dtEx4HolyHazardAoes.Count && i < 2; ++i)
                    yield return new($"dtex4/holy/{i}", rule.Component, dtEx4HolyHazardAoes[i].Activation, DtEx4HolyHazardCone, dtEx4HolyHazardAoes[i].Origin, dtEx4HolyHazardAoes[i].Rotation);
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> DtEx4Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Towers1":
                foreach (var d in EwExTowersDamage(dtEx4Towers1)) yield return d;
                yield break;
            case "ShockSpread":
                foreach (var d in EwExBaitDamage(dtEx4ShockBaits, true, null)) yield return d;
                yield break;
            case "StockBreak":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx4StockStacks, [])) yield return d;
                yield break;
            case "Towers2":
                foreach (var d in EwExTowersDamage(dtEx4Towers2)) yield return d;
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var d in EwExUniformStackSpreadDamage([], dtEx4ThunderIIISpreads, false)) yield return d;
                yield break;
            case "AlexandrianBanishII":
                foreach (var d in EwExUniformStackSpreadDamage(dtEx4BanishIIStacks, [])) yield return d;
                yield break;
            case "DonutSectorTowers":
                if (dtEx4DonutTowers.Count != 0)
                {
                    ulong mask = 0;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4DonutTowers)
                    {
                        var geom = t.DrawShape.Resolve(t.Center, t.RotationRad, null);
                        foreach (var (s, p) in living)
                            if ((t.ForbiddenMask & (1UL << s)) == 0 && geom.Contains(p.Actor.Position))
                                mask |= 1UL << s;
                    }
                    yield return new(mask, dtEx4DonutTowers[0].Activation, "Raidwide");
                }
                yield break;
            case "Emblazon":
                if (dtEx4EmblazonTowers.Count != 0)
                {
                    ulong mask = 0;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4EmblazonTowers)
                        foreach (var (s, p) in living)
                            if ((t.ForbiddenMask & (1UL << s)) == 0 && DtEx4InEmblazonTower(p.Actor.Position, Center, t.Shape, t.Rotation))
                                mask |= 1UL << s;
                    yield return new(mask, dtEx4EmblazonTowers[0].Activation, "Raidwide");
                }
                yield break;
            case "AlexandrianBanishIII":
                if (dtEx4BanishIIIBaits.Count != 0)
                    yield return new(ulong.MaxValue, dtEx4BanishIIIBaits.Min(b => b.Activation), "Shared");
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "Towers1":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx4Towers1)) yield return o;
                yield break;
            case "ShockSpread":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx4ShockBaits, true)) yield return o;
                yield break;
            case "SpecterOfTheLost":
                foreach (var t in dtEx4SpecterTethers)
                    if (ReferenceEquals(t.Player, viewer))
                    {
                        var rot = SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z);
                        yield return (EwExMakeCast(rule, t.Enemy, DtEx4SpecterCone, t.Enemy.Actor.Position, rot, dtEx4SpecterActivation), false);
                    }
                yield break;
            case "EscelonsFall":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx4EscelonsBaits, false)) yield return o;
                yield break;
            case "StockBreak":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx4StockStacks, [])) yield return o;
                yield break;
            case "Towers2":
                foreach (var o in EwExTowersOutlines(viewer, rule, dtEx4Towers2)) yield return o;
                yield break;
            case "SpearpointPushBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, dtEx4SpearpointBaits, false, true)) yield return o;
                foreach (var b in dtEx4SpearpointBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (EwExMakeCast(rule, b.Source, DtEx4SpearpointSafeCircle, DtEx4SpearpointSafeSpot(b), 0f, b.Activation), true);
                yield break;
            case "AlexandrianThunderII":
                if (dtEx4ThunderIICasts == 0 && dtEx4ThunderIIClockwise is { } cw)
                {
                    var a75 = 7.5f * MathConstants.DegToRad;
                    var rot = cw ? DtEx4TileAngles[2] + a75 : DtEx4TileAngles[7] - a75;
                    yield return (EwExMakeCast(rule, Primary, DtEx4ThunderIISafeSector, Center, rot, default), true);
                }
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var s in dtEx4ThunderIIISpreads)
                    if (ReferenceEquals(s.Target, viewer))
                        yield return (EwExMakeCast(rule, s.Target, DtEx4ThunderIIISpreadCircle, SbExQuantized(s.Target.Actor.Position), 0f, s.Activation), false);
                yield break;
            case "DonutSectorTowers":
                if (slot >= 0 && dtEx4DonutTowers.Count != 0)
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4DonutTowers)
                    {
                        if ((t.ForbiddenMask & (1UL << slot)) != 0) continue;
                        var geom = t.AvoidShape.Resolve(t.Center, t.RotationRad, null);
                        var isInside = geom.Contains(pos);
                        var numInside = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && geom.Contains(lp.Actor.Actor.Position));
                        var safe = numInside < t.MaxSoakers || (isInside && numInside <= t.MaxSoakers);
                        if (safe || (isInside && numInside > t.MaxSoakers))
                            yield return (EwExMakeCast(rule, Primary, t.DrawShape, t.Center, t.RotationRad, t.Activation), safe);
                    }
                }
                yield break;
            case "Emblazon":
                if (slot is >= 0 and < 64 && (dtEx4EmblazonAllowed & (1UL << slot)) != 0 && dtEx4EmblazonTowers.Count != 0)
                {
                    var pos = viewer.Actor.Position;
                    var living = SbExLivingParty(true).ToArray();
                    foreach (var t in dtEx4EmblazonTowers)
                    {
                        if ((t.ForbiddenMask & (1UL << slot)) != 0) continue;
                        var isInside = DtEx4InEmblazonTower(pos, Center, t.Shape, t.Rotation);
                        var numInside = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && DtEx4InEmblazonTower(lp.Actor.Actor.Position, Center, t.Shape, t.Rotation));
                        var safe = numInside < 1 || (isInside && numInside <= 1);
                        if (safe || (isInside && numInside > 1))
                            yield return (EwExMakeCast(rule, Primary, t.Shape, Center, t.Rotation, t.Activation), safe);
                    }
                }
                yield break;
            case "AlexandrianBanishII":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dtEx4BanishIIStacks, [])) yield return o;
                yield break;
            case "ThornyVine":
                if (!dtEx4VineAssigned && dtEx4EmblazonWedgeCenterDir != default)
                    yield return (EwExMakeCast(rule, Primary, DtEx4VineSafeCircle, Center - 5f * dtEx4EmblazonWedgeCenterDir, 0f, default), true);
                yield break;
            case "AlexandrianBanishIII":
                if (dtEx4BanishIIIBaits.Count != 0 && ReferenceEquals(dtEx4BanishIIIBaits[0].Target, viewer))
                    yield return (EwExMakeCast(rule, viewer, DtEx4BanishCircle, viewer.Actor.Position, 0f, dtEx4BanishIIIBaits[0].Activation), true);
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DtEx4ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "SpecterOfTheLost":
                foreach (var t in dtEx4SpecterTethers)
                    yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, EwExTank(t.Player));
                yield break;
            case "SpearpointPushBait":
                foreach (var b in dtEx4SpearpointBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (b.Source.Actor.Position, viewer.Actor.Position, false);
                yield break;
            case "ThornyVine":
                if (slot is >= 0 and < 64 && dtEx4VinePartners[slot] is { } p)
                    yield return (viewer.Actor.Position, p.Actor.Position, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx4ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShockSpread":
                foreach (var p in EwExBaitImportantPlayers(dtEx4ShockBaits)) yield return p;
                yield break;
            case "SpecterOfTheLost":
                foreach (var (ps, p) in EwExAllSlots())
                {
                    if ((dtEx4SpecterPlayers & (1UL << ps)) != 0)
                        yield return (p, true, null);
                    else if (EwExTank(viewer) && (dtEx4SpecterInAnyAoe & (1UL << ps)) != 0)
                        yield return (p, false, null);
                }
                yield break;
            case "EscelonsFall":
                foreach (var p in EwExBaitImportantPlayers(dtEx4EscelonsBaits)) yield return p;
                yield break;
            case "StockBreak":
                foreach (var s in dtEx4StockStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "SpearpointPushBait":
                foreach (var p in EwExBaitImportantPlayers(dtEx4SpearpointBaits)) yield return p;
                yield break;
            case "AlexandrianThunderIIISpread":
                foreach (var s in dtEx4ThunderIIISpreads)
                    yield return (s.Target, true, null);
                yield break;
            case "AlexandrianBanishII":
                foreach (var s in dtEx4BanishIIStacks)
                    if (!s.Target.Destroyed && !s.Target.Actor.Dead)
                        yield return (s.Target, false, null);
                yield break;
            case "ThornyVine":
            {
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && dtEx4VinePartners[slot] is { } p)
                    yield return (p, true, null);
                yield break;
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> DtEx4DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false, true);
        if (EwExHas("RosebloodDrop"))
            foreach (var add in Actors.Values.OrderBy(a => a.BirthOrder))
                if (!add.Destroyed && add.Actor.Oid == 0x47C2u)
                    yield return (add, false, true);
    }

    internal int DtEx4ShockBaitsCount => dtEx4ShockBaits.Count;
    internal int DtEx4Towers1Count => dtEx4Towers1.Count;
    internal int DtEx4ShockSpreadCasts => dtEx4ShockSpreadCasts;
    internal int DtEx4Towers1Casts => dtEx4Towers1Casts;
    internal bool DtEx4ShockAoeDone => dtEx4ShockAoeDone;
    internal bool DtEx4SpecterActive => dtEx4SpecterPlayers != 0;
    internal int DtEx4SpecterCasts => dtEx4SpecterCasts;
    internal int DtEx4StockBreakCasts => dtEx4StockCasts;
    internal int DtEx4RosebloodDropActiveCount => Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x47C2u && a.Actor.Targetable && !a.Actor.Dead);
    internal int DtEx4SpearpointBaitsCount => dtEx4SpearpointBaits.Count;
    internal int DtEx4Towers2Count => dtEx4Towers2.Count;
    internal int DtEx4SpearpointAoesCount => Casts.Count(c => c.Rule.Component == "SpearpointPushAOE");
    internal int DtEx4ThunderIICasts => dtEx4ThunderIICasts;
    internal int DtEx4ThunderIIISpreadsCount => dtEx4ThunderIIISpreads.Count;
    internal int DtEx4ThunderIIIFinishedSpreads => dtEx4ThunderIIIFinishedSpreads;
    internal int DtEx4ThunderIIIOrderCasts => dtEx4ThunderIIIOrderCasts;
    internal int DtEx4ThunderSlashCasts => dtEx4ThunderSlashCasts;
    internal int DtEx4ThunderIVCasts => dtEx4ThunderIVCasts;
    internal int DtEx4DonutTowersCount => dtEx4DonutTowers.Count;
    internal int DtEx4EmblazonTowersCount => dtEx4EmblazonTowers.Count;
    internal int DtEx4EmblazonCasts => dtEx4EmblazonCasts;
    internal int DtEx4DonutTowersCasts => dtEx4DonutTowersCasts;
    internal int DtEx4BanishIIStacksCount => dtEx4BanishIIStacks.Count;
    internal void DtEx4SetEmblazonMechanic(bool? mechanic) => dtEx4EmblazonMechanic = mechanic;
    internal void DtEx4ClearEmblazonTowers() => dtEx4EmblazonTowers.Clear();
    internal ulong DtEx4EmblazonAllowed => dtEx4EmblazonAllowed;
    internal bool DtEx4VineAssigned => dtEx4VineAssigned;
    internal int DtEx4VineCasts => dtEx4VineCasts;
    internal int DtEx4BanishIIIBaitCount => dtEx4BanishIIIBaits.Count;
    internal int DtEx4BanishIIICasts => dtEx4BanishIIICasts;
    internal int DtEx4PowerBreakCasts => dtEx4PowerBreakCasts;
    internal int DtEx4EscelonsCasts => dtEx4EscelonsCasts;
    internal int DtEx4ValorousRectCasts => dtEx4ValorousRectCasts;
    internal int DtEx4HolyHazardCasts => dtEx4HolyHazardCasts;
}
