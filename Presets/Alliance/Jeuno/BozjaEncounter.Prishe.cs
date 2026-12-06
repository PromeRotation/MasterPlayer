using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsPrishe => Definition == PrisheCatalog.Definition;
    internal bool HasPrisheDrawing => IsPrishe && !Completed && Primary != null;

    private static readonly Vector3 PrisheDefaultCenter = new(800f, 0f, 400f);
    internal static readonly IGeometryShape PrisheDefaultArena = new RectangleGeometry(PrisheDefaultCenter, 0f, 70f, 70f);

    private static readonly Vector2[][] PrisheMiddle00020001Shapes =
    [
        JeunoClipperHelper.SquareContour(new(795f, 0f, 405f), 10f),
        JeunoClipperHelper.SquareContour(new(805f, 0f, 395f), 10f),
    ];
    private static readonly Vector2[][] PrisheMiddle02000100Shapes =
    [
        JeunoClipperHelper.SquareContour(new(795f, 0f, 395f), 10f),
        JeunoClipperHelper.SquareContour(new(805f, 0f, 405f), 10f),
    ];

    private static readonly Vector2[][] PrisheDiff00020001 =
    [
        .. PrisheMiddle00020001Shapes,
        JeunoClipperHelper.RectContour(new(810f, 0f, 430f), 15f, 5f),
        JeunoClipperHelper.RectContour(new(830f, 0f, 420f), 5f, 15f),
        JeunoClipperHelper.RectContour(new(790f, 0f, 370f), 15f, 5f),
        JeunoClipperHelper.RectContour(new(770f, 0f, 380f), 5f, 15f),
    ];
    private static readonly Vector2[][] PrisheDiff02000100 =
    [
        .. PrisheMiddle02000100Shapes,
        JeunoClipperHelper.RectContour(new(820f, 0f, 370f), 15f, 5f),
        JeunoClipperHelper.RectContour(new(830f, 0f, 390f), 5f, 15f),
        JeunoClipperHelper.RectContour(new(780f, 0f, 430f), 15f, 5f),
        JeunoClipperHelper.RectContour(new(770f, 0f, 410f), 5f, 15f),
    ];

    private static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena, ClipperPolygon Offset) PrisheArena00020001Data = BuildPrisheArenaData(PrisheDiff00020001);
    private static readonly ClipperPolygon PrisheArena00020001Poly = PrisheArena00020001Data.Poly;
    private static readonly Vector3 PrisheArena00020001Center = PrisheArena00020001Data.Center;
    private static readonly float PrisheArena00020001Radius = PrisheArena00020001Data.Radius;
    private static readonly IGeometryShape PrisheArena00020001 = PrisheArena00020001Data.Arena;
    private static readonly ClipperPolygon PrisheArena00020001Offset = PrisheArena00020001Data.Offset;

    private static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena, ClipperPolygon Offset) PrisheArena02000100Data = BuildPrisheArenaData(PrisheDiff02000100);
    private static readonly ClipperPolygon PrisheArena02000100Poly = PrisheArena02000100Data.Poly;
    private static readonly Vector3 PrisheArena02000100Center = PrisheArena02000100Data.Center;
    private static readonly float PrisheArena02000100Radius = PrisheArena02000100Data.Radius;
    private static readonly IGeometryShape PrisheArena02000100 = PrisheArena02000100Data.Arena;
    private static readonly ClipperPolygon PrisheArena02000100Offset = PrisheArena02000100Data.Offset;

    private static readonly GeometryTemplate PrisheArenaChange00020001Shape = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter, [JeunoClipperHelper.SquareContour(PrisheDefaultCenter, 35f)], PrisheDiff00020001),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheArenaChange02000100Shape = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter, [JeunoClipperHelper.SquareContour(PrisheDefaultCenter, 35f)], PrisheDiff02000100),
        PrisheDefaultCenter);

    private static readonly ClipperPolygon PrisheMiddle00020001Poly = JeunoClipperHelper.BuildRelative(PrisheDefaultCenter, PrisheMiddle00020001Shapes);
    private static readonly ClipperPolygon PrisheMiddle02000100Poly = JeunoClipperHelper.BuildRelative(PrisheDefaultCenter, PrisheMiddle02000100Shapes);
    private static readonly GeometryTemplate PrisheMiddle00020001Draw = new SanDoriaClipperPolygonTemplate(PrisheMiddle00020001Poly, PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheMiddle02000100Draw = new SanDoriaClipperPolygonTemplate(PrisheMiddle02000100Poly, PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheMiddle00020001Nav = new JeunoInvertedPolygonTemplate(PrisheMiddle00020001Poly, PrisheDefaultCenter, 22f);
    private static readonly GeometryTemplate PrisheMiddle02000100Nav = new JeunoInvertedPolygonTemplate(PrisheMiddle02000100Poly, PrisheDefaultCenter, 22f);

    private static readonly GeometryTemplate PrisheUppercutHint0002Kb25 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.DonutSegmentVContour(PrisheDefaultCenter, 4f, 10f, -144f, 44f, 8),
             JeunoClipperHelper.DonutSegmentVContour(PrisheDefaultCenter, 4f, 10f, 36f, 44f, 8)],
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 10f, -135f, 12.5f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 10f, 45f, 12.5f, 8)]),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheUppercutHint0200Kb25 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.DonutSegmentVContour(PrisheDefaultCenter, 4f, 10f, 126f, 44f, 8),
             JeunoClipperHelper.DonutSegmentVContour(PrisheDefaultCenter, 4f, 10f, -54f, 44f, 8)],
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 10f, 135f, 12.5f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 10f, -45f, 12.5f, 8)]),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheUppercutHint0002Kb38 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, -135f, 12.5f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, 45f, 12.5f, 8)]),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheUppercutHint0200Kb38 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, 135f, 12.5f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, -45f, 12.5f, 8)]),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheUppercutHint0002Kb12 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, 135f, 59f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, -45f, 59f, 8)]),
        PrisheDefaultCenter);
    private static readonly GeometryTemplate PrisheUppercutHint0200Kb12 = new SanDoriaClipperPolygonTemplate(
        JeunoClipperHelper.BuildRelative(PrisheDefaultCenter,
            [JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, -135f, 59f, 8),
             JeunoClipperHelper.ConeVContour(PrisheDefaultCenter, 5f, 45f, 59f, 8)]),
        PrisheDefaultCenter);

    private static readonly GeometryTemplate PrisheExplosionCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate PrisheBanishCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate[] PrisheKnuckleShapes =
    [
        new CircleTemplate(9f),
        new CircleTemplate(18f),
        new CircleTemplate(27f),
        new DonutTemplate(9f, 60f),
        new DonutTemplate(18f, 60f),
        new DonutTemplate(27f, 60f),
    ];

    private static readonly Vector3[] PrisheStormPositions =
    [
        new(815f, 0f, 415f),
        new(800f, 0f, 385f),
        new(785f, 0f, 400f),
        new(785f, 0f, 385f),
        new(815f, 0f, 400f),
        new(800f, 0f, 415f),
    ];
    private static readonly Vector3[] PrisheStormDirs =
    [
        PrisheDir(4f, -0.003f),
        PrisheDir(4f, 119.997f),
        PrisheDir(4f, -120.003f),
        PrisheDir(4f, 180f),
        PrisheDir(4f, -60.005f),
        PrisheDir(4f, 60f),
        PrisheDir(4f, 89.999f),
        PrisheDir(4f, -150.001f),
        PrisheDir(4f, -30.001f),
        PrisheDir(4f, -90.004f),
        PrisheDir(4f, 29.996f),
        PrisheDir(4f, 149.996f),
    ];
    private static readonly Dictionary<byte, (int Pos, int[] Dirs, int[] Nums)> PrisheStormConfigs = new()
    {
        { 0x0A, (0, [0, 1, 2], [5, 5, 14]) },
        { 0x34, (0, [0, 1, 2], [5, 5, 14]) },
        { 0x0D, (0, [3, 5, 4], [13, 5, 9]) },
        { 0x05, (3, [0, 1, 2], [13, 9, 5]) },
        { 0x02, (3, [3, 5, 4], [5, 14, 5]) },
        { 0x32, (3, [3, 5, 4], [5, 14, 5]) },
        { 0x0B, (1, [3, 4, 5], [5, 10, 10]) },
        { 0x35, (1, [3, 4, 5], [5, 10, 10]) },
        { 0x08, (1, [0, 2, 1], [13, 9, 9]) },
        { 0x09, (2, [9, 11, 10], [5, 10, 10]) },
        { 0x0C, (2, [6, 7, 8], [13, 9, 9]) },
        { 0x03, (4, [6, 7, 8], [5, 10, 10]) },
        { 0x06, (4, [9, 11, 10], [13, 9, 9]) },
        { 0x07, (5, [0, 1, 2], [5, 10, 10]) },
        { 0x33, (5, [0, 1, 2], [5, 10, 10]) },
        { 0x04, (5, [3, 5, 4], [13, 9, 9]) },
    };

    private int prisheArenaMode;
    private float prisheSampleRadius = 35f;
    private BozjaCast? prisheArenaAoe;
    private (GeometryTemplate DrawShape, GeometryTemplate NavShape, DateTime Activation, long Generation)? prisheThornsHint;
    private readonly List<BozjaExaflare> prisheStormLines = [];
    private readonly List<BozjaAoe> prisheStormPublished = [];
    private int prisheStormVersion, prisheStormLastVersion, prisheStormLastCount;
    private readonly List<(Vector3 Origin, DateTime Activation, long Generation)> prisheExplosions = [];
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation, long Generation)> prisheKnuckles = [];
    private (BozjaActor Source, Vector3 Origin, Vector3 NavOrigin, DateTime Activation, long Generation)? prisheTower;
    private (float Distance, DateTime Activation, ClipperPolygon? OffsetPoly, Vector3 OffsetCenter)? prisheKb;
    private (GeometryTemplate Shape, DateTime Activation, long Generation)? prisheUppercutHint;
    private (BozjaActor Source, BozjaActor? Target, DateTime Activation)? prisheDropkick;

    private static Vector3 PrisheDir(float dist, float deg)
    {
        var rad = deg * (MathF.PI / 180f);
        var (s, c) = ((float, float))Math.SinCos(rad);
        return new(dist * s, 0f, dist * c);
    }

    private static (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena, ClipperPolygon Offset) BuildPrisheArenaData(Vector2[][] differences)
    {
        var poly = ClipperPolygon.Difference(differences, [], out var center, out _, out _, out var radius);
        return (poly, center, radius, poly.ToArenaGeometry(center), poly.Offset(-1f, JoinType.Miter));
    }

    private BozjaRule PrisheRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private void UpdatePrishe()
    {
        if (!IsPrishe)
            return;
        if (prisheStormLastCount != prisheStormLines.Count || prisheStormLastVersion != prisheStormVersion)
        {
            prisheStormLastCount = prisheStormLines.Count;
            prisheStormLastVersion = prisheStormVersion;
            prisheStormPublished.Clear();
            BozjaExaflarePublication.Publish(prisheStormLines, Now, prisheStormPublished, ref serial);
        }
    }

    private static float PrisheExtraCastTime(uint actionId) => actionId switch
    {
        40936 or 40937 or 40938 or 40962 or 40948 => 1f,
        40945 => 1.5f,
        40950 or 40951 or 40952 => 1.6f,
        40956 => 0.5f,
        _ => 0f,
    };

    private void ClearPrishe()
    {
        prisheArenaMode = 0;
        prisheSampleRadius = 35f;
        if (IsPrishe)
        {
            Arena = PrisheDefaultArena;
            Center = PrisheDefaultCenter;
        }
        prisheArenaAoe = null;
        prisheThornsHint = null;
        prisheStormLines.Clear();
        prisheStormPublished.Clear();
        prisheStormVersion = prisheStormLastVersion = prisheStormLastCount = 0;
        prisheExplosions.Clear();
        prisheKnuckles.Clear();
        prisheTower = null;
        prisheKb = null;
        prisheUppercutHint = null;
        prisheDropkick = null;
    }

    private void PrisheMap(byte index, uint state)
    {
        if (!IsPrishe || !Active)
            return;
        if (index == 0x01)
        {
            switch (state)
            {
                case 0x00020001u:
                {
                    var act = Now.AddSeconds(5d);
                    prisheArenaAoe = new(++serial, PrisheRule("ArenaChanges"), Primary!, PrisheDefaultCenter, 0f, act)
                    {
                        ShapeOverride = PrisheArenaChange00020001Shape,
                    };
                    prisheThornsHint = (PrisheMiddle00020001Draw, PrisheMiddle00020001Nav, act, ++serial);
                    break;
                }
                case 0x02000100u:
                {
                    var act = Now.AddSeconds(5d);
                    prisheArenaAoe = new(++serial, PrisheRule("ArenaChanges"), Primary!, PrisheDefaultCenter, 0f, act)
                    {
                        ShapeOverride = PrisheArenaChange02000100Shape,
                    };
                    prisheThornsHint = (PrisheMiddle02000100Draw, PrisheMiddle02000100Nav, act, ++serial);
                    break;
                }
                case 0x00200010u:
                    prisheArenaMode = 1;
                    Arena = PrisheArena00020001;
                    Center = PrisheArena00020001Center;
                    prisheSampleRadius = PrisheArena00020001Radius;
                    prisheArenaAoe = null;
                    prisheThornsHint = null;
                    break;
                case 0x08000400u:
                    prisheArenaMode = 2;
                    Arena = PrisheArena02000100;
                    Center = PrisheArena02000100Center;
                    prisheSampleRadius = PrisheArena02000100Radius;
                    prisheArenaAoe = null;
                    prisheThornsHint = null;
                    break;
                case 0x00080004u or 0x00800004u:
                    prisheArenaMode = 0;
                    Arena = PrisheDefaultArena;
                    Center = PrisheDefaultCenter;
                    prisheSampleRadius = 35f;
                    break;
            }
            return;
        }
        if (state == 0x00020001u && PrisheStormConfigs.TryGetValue(index, out var cfg))
        {
            var act1 = Now.AddSeconds(9.1d);
            var act2 = Now.AddSeconds(9.8d);
            var rule = PrisheRule("BanishStorm");
            for (var i = 0; i < 3; ++i)
            {
                var adv = PrisheStormDirs[cfg.Dirs[i]];
                var start = PrisheStormPositions[cfg.Pos] + (i > 0 ? adv : default);
                var cast = new BozjaCast(++serial, rule, Primary!, start, 0f, i == 0 ? act1 : act2)
                {
                    ShapeOverride = PrisheBanishCircle,
                };
                prisheStormLines.Add(new(cast, adv, cfg.Nums[i], cfg.Nums[i], 0.7d));
            }
        }
    }

    private void PrisheAnimation(ulong source, uint state)
    {
        if (!IsPrishe || !Active || prisheTower is not { } tower || state != 0x00100020u)
            return;
        if (Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EBCC9 } actor)
            prisheTower = tower with { Origin = actor.Actor.Position with { Y = 0 } };
    }

    private void PrisheStatus(BozjaActor _, ReplayStatus status, bool gain)
    {
        if (!IsPrishe || !Active || gain || status.Id != 3517u)
            return;
        prisheKb = null;
        prisheUppercutHint = null;
    }

    private void PrisheEffect(BozjaActor? caster, uint action)
    {
        if (!IsPrishe || !Active)
            return;
        if (action == 40947u)
            PrisheStormEffect(caster);
        else if (action == 40960u)
            prisheTower = null;
    }

    private void PrisheStormEffect(BozjaActor? caster)
    {
        if (!IsPrishe || !Active || caster == null)
            return;
        var pos = caster.Actor.Position with { Y = 0 };
        for (var i = 0; i < prisheStormLines.Count; ++i)
        {
            var line = prisheStormLines[i];
            if (MathF.Abs(line.Cast.Origin.X - pos.X) <= 1f && MathF.Abs(line.Cast.Origin.Z - pos.Z) <= 1f)
            {
                var nextLeft = line.Left - 1;
                if (nextLeft <= 0)
                    prisheStormLines.RemoveAt(i);
                else
                {
                    line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                    line.Left = nextLeft;
                    ++prisheStormVersion;
                }
                return;
            }
        }
    }

    private bool StartPrishe(BozjaActor actor, BozjaRule rule)
    {
        if (!IsPrishe || actor.Cast == null)
            return false;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "Explosion" when aid == 40955u:
                prisheExplosions.Add((actor.Cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            case "KnuckleSandwich":
            {
                GeometryTemplate? shape = aid switch
                {
                    40939u => PrisheKnuckleShapes[0],
                    40940u => PrisheKnuckleShapes[1],
                    40941u => PrisheKnuckleShapes[2],
                    40942u => PrisheKnuckleShapes[3],
                    40943u => PrisheKnuckleShapes[4],
                    40944u => PrisheKnuckleShapes[5],
                    _ => null,
                };
                if (shape != null)
                {
                    prisheKnuckles.Add((shape, actor.Cast.Location with { Y = 0 }, Activation(actor), ++serial));
                    prisheKnuckles.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                return true;
            }
            case "AsuranFists" when aid == 40956u:
            {
                var loc = actor.Cast.Location with { Y = 0 };
                prisheTower = (actor, loc, loc, Activation(actor, 0.5d), ++serial);
                return true;
            }
            case "AuroralUppercut":
            {
                var dist = aid switch { 40950u => 12f, 40951u => 25f, 40952u => 38f, _ => 0f };
                if (dist != 0f)
                {
                    var (poly, center) = prisheArenaMode switch
                    {
                        1 => (PrisheArena00020001Offset, PrisheArena00020001Center),
                        2 => (PrisheArena02000100Offset, PrisheArena02000100Center),
                        _ => (null, PrisheDefaultCenter),
                    };
                    prisheKb = (dist, Activation(actor, 1.6d), poly, center);
                }
                return true;
            }
            case "AuroralUppercutHint":
            {
                var dist = aid switch { 40950u => 12f, 40951u => 25f, 40952u => 38f, _ => 0f };
                GeometryTemplate? shape = (dist, prisheArenaMode) switch
                {
                    (12f, 1) => PrisheUppercutHint0002Kb12,
                    (12f, 2) => PrisheUppercutHint0200Kb12,
                    (25f, 1) => PrisheUppercutHint0002Kb25,
                    (25f, 2) => PrisheUppercutHint0200Kb25,
                    (38f, 1) => PrisheUppercutHint0002Kb38,
                    (38f, 2) => PrisheUppercutHint0200Kb38,
                    _ => null,
                };
                if (shape != null)
                    prisheUppercutHint = (shape, Activation(actor, 1.6d), ++serial);
                return true;
            }
            case "NullifyingDropkick" when aid == 40957u:
                prisheDropkick = (actor, Actors.GetValueOrDefault(actor.Cast.TargetId), Activation(actor));
                return true;
        }
        return false;
    }

    private bool FinishPrishe(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsPrishe)
            return false;
        switch (rule.Component)
        {
            case "Explosion" when spell.ActionId == 40955u:
                if (prisheExplosions.Count != 0)
                    prisheExplosions.RemoveAt(0);
                return true;
            case "KnuckleSandwich":
                if (prisheKnuckles.Count != 0)
                    prisheKnuckles.RemoveAt(0);
                return true;
            case "NullifyingDropkick":
                if (prisheDropkick is { } dk && ReferenceEquals(dk.Source, actor))
                    prisheDropkick = null;
                return true;
            case "AsuranFists":
            case "AuroralUppercut":
            case "AuroralUppercutHint":
                return true;
        }
        return false;
    }

    private IEnumerable<BozjaAoe> PrisheVisible(BozjaRule rule)
    {
        if (!IsPrishe)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when prisheArenaAoe != null:
                yield return new(prisheArenaAoe, false);
                break;
            case "CrystallineThornsHint" when prisheThornsHint is { } thorns:
                yield return new(new(thorns.Generation, rule, Primary!, PrisheDefaultCenter, 0f, thorns.Activation)
                {
                    ShapeOverride = thorns.DrawShape,
                }, false, SafeColor: true);
                break;
            case "BanishStorm" when prisheStormPublished.Count != 0:
            {
                foreach (var item in prisheStormPublished)
                    yield return item;
                break;
            }
            case "Explosion" when prisheExplosions.Count != 0:
            {
                var act0 = prisheExplosions[0].Activation;
                var compareFl = (prisheExplosions[^1].Activation - act0).TotalSeconds > 1d;
                foreach (var (origin, act, gen) in prisheExplosions)
                {
                    var risky = (act - act0).TotalSeconds < 1d;
                    yield return new(new(gen, rule, Primary!, origin, 0f, act) { ShapeOverride = PrisheExplosionCircle },
                        Danger: risky && compareFl, Risky: risky);
                }
                break;
            }
            case "KnuckleSandwich" when prisheKnuckles.Count != 0:
            {
                var k0 = prisheKnuckles[0];
                var risky = true;
                if (prisheKnuckles.Count == 2 && prisheKnuckles[1].Shape is DonutTemplate donut)
                    risky = k0.Activation.AddSeconds(-donut.InnerRadius * 0.25d) <= Now;
                yield return new(new(k0.Generation, rule, Primary!, k0.Origin, 0f, k0.Activation) { ShapeOverride = k0.Shape },
                    Danger: false, Risky: risky);
                break;
            }
            case "AuroralUppercutHint" when prisheUppercutHint is { } hint:
                yield return new(new(hint.Generation, rule, Primary!, PrisheDefaultCenter, 0f, hint.Activation)
                {
                    ShapeOverride = hint.Shape,
                }, false, SafeColor: true);
                break;
        }
    }

    internal (BozjaActor Source, BozjaActor? Target, DateTime Activation)? PrisheDropkickInfo()
        => IsPrishe && Active ? prisheDropkick : null;

    internal (BozjaActor Source, Vector3 Origin, DateTime Activation, int NumInside)? PrisheTowerInfo()
    {
        if (!IsPrishe || !Active || prisheTower is not { } tower)
            return null;
        var count = Members().Count(m => DistanceSquared(m.Actor.Position, tower.Origin) <= 36f);
        return (tower.Source, tower.Origin, tower.Activation, count);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> PrisheMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPrishe || rule.Component != "AuroralUppercut" || prisheKb is not { } kb)
            yield break;
        var pos = viewer.Actor.Position;
        var dx = pos.X - PrisheDefaultCenter.X;
        var dz = pos.Z - PrisheDefaultCenter.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len <= 0f)
            yield break;
        var dirX = dx / len;
        var dirZ = dz / len;
        var dist = kb.Distance;
        var poly = prisheArenaMode switch
        {
            1 => PrisheArena00020001Poly,
            2 => PrisheArena02000100Poly,
            _ => null,
        };
        var ray = poly != null
            ? poly.Raycast(pos.X - Center.X, pos.Z - Center.Z, dirX, dirZ)
            : WindurstArenaHelper.IntersectRectBounds(pos - PrisheDefaultCenter, new(dirX, 0f, dirZ), 35f, 35f);
        dist = Math.Min(dist, ray + 0.001f);
        if (dist <= 0f)
            yield break;
        yield return (pos, pos + dist * new Vector3(dirX, 0f, dirZ));
    }

    private IEnumerable<BozjaHint> PrisheHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPrishe)
            yield break;
        switch (rule.Component)
        {
            case "CrystallineThornsHint" when prisheThornsHint != null:
            {
                var rel = viewer.Actor.Position;
                var inside = (prisheArenaMode, prisheThornsHint.Value.NavShape) switch
                {
                    (_, JeunoInvertedPolygonTemplate p) => p.Polygon.Contains(rel.X - p.Center.X, rel.Z - p.Center.Z),
                    _ => true,
                };
                if (!inside)
                    yield return new("Go into middle to prepare for knockback!");
                break;
            }
            case "AsuranFists" when PrisheTowerInfo() is { } t:
            {
                var inside = DistanceSquared(viewer.Actor.Position, t.Origin) <= 36f;
                if (inside)
                {
                    if (t.NumInside < 24)
                        yield return new("Too few soakers in the tower!");
                    else if (t.NumInside > 24)
                        yield return new("Too many soakers in the tower!");
                    else
                        yield return new("Soak the tower!", false);
                }
                else if (t.NumInside < 24)
                {
                    yield return new("Soak the tower!");
                }
                break;
            }
            case "AuroralUppercut" when prisheKb != null:
                if (PrisheMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "NullifyingDropkick" when prisheDropkick is { Target: { } target }:
            {
                var inAoe = DistanceSquared(viewer.Actor.Position, target.Actor.Position) <= 36f;
                if (ReferenceEquals(target, viewer))
                {
                    var otherTank = Members().Any(m => !ReferenceEquals(m, viewer) && AlthykTank(m)
                        && DistanceSquared(m.Actor.Position, target.Actor.Position) <= 36f);
                    yield return new("Stack with other tanks or press invuln!", !otherTank);
                }
                else if (AlthykTank(viewer))
                {
                    yield return new("Stack with tank!", !inAoe);
                }
                else if (inAoe)
                {
                    yield return new("GTFO from tank!");
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> PrisheNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPrishe)
            yield break;
        switch (rule.Component)
        {
            case "CrystallineThornsHint" when prisheThornsHint is { } thorns:
                yield return new($"prishe/thorns/{thorns.Generation}", rule.Component, thorns.Activation,
                    thorns.NavShape, PrisheDefaultCenter, 0f);
                break;
            case "BanishStorm":
                foreach (var e in PrisheVisible(rule).Where(v => v.Risky))
                    yield return new($"prishe/storm/{e.Cast.Generation}", rule.Component, e.Cast.Activation,
                        e.Cast.Shape, e.Cast.Origin, 0f);
                break;
            case "Explosion":
                foreach (var e in PrisheVisible(rule).Where(v => v.Risky))
                    yield return new($"prishe/explosion/{e.Cast.Generation}", rule.Component, e.Cast.Activation,
                        e.Cast.Shape, e.Cast.Origin, 0f);
                break;
            case "KnuckleSandwich" when prisheKnuckles.Count != 0:
            {
                var k0 = prisheKnuckles[0];
                var risky = true;
                DonutTemplate? secondDonut = null;
                if (prisheKnuckles.Count == 2 && prisheKnuckles[1].Shape is DonutTemplate d)
                {
                    secondDonut = d;
                    risky = k0.Activation.AddSeconds(-d.InnerRadius * 0.25d) <= Now;
                }
                if (risky)
                    yield return new($"prishe/knuckle/{k0.Generation}", rule.Component, k0.Activation, k0.Shape, k0.Origin, 0f);
                if (secondDonut != null)
                    yield return new($"prishe/knuckle-edge/{k0.Generation}", rule.Component, k0.Activation,
                        new SanDoriaInvertedCircleTemplate(k0.Origin, secondDonut.InnerRadius + 2f), k0.Origin, 0f);
                break;
            }
            case "AsuranFists" when prisheTower is { } t:
                yield return new($"prishe/tower/{t.Generation}", rule.Component, t.Activation,
                    new SanDoriaInvertedCircleTemplate(t.NavOrigin, 6f), t.NavOrigin, 0f);
                break;
            case "AuroralUppercut" when prisheKb is { } kb && kb.OffsetPoly != null:
                yield return new("prishe/uppercut", rule.Component, kb.Activation,
                    new SanDoriaPolygonKnockbackTemplate(kb.OffsetCenter, PrisheDefaultCenter, kb.Distance, kb.OffsetPoly, prisheSampleRadius),
                    PrisheDefaultCenter, 0f);
                break;
            case "NullifyingDropkick" when prisheDropkick is { Target: { } target }:
            {
                var targetPos = target.Actor.Position with { Y = 0 };
                if (!ReferenceEquals(target, viewer))
                {
                    GeometryTemplate shape = AlthykTank(viewer)
                        ? new SanDoriaInvertedCircleTemplate(targetPos, 6f)
                        : PrisheBanishCircle;
                    yield return new("prishe/dropkick", rule.Component, prisheDropkick.Value.Activation, shape, targetPos, 0f);
                }
                else
                {
                    var idx = 0;
                    foreach (var m in Members())
                        if (!AlthykTank(m) && !ReferenceEquals(m, target))
                            yield return new($"prishe/dropkick/avoid/{idx++}", rule.Component,
                                prisheDropkick.Value.Activation, PrisheBanishCircle, m.Actor.Position with { Y = 0 }, 0f);
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> PrisheDamage(BozjaRule rule)
    {
        if (!IsPrishe)
            yield break;
        switch (rule.Component)
        {
            case "AsuranFists" when prisheTower is { } t:
                yield return new(PartyMask(a => DistanceSquared(a.Actor.Position, t.Origin) <= 36f), t.Activation, "Raidwide");
                break;
            case "NullifyingDropkick" when prisheDropkick is { } dk:
            {
                var mask = PartyMask(AlthykTank);
                if (mask != 0)
                    yield return new(mask, dk.Activation, "Tankbuster");
                break;
            }
        }
    }
}
