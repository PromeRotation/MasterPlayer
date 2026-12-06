using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFaithboundKirin => Definition == FaithboundKirinCatalog.Definition;
    internal bool HasKirinDrawing => IsFaithboundKirin && !Completed && Primary != null;

    private static readonly Vector3 KirinDefaultCenter = new(-850f, 0f, 780f);
    private static readonly Vector3 KirinRectCenter = new(-850f, 0f, 785f);
    private static readonly ClipperPolygon KirinDefaultPoly = BuildKirinDefaultPoly();
    internal static readonly IGeometryShape KirinDefaultArena = KirinDefaultPoly.ToArenaGeometry(KirinDefaultCenter);
    private static readonly (IGeometryShape Shape, Vector3 Center, float Radius) KirinByakkoData = BuildKirinByakkoData();
    private static readonly IGeometryShape KirinRectArena = new RectangleGeometry(KirinRectCenter, 0f, 25f, 30f);
    private static readonly IGeometryShape KirinSuzakuArena = new RectangleGeometry(KirinDefaultCenter, 0f, 40f, 40f);
    private static readonly GeometryTemplate KirinRectArenaAoeShape = new SanDoriaClipperPolygonTemplate(
        BuildKirinRectArenaPoly(), KirinDefaultCenter);

    private static readonly GeometryTemplate KirinMoontideCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate KirinMidwinterCircle = new CircleTemplate(12f);
    private static readonly GeometryTemplate KirinNorthernDonut = new DonutTemplate(12f, 60f);
    private static readonly GeometryTemplate KirinEastwindRect = RayRectangleTemplate.Symmetric(18f, 60f);
    private static readonly GeometryTemplate KirinEastwindCone = new FanTemplate(60f, 90f * (MathF.PI / 180f));
    private static readonly GeometryTemplate KirinSyncRectNarrow = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly GeometryTemplate KirinSyncRectWide = RayRectangleTemplate.Symmetric(32f, 60f);
    private static readonly GeometryTemplate KirinWringerCircle = new CircleTemplate(14f);
    private static readonly GeometryTemplate KirinWringerDonut = new DonutTemplate(14f, 30f);
    private static readonly GeometryTemplate KirinStrikingSmall = new CircleTemplate(10f);
    private static readonly GeometryTemplate KirinStrikingBig = new CircleTemplate(30f);
    private static readonly Vector3[] KirinTowerPositions =
    [
        new(-858f, 0f, 781f),
        new(-858f, 0f, 789f),
        new(-842f, 0f, 781f),
        new(-842f, 0f, 789f),
    ];

    private sealed class KirinSyncAoe(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation, long generation)
    {
        internal GeometryTemplate Shape = shape;
        internal Vector3 Origin = origin;
        internal float Rotation = rotation;
        internal DateTime Activation = activation;
        internal long Generation = generation;
        internal bool Danger;
    }

    private float kirinSampleRadius = 29.5f;
    private BozjaCast? kirinArenaAoe;
    private readonly List<BozjaCast> kirinMoontides = [];
    private (Vector3 Origin, DateTime Activation, int Stage, long Generation)? kirinMidwinter;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Generation)> kirinEastwind = [];
    private int kirinEastwindCasts;
    private BozjaActor? kirinLeftArm;
    private BozjaActor? kirinRightArm;
    private readonly List<KirinSyncAoe> kirinSyncAoes = [];
    private int kirinSyncVisibleCount;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation, long Generation)> kirinWringer = [];
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation, long Generation)> kirinStriking = [];
    private readonly List<(int Slot, DateTime Activation, ulong TargetId)> kirinBuryTargets = [];
    private DateTime kirinShockwaveActivation;
    private int kirinShockwaveCasts;
    private ulong kirinDeadlyForbiddenMask;

    private static Vector2[] KirinCircleRelContour(float radius, int edges)
    {
        var inc = (2f * MathF.PI) / edges;
        var verts = new Vector2[edges];
        for (var i = 0; i < edges; ++i)
        {
            var (sin, cos) = ((float, float))Math.SinCos(i * inc);
            verts[i] = new(radius * sin, radius * cos);
        }
        return verts;
    }

    private static Vector2[] KirinRotatedRelRect(Vector3 boxCenter, Vector3 origin, float halfWidth, float halfHeight, float rotRad = 0f)
    {
        var (dirX, dirZ) = rotRad != 0f ? ((float, float))Math.SinCos(rotRad) : (0f, 1f);
        var dxx = dirZ * halfWidth;
        var dxz = -dirX * halfWidth;
        var dzx = dirX * halfHeight;
        var dzz = dirZ * halfHeight;
        var offX = boxCenter.X - origin.X;
        var offZ = boxCenter.Z - origin.Z;
        return
        [
            new(dxx - dzx + offX, dxz - dzz + offZ),
            new(-dxx - dzx + offX, -dxz - dzz + offZ),
            new(-dxx + dzx + offX, -dxz + dzz + offZ),
            new(dxx + dzx + offX, dxz + dzz + offZ),
        ];
    }

    private static ClipperPolygon BuildKirinClipRaw(IEnumerable<Vector2[]> unions, IEnumerable<Vector2[]> differences, float offset = 0f)
    {
        var unionPaths = new Paths64();
        foreach (var u in unions)
            unionPaths.AddRange(ClipperPolygon.Simplify([u]));
        var diffPaths = new Paths64();
        foreach (var d in differences)
            diffPaths.AddRange(ClipperPolygon.Simplify([d]));
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject(unionPaths);
        if (diffPaths.Count > 0)
            clipper.AddClip(diffPaths);
        var tree = new PolyTree64();
        clipper.Execute(ClipType.Difference, FillRule.NonZero, tree);
        var raw = Collect(tree);
        if (offset != 0f)
            return raw.Offset(offset, JoinType.Round);
        return raw;

        static ClipperPolygon Collect(PolyTree64 root)
        {
            var parts = new List<ClipperPolygon.Part>();
            Walk(root, parts);
            return new([.. parts]);

            static void Walk(PolyPath64 parent, List<ClipperPolygon.Part> parts)
            {
                for (var i = 0; i < parent.Count; ++i)
                {
                    var ext = parent[i];
                    if (ext.Polygon == null || ext.Polygon.Count == 0)
                        continue;
                    var extPts = new Vector2[ext.Polygon.Count];
                    for (var j = 0; j < ext.Polygon.Count; ++j)
                        extPts[j] = new(ext.Polygon[j].X * ClipperPolygon.InvScale, ext.Polygon[j].Y * ClipperPolygon.InvScale);
                    var holes = new List<Vector2[]>();
                    for (var j = 0; j < ext.Count; ++j)
                    {
                        var inner = ext[j];
                        if (inner.Polygon == null || inner.Polygon.Count == 0)
                            continue;
                        var holePts = new Vector2[inner.Polygon.Count];
                        for (var k = 0; k < inner.Polygon.Count; ++k)
                            holePts[k] = new(inner.Polygon[k].X * ClipperPolygon.InvScale, inner.Polygon[k].Y * ClipperPolygon.InvScale);
                        holes.Add(holePts);
                        Walk(inner, parts);
                    }
                    parts.Add(new(extPts, [.. holes]));
                }
            }
        }
    }

    private static ClipperPolygon BuildKirinDefaultPoly()
        => BuildKirinClipRaw([KirinCircleRelContour(29.5f, 60)], []);

    private static (IGeometryShape Shape, Vector3 Center, float Radius) BuildKirinByakkoData()
    {
        var rects = new Vector2[][]
        {
            KirinRotatedRelRect(new(-850f, 0f, 752.5f), KirinDefaultCenter, 5f, 2.5f),
            KirinRotatedRelRect(new(-830.55426f, 0f, 760.55426f), KirinDefaultCenter, 5f, 2.5f, -45f * MathConstants.DegToRad),
            KirinRotatedRelRect(new(-822.5f, 0f, 780f), KirinDefaultCenter, 5f, 2.5f, -89.98f * MathConstants.DegToRad),
            KirinRotatedRelRect(new(-830.55426f, 0f, 799.44574f), KirinDefaultCenter, 2.5f, 5f, -45f * MathConstants.DegToRad),
            KirinRotatedRelRect(new(-850f, 0f, 807.5f), KirinDefaultCenter, 5f, 2.5f),
            KirinRotatedRelRect(new(-869.44574f, 0f, 799.44574f), KirinDefaultCenter, 2.5f, 5f, 45f * MathConstants.DegToRad),
            KirinRotatedRelRect(new(-877.5f, 0f, 780f), KirinDefaultCenter, 5f, 2.5f, 89.98f * MathConstants.DegToRad),
            KirinRotatedRelRect(new(-869.44574f, 0f, 760.55426f), KirinDefaultCenter, 5f, 2.5f, 45f * MathConstants.DegToRad),
        };
        var poly = BuildKirinClipRaw([KirinCircleRelContour(30f, 60)], rects, -0.5f);
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (var i = 0; i < poly.Parts.Length; ++i)
        {
            var ext = poly.Parts[i].Exterior;
            for (var j = 0; j < ext.Length; ++j)
            {
                var vx = KirinDefaultCenter.X + ext[j].X;
                var vz = KirinDefaultCenter.Z + ext[j].Y;
                if (vx < minX) minX = vx;
                if (vx > maxX) maxX = vx;
                if (vz < minZ) minZ = vz;
                if (vz > maxZ) maxZ = vz;
            }
        }
        var cx = (minX + maxX) * .5f;
        var cz = (minZ + maxZ) * .5f;
        var center = new Vector3(cx, 0f, cz);
        var radius = MathF.Max(MathF.Max(MathF.Abs(maxX - cx), MathF.Abs(minX - cx)),
            MathF.Max(MathF.Abs(maxZ - cz), MathF.Abs(minZ - cz)));
        var shift = new Vector2(cx - KirinDefaultCenter.X, cz - KirinDefaultCenter.Z);
        if (shift != Vector2.Zero)
        {
            var parts = new ClipperPolygon.Part[poly.Parts.Length];
            for (var i = 0; i < poly.Parts.Length; ++i)
            {
                var p = poly.Parts[i];
                parts[i] = new(p.Exterior.Select(v => v - shift).ToArray(),
                    p.Holes.Select(h => h.Select(v => v - shift).ToArray()).ToArray());
            }
            poly = new(parts);
        }
        return (poly.ToArenaGeometry(center), center, radius);
    }

    private static ClipperPolygon BuildKirinRectArenaPoly()
        => BuildKirinClipRaw(
            [KirinRotatedRelRect(KirinDefaultCenter, KirinDefaultCenter, 29.5f, 29.5f)],
            [KirinRotatedRelRect(KirinRectCenter, KirinDefaultCenter, 12.5f, 15f)]);

    private BozjaRule KirinRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float KirinExtraCastTime(uint actionId) => actionId switch
    {
        44437 or 44453 or 44448 => .6f,
        44426 => 3.5f,
        44423 => 1f,
        _ => 0f,
    };

    private static float KirinRoundAngle(float rad, float roundToDeg)
    {
        var snap = roundToDeg * (MathF.PI / 180f);
        return MathF.Round(rad / snap) * snap;
    }

    private void ClearFaithboundKirin()
    {
        kirinSampleRadius = 29.5f;
        if (IsFaithboundKirin)
        {
            Arena = KirinDefaultArena;
            Center = KirinDefaultCenter;
        }
        kirinArenaAoe = null;
        kirinMoontides.Clear();
        kirinMidwinter = null;
        kirinEastwind.Clear();
        kirinEastwindCasts = 0;
        kirinLeftArm = null;
        kirinRightArm = null;
        kirinSyncAoes.Clear();
        kirinSyncVisibleCount = 0;
        kirinWringer.Clear();
        kirinStriking.Clear();
        kirinBuryTargets.Clear();
        kirinShockwaveActivation = default;
        kirinShockwaveCasts = 0;
        kirinDeadlyForbiddenMask = 0;
    }

    private void KirinActorCreated(BozjaActor actor)
    {
        if (!IsFaithboundKirin)
            return;
        if (actor.Actor.Oid == 0x4942)
            kirinLeftArm = actor;
        else if (actor.Actor.Oid == 0x4941)
            kirinRightArm = actor;
    }

    private void KirinMap(byte index, uint state)
    {
        if (!IsFaithboundKirin || !Active || Primary == null)
            return;
        switch (index)
        {
            case 0x3E:
                if (state == 0x00020001u)
                {
                    Arena = KirinByakkoData.Shape;
                    Center = KirinByakkoData.Center;
                    kirinSampleRadius = KirinByakkoData.Radius;
                }
                else if (state == 0x00080004u)
                {
                    Arena = KirinDefaultArena;
                    Center = KirinDefaultCenter;
                    kirinSampleRadius = 29.5f;
                }
                break;
            case 0x46:
                switch (state)
                {
                    case 0x00200010u:
                        kirinArenaAoe = new(++serial, KirinRule("ArenaChanges"), Primary, Center, 0f, Now.AddSeconds(11.1d))
                        {
                            ShapeOverride = KirinRectArenaAoeShape,
                        };
                        break;
                    case 0x00020001u:
                        Arena = KirinRectArena;
                        Center = KirinRectCenter;
                        kirinSampleRadius = 15f;
                        kirinArenaAoe = null;
                        kirinShockwaveActivation = Now.AddSeconds(6.6d);
                        break;
                    case 0x00080004u:
                        Arena = KirinDefaultArena;
                        Center = KirinDefaultCenter;
                        kirinSampleRadius = 29.5f;
                        kirinShockwaveActivation = default;
                        break;
                }
                break;
            case 0x4B:
                if (state == 0x00020001u)
                {
                    Arena = KirinSuzakuArena;
                    kirinSampleRadius = 20f;
                }
                else if (state == 0x00080004u)
                {
                    Arena = KirinDefaultArena;
                    kirinSampleRadius = 29.5f;
                }
                break;
            case 0x52 when state == 0x00020001u:
            {
                ulong mask = 0;
                foreach (var p in Party)
                    if (p.Slot is >= 0 and < 64 && Actors.TryGetValue(p.EntityId, out var pa) && !AlthykTank(pa) && pa.Actor.Oid == 0)
                        mask |= 1UL << p.Slot;
                kirinDeadlyForbiddenMask = mask;
                var rule = KirinRule("DeadlyHold");
                var act = Now.AddSeconds(11d);
                for (var i = 0; i < KirinTowerPositions.Length; ++i)
                    Casts.Add(new(++serial, rule, Primary, KirinTowerPositions[i], 0f, act));
                break;
            }
        }
    }

    private void KirinStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsFaithboundKirin || !Active || !gain || status.Id != 4618 || Primary == null)
            return;
        Casts.RemoveAll(c => c.Rule.Component == "DeadlyHold");
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        kirinBuryTargets.Add((slot, Now.AddSeconds(8.5d), actor.Actor.Id));
    }

    private bool KirinCanSoak(BozjaActor actor)
    {
        var slot = ViewerSlot(actor);
        return slot is >= 0 and < 64 ? (kirinDeadlyForbiddenMask & (1UL << slot)) == 0 : AlthykTank(actor) || actor.Actor.Oid != 0;
    }

    private bool StartFaithboundKirin(BozjaActor actor, BozjaRule rule)
    {
        if (!IsFaithboundKirin)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        var castRot = spell.Rotation ?? actor.Actor.Rotation;
        switch (rule.Component)
        {
            case "MoontideFont":
                kirinMoontides.Add(new(++serial, rule, actor, spell.Location, castRot, Activation(actor))
                {
                    ShapeOverride = KirinMoontideCircle,
                });
                return true;
            case "MidwinterMarchNorthernCurrent" when aid == 44337:
                kirinMidwinter = (spell.Location, Activation(actor), 0, ++serial);
                return true;
            case "MidwinterMarchNorthernCurrent":
                return true;
            case "EastwindWheel":
            {
                var offset = aid == 44417 ? 45f * (MathF.PI / 180f) : -45f * (MathF.PI / 180f);
                var rot = KirinRoundAngle(castRot, 45f);
                kirinEastwind.Add((KirinEastwindRect, spell.Location, rot, Activation(actor, 0.8d), ++serial));
                kirinEastwind.Add((KirinEastwindCone, spell.Location, rot + offset, Activation(actor, 2.8d), ++serial));
                return true;
            }
            case "SynchronizedStrikeSmite":
            {
                var shape = aid is 44438 or 44449 or 44464 ? KirinSyncRectNarrow : KirinSyncRectWide;
                if (aid != 44454)
                {
                    if (kirinSyncAoes.Count > 1 && ReferenceEquals(kirinSyncAoes[0].Shape, shape) && ReferenceEquals(kirinSyncAoes[1].Shape, shape))
                        return true;
                    kirinSyncAoes.Add(new(shape, spell.Location, castRot, Activation(actor, aid == 44464 ? 7.1d : 0d), ++serial));
                }
                else
                {
                    if (kirinSyncAoes.Count > 2)
                        return true;
                    AddArm(kirinLeftArm ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4942));
                    AddArm(kirinRightArm ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4941));
                    void AddArm(BozjaActor? arm)
                    {
                        var rot = arm?.Actor.Rotation ?? castRot;
                        var origin = arm == null ? spell.Location
                            : DungeonEncounter.QuantizedDungeonPosition(arm.Actor.Position - 30f * WindurstArenaHelper.Direction(KirinRoundAngle(arm.Actor.Rotation, 1f)));
                        kirinSyncAoes.Add(new(shape, origin, rot, Activation(actor, 5.1d), ++serial));
                    }
                }
                return true;
            }
            case "Wringer":
            {
                var shape = aid == 44439 ? KirinWringerDonut : KirinWringerCircle;
                if (kirinWringer.Count != 0 && ReferenceEquals(kirinWringer[0].Shape, shape))
                    return true;
                var isTelegraph = aid == 44461;
                kirinWringer.Add((shape, spell.Location, Activation(actor, isTelegraph ? 6.5d : 0d), ++serial));
                if (isTelegraph)
                    kirinWringer.Add((KirinWringerDonut, spell.Location, Activation(actor, 11.5d), ++serial));
                return true;
            }
            case "StrikingSmiting":
            {
                if (kirinStriking.Count == 2)
                    return true;
                var isLeftTele = aid == 44463;
                var isRightTele = aid == 44462;
                if (aid is 44436 or 44447 or 44463)
                    AddPair(kirinLeftArm ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4942), isLeftTele ? 7d : 0d);
                else if (aid is 44435 or 44446 or 44462)
                    AddPair(kirinRightArm ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4941), isRightTele ? 7d : 0d);
                void AddPair(BozjaActor? arm, double delayFirst)
                {
                    kirinStriking.Add((KirinStrikingSmall, spell.Location, Activation(actor, delayFirst), ++serial));
                    kirinStriking.Add((KirinStrikingBig, arm == null ? spell.Location : DungeonEncounter.QuantizedDungeonPosition(arm.Actor.Position), Activation(actor, 5.1d), ++serial));
                }
                return true;
            }
        }
        return false;
    }

    private bool FinishFaithboundKirin(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsFaithboundKirin)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "EastwindWheel":
                return true;
            case "MoontideFont":
                var idx = kirinMoontides.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
                if (idx >= 0)
                    kirinMoontides.RemoveAt(idx);
                return true;
            case "MidwinterMarchNorthernCurrent":
                if (kirinMidwinter is { } mw)
                {
                    var order = aid == 44337 ? 0 : aid == 44424 ? 1 : -1;
                    if (order >= 0 && mw.Stage == order && DistanceSquared(mw.Origin, spell.Location) <= 1f)
                    {
                        var next = mw.Stage + 1;
                        kirinMidwinter = next >= 2 ? null : (spell.Location, Now.AddSeconds(5d), next, mw.Generation);
                    }
                }
                return true;
            case "SynchronizedStrikeSmite":
                if (kirinSyncAoes.Count != 0 && aid is 44438 or 44454 or 44443 or 44444 or 44459 or 44460 or 44449)
                    kirinSyncAoes.RemoveAt(0);
                return true;
            case "Wringer":
                if (kirinWringer.Count != 0 && aid is 44439 or 44455 or 44434 or 44450 or 44445)
                    kirinWringer.RemoveAt(0);
                return true;
            case "StrikingSmiting":
                if (kirinStriking.Count != 0 && aid is 44436 or 44452 or 44435 or 44451 or 44442 or 44458 or 44441 or 44457 or 44447 or 44446)
                    kirinStriking.RemoveAt(0);
                return true;
        }
        return false;
    }

    private void KirinEffect(uint action, ulong mainTargetId)
    {
        if (!IsFaithboundKirin || !Active)
            return;
        switch (action)
        {
            case 44418 or 44419:
                if (++kirinEastwindCasts > 3 && kirinEastwind.Count != 0)
                    kirinEastwind.RemoveAt(0);
                if (kirinEastwind.Count == 0)
                    kirinEastwindCasts = 0;
                break;
            case 44479:
                var bi = kirinBuryTargets.FindIndex(t => t.TargetId == mainTargetId);
                if (bi >= 0)
                    kirinBuryTargets.RemoveAt(bi);
                kirinShockwaveActivation = Now.AddSeconds(5.4d);
                break;
            case 44480:
                if (++kirinShockwaveCasts is 2 or 6)
                    kirinShockwaveActivation = Now.AddSeconds(9d);
                else
                    kirinShockwaveActivation = default;
                break;
        }
    }

    private void UpdateFaithboundKirin()
    {
        if (!IsFaithboundKirin)
            return;
        var count = kirinSyncAoes.Count;
        if (count < 3)
            kirinSyncVisibleCount = count;
        else if (kirinSyncAoes[2].Rotation == kirinSyncAoes[0].Rotation)
            kirinSyncVisibleCount = 2;
        else
        {
            kirinSyncAoes[0].Danger = true;
            kirinSyncAoes[1].Danger = true;
            kirinSyncVisibleCount = count;
        }
    }

    private IEnumerable<BozjaAoe> KirinVisible(BozjaRule rule)
    {
        if (!IsFaithboundKirin)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when kirinArenaAoe != null:
                yield return new(kirinArenaAoe, false);
                break;
            case "MoontideFont" when kirinMoontides.Count != 0:
            {
                var deadline = kirinMoontides[0].Activation.AddSeconds(1d);
                for (var i = 0; i < kirinMoontides.Count && kirinMoontides[i].Activation < deadline; ++i)
                    yield return new(kirinMoontides[i], false);
                break;
            }
            case "MidwinterMarchNorthernCurrent" when kirinMidwinter is { } mw:
            {
                var shape = mw.Stage == 0 ? KirinMidwinterCircle : KirinNorthernDonut;
                yield return new(new(mw.Generation, rule, Primary!, mw.Origin, 0f, mw.Activation) { ShapeOverride = shape }, false);
                break;
            }
            case "EastwindWheel":
                foreach (var e in kirinEastwind)
                    yield return new(new(e.Generation, rule, Primary!, e.Origin, e.Rotation, e.Activation) { ShapeOverride = e.Shape }, false);
                break;
            case "SynchronizedStrikeSmite":
                for (var i = 0; i < kirinSyncVisibleCount && i < kirinSyncAoes.Count; ++i)
                {
                    var s = kirinSyncAoes[i];
                    yield return new(new(s.Generation, rule, Primary!, s.Origin, s.Rotation, s.Activation) { ShapeOverride = s.Shape }, s.Danger);
                }
                break;
            case "Wringer" when kirinWringer.Count != 0:
            {
                var w = kirinWringer[0];
                yield return new(new(w.Generation, rule, Primary!, w.Origin, 0f, w.Activation) { ShapeOverride = w.Shape }, false);
                break;
            }
            case "StrikingSmiting":
                foreach (var s in kirinStriking)
                    yield return new(new(s.Generation, rule, Primary!, s.Origin, 0f, s.Activation) { ShapeOverride = s.Shape }, false);
                break;
        }
    }

    private IEnumerable<BozjaZone> KirinNavigation(BozjaRule rule)
    {
        if (!IsFaithboundKirin)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when kirinArenaAoe != null:
                yield return new($"kirin/arena/{kirinArenaAoe.Generation}", rule.Component,
                    kirinArenaAoe.Activation, kirinArenaAoe.Shape, kirinArenaAoe.Origin, 0f);
                break;
            case "MoontideFont" when kirinMoontides.Count != 0:
            {
                var deadline = kirinMoontides[0].Activation.AddSeconds(1d);
                for (var i = 0; i < kirinMoontides.Count && kirinMoontides[i].Activation < deadline; ++i)
                {
                    var m = kirinMoontides[i];
                    yield return new($"kirin/moontide/{m.Generation}", rule.Component, m.Activation, m.Shape, m.Origin, m.Rotation);
                }
                break;
            }
            case "MidwinterMarchNorthernCurrent" when kirinMidwinter is { } mw:
            {
                var shape = mw.Stage == 0 ? KirinMidwinterCircle : KirinNorthernDonut;
                yield return new($"kirin/midwinter/{mw.Generation}", rule.Component, mw.Activation, shape, mw.Origin, 0f);
                if (mw.Stage == 0)
                    yield return new($"kirin/midwinter-edge/{mw.Generation}", rule.Component, mw.Activation,
                        new SanDoriaInvertedCircleTemplate(mw.Origin, 15f), mw.Origin, 0f);
                break;
            }
            case "EastwindWheel":
                foreach (var e in kirinEastwind)
                    yield return new($"kirin/eastwind/{e.Generation}", rule.Component, e.Activation, e.Shape, e.Origin, e.Rotation);
                break;
            case "SynchronizedStrikeSmite":
                for (var i = 0; i < kirinSyncVisibleCount && i < kirinSyncAoes.Count; ++i)
                {
                    var s = kirinSyncAoes[i];
                    yield return new($"kirin/sync/{s.Generation}", rule.Component, s.Activation, s.Shape, s.Origin, s.Rotation);
                }
                break;
            case "Wringer" when kirinWringer.Count != 0:
            {
                var w = kirinWringer[0];
                yield return new($"kirin/wringer/{w.Generation}", rule.Component, w.Activation, w.Shape, w.Origin, 0f);
                break;
            }
            case "StrikingSmiting":
                foreach (var s in kirinStriking)
                    yield return new($"kirin/striking/{s.Generation}", rule.Component, s.Activation, s.Shape, s.Origin, 0f);
                break;
        }
    }

    private IEnumerable<BozjaDamage> KirinDamage(BozjaRule rule)
    {
        if (!IsFaithboundKirin)
            yield break;
        switch (rule.Component)
        {
            case "Bury" when kirinBuryTargets.Count != 0:
                foreach (var (slot, act, _) in kirinBuryTargets)
                    yield return new(slot is >= 0 and < 64 ? 1UL << slot : 0UL, act, "Tankbuster");
                break;
            case "Shockwave" when kirinShockwaveActivation != default:
                yield return new(PartyMask(_ => true), kirinShockwaveActivation, "Raidwide");
                break;
        }
    }

    internal IEnumerable<BozjaActor> KirinDrawEnemies()
    {
        if (Primary != null)
            yield return Primary;
        foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid is 0x4A21 or 0x4A20))
            yield return a;
    }
}
