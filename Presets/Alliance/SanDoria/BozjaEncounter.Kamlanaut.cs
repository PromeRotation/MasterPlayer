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
    internal bool IsKamlanaut => Definition == KamlanautCatalog.Definition;
    internal bool HasKamlanautDrawing => IsKamlanaut && !Completed && Primary != null;

    private static readonly Vector3 KamlanautArenaCenter = new(-200f, 0f, 150f);
    private static readonly Vector2[] KamlanautP1Circle = LindwurmNormalArena.PolygonContour(KamlanautArenaCenter, 29.5f, 128);
    private static readonly Vector2[] KamlanautP2Circle = LindwurmNormalArena.PolygonContour(KamlanautArenaCenter, 20f, 128);
    private static readonly Vector2[] KamlanautVoidzone = LindwurmNormalArena.PolygonContour(KamlanautArenaCenter, 5f, 64);
    private static readonly Vector2[][] KamlanautBridges = BuildKamlanautBridges();
    private static readonly Vector2[][] KamlanautP2Shapes = [KamlanautP2Circle, .. KamlanautBridges];

    private static readonly (ClipperPolygon Poly, Vector3 Center, float Radius) KamlanautP2BridgesData =
        BuildKamlanautClip(KamlanautP2Shapes, []);
    private static readonly (ClipperPolygon Poly, Vector3 Center, float Radius) KamlanautP2BridgesDonutData =
        BuildKamlanautClip(KamlanautP2Shapes, [KamlanautVoidzone]);

    private static readonly ClipperPolygon KamlanautP1Poly =
        ClipperPolygon.Difference([KamlanautP1Circle], [], out _, out _, out _, out _);
    private static readonly ClipperPolygon KamlanautP1DonutPoly =
        ClipperPolygon.Difference([KamlanautP1Circle], [KamlanautVoidzone], out _, out _, out _, out _);
    private static readonly ClipperPolygon KamlanautP2Poly =
        ClipperPolygon.Difference([KamlanautP2Circle], [], out _, out _, out _, out _);
    private static readonly ClipperPolygon KamlanautP2BridgesPoly = KamlanautP2BridgesData.Poly;
    private static readonly ClipperPolygon KamlanautP2BridgesDonutPoly = KamlanautP2BridgesDonutData.Poly;
    private static readonly ClipperPolygon KamlanautP2BridgesInsetPoly = KamlanautP2BridgesPoly.Offset(-1f);

    internal static readonly IGeometryShape KamlanautP1Arena = KamlanautP1Poly.ToArenaGeometry(KamlanautArenaCenter);
    private static readonly IGeometryShape KamlanautP1DonutArena = KamlanautP1DonutPoly.ToArenaGeometry(KamlanautArenaCenter);
    private static readonly IGeometryShape KamlanautP2Arena = KamlanautP2Poly.ToArenaGeometry(KamlanautArenaCenter);
    private static readonly IGeometryShape KamlanautP2BridgesArena = KamlanautP2BridgesData.Poly.ToArenaGeometry(KamlanautP2BridgesData.Center);
    private static readonly IGeometryShape KamlanautP2BridgesDonutArena = KamlanautP2BridgesDonutData.Poly.ToArenaGeometry(KamlanautP2BridgesDonutData.Center);

    private static readonly GeometryTemplate KamlanautProvingCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate KamlanautTransitionShape = new SanDoriaClipperPolygonTemplate(
        BuildKamlanautTransitionPoly(), KamlanautArenaCenter);

    private static ClipperPolygon BuildKamlanautTransitionPoly()
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([ClipperPolygon.ToPath64(CircleRelContour(29.5f, 128))]);
        var diff = new Paths64 { ClipperPolygon.ToPath64(CircleRelContour(20f, 128)) };
        var a120 = 120f * MathConstants.DegToRad;
        for (var i = 0; i < 3; ++i)
        {
            var angle = a120 * i;
            var dirX = i == 0 ? 0f : MathF.Sin(angle);
            var dirZ = i == 0 ? 1f : MathF.Cos(angle);
            var absCenterX = KamlanautArenaCenter.X + -20f * dirX;
            var absCenterZ = KamlanautArenaCenter.Z + -20f * dirZ;
            var centerX = absCenterX - KamlanautArenaCenter.X;
            var centerZ = absCenterZ - KamlanautArenaCenter.Z;
            var dxx = dirZ * 5f;
            var dxz = -dirX * 5f;
            var dzx = dirX * 20f;
            var dzz = dirZ * 20f;
            Vector2[] rect =
            [
                new(dxx - dzx + centerX, dxz - dzz + centerZ),
                new(-dxx - dzx + centerX, -dxz - dzz + centerZ),
                new(-dxx + dzx + centerX, -dxz + dzz + centerZ),
                new(dxx + dzx + centerX, dxz + dzz + centerZ),
            ];
            diff.Add(ClipperPolygon.ToPath64(rect));
        }
        clipper.AddClip(diff);
        var tree = new PolyTree64();
        clipper.Execute(ClipType.Difference, FillRule.NonZero, tree);
        var parts = new List<ClipperPolygon.Part>();
        CollectRaw(tree, parts);
        return new([.. parts]);

        static Vector2[] CircleRelContour(float radius, int edges)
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

        static void CollectRaw(PolyPath64 parent, List<ClipperPolygon.Part> parts)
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
                    CollectRaw(inner, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }

    private static (ClipperPolygon Poly, Vector3 Center, float Radius) BuildKamlanautClip(
        IEnumerable<IReadOnlyList<Vector2>> unions, IEnumerable<IReadOnlyList<Vector2>> differences)
    {
        var poly = ClipperPolygon.Difference(unions, differences, out var center, out _, out _, out var radius);
        return (poly, center, radius);
    }
    private static readonly GeometryTemplate KamlanautBridgeDonut = new DonutTemplate(20f, 40f);
    private static readonly GeometryTemplate KamlanautEstocRect = RayRectangleTemplate.Symmetric(5f, 40f);
    private static readonly GeometryTemplate KamlanautLightBladeRect = RayRectangleTemplate.Symmetric(13f, 120f);
    private static readonly GeometryTemplate KamlanautPrincelyRect = RayRectangleTemplate.Symmetric(10f, 60f);

    private enum KamlanautArenaMode { P1, P1Donut, P2, P2Bridges, P2BridgesDonut }

    private KamlanautArenaMode kamlanautArenaMode;
    private float kamlanautRadius = 29.5f;
    private BozjaCast? kamlanautArenaAoe;
    private readonly List<(BozjaCast Cast, bool Risky)> kamlanautLightBlades = [];
    private BozjaCast? kamlanautShieldBash;
    private readonly List<BozjaCast> kamlanautSublimeEstocs = [];
    private DateTime kamlanautTranscendentActivation;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> kamlanautPrincelyBaits = [];
    private ulong kamlanautPrincelyKbTargets;
    private DateTime kamlanautPrincelyKbActivation;
    private bool kamlanautPrincelyKbStopAtWall = true;

    private static Vector2[][] BuildKamlanautBridges()
    {
        var rects = new Vector2[3][];
        for (var i = 0; i < 3; ++i)
        {
            var angle = i * 120f * (MathF.PI / 180f);
            var (sin, cos) = Math.SinCos(angle);
            var bridgeCenter = KamlanautArenaCenter + new Vector3(-20f * (float)sin, 0f, -20f * (float)cos);
            rects[i] = WindurstArenaHelper.RotatedRectContour(bridgeCenter, 5f, 20f, angle);
        }
        return rects;
    }

    private BozjaRule KamlanautRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float KamlanautExtraCastTime(uint actionId) => actionId switch
    {
        44219 => .8f,
        44907 or 45066 => 1f,
        _ => 0f,
    };

    private void ClearKamlanaut()
    {
        kamlanautArenaMode = KamlanautArenaMode.P1;
        kamlanautRadius = 29.5f;
        if (IsKamlanaut)
        {
            Arena = KamlanautP1Arena;
            Center = KamlanautArenaCenter;
        }
        kamlanautArenaAoe = null;
        kamlanautLightBlades.Clear();
        kamlanautShieldBash = null;
        kamlanautSublimeEstocs.Clear();
        kamlanautTranscendentActivation = default;
        kamlanautPrincelyBaits.Clear();
        kamlanautPrincelyKbTargets = 0;
        kamlanautPrincelyKbActivation = default;
        kamlanautPrincelyKbStopAtWall = true;
    }

    private void SetKamlanautArena(KamlanautArenaMode mode, bool clearAoe = true)
    {
        kamlanautArenaMode = mode;
        (Arena, Center, kamlanautRadius) = mode switch
        {
            KamlanautArenaMode.P1 => (KamlanautP1Arena, KamlanautArenaCenter, 29.5f),
            KamlanautArenaMode.P1Donut => (KamlanautP1DonutArena, KamlanautArenaCenter, 29.5f),
            KamlanautArenaMode.P2 => (KamlanautP2Arena, KamlanautArenaCenter, 20f),
            KamlanautArenaMode.P2Bridges => (KamlanautP2BridgesArena, KamlanautP2BridgesData.Center, KamlanautP2BridgesData.Radius / 1.15f),
            _ => (KamlanautP2BridgesDonutArena, KamlanautP2BridgesDonutData.Center, KamlanautP2BridgesDonutData.Radius / 1.15f),
        };
        if (clearAoe)
            kamlanautArenaAoe = null;
    }

    private ClipperPolygon KamlanautActivePolygon() => kamlanautArenaMode switch
    {
        KamlanautArenaMode.P1 => KamlanautP1Poly,
        KamlanautArenaMode.P1Donut => KamlanautP1DonutPoly,
        KamlanautArenaMode.P2 => KamlanautP2Poly,
        KamlanautArenaMode.P2Bridges => KamlanautP2BridgesPoly,
        _ => KamlanautP2BridgesDonutPoly,
    };

    private void KamlanautActorCreated(BozjaActor actor)
    {
        if (!IsKamlanaut || !Active || actor.Actor.Oid != 0x1EBEEF)
            return;
        SetKamlanautArena(kamlanautRadius == 29.5f ? KamlanautArenaMode.P1Donut : KamlanautArenaMode.P2BridgesDonut);
    }

    private void KamlanautRenderFlags(BozjaActor actor, int? renderFlags)
    {
        if (!IsKamlanaut || !Active || actor.Actor.Oid != 0x1EBEEF || renderFlags != 256)
            return;
        SetKamlanautArena(kamlanautRadius == 29.5f ? KamlanautArenaMode.P1 : KamlanautArenaMode.P2Bridges, clearAoe: false);
    }

    private void KamlanautMap(byte index, uint state)
    {
        if (!IsKamlanaut || !Active || Primary == null)
            return;
        switch (index)
        {
            case 0x00:
                if (state == 0x00020001u)
                    kamlanautArenaAoe = new(++serial, KamlanautRule("ArenaChanges"), Primary, KamlanautArenaCenter, 0f, Now.AddSeconds(5.1d))
                    {
                        ShapeOverride = KamlanautTransitionShape,
                    };
                else if (state == 0x00200010u)
                    SetKamlanautArena(KamlanautArenaMode.P2Bridges);
                break;
            case 0x63:
                switch (state)
                {
                    case 0x00200010u:
                        kamlanautArenaAoe = new(++serial, KamlanautRule("ArenaChanges"), Primary, KamlanautArenaCenter, 0f, Now.AddSeconds(4.3d))
                        {
                            ShapeOverride = KamlanautBridgeDonut,
                        };
                        break;
                    case 0x00020001u:
                        SetKamlanautArena(KamlanautArenaMode.P2);
                        break;
                    case 0x00080004u:
                        SetKamlanautArena(KamlanautArenaMode.P2Bridges);
                        break;
                }
                break;
        }
    }

    private void KamlanautPlayActionTimeline(BozjaActor actor, ushort timelineId)
    {
        if (!IsKamlanaut || !Active || timelineId != 0x2488 || actor.Actor.Oid != 0x48FA)
            return;
        kamlanautSublimeEstocs.Add(new(++serial, KamlanautRule("SublimeEstoc"), actor,
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(5.1d))
        {
            ShapeOverride = KamlanautEstocRect,
        });
    }

    private void KamlanautIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsKamlanaut || !Active || icon != 613)
            return;
        if (Primary != null)
        {
            var resolved = Actors.GetValueOrDefault(targetId) ?? actor;
            kamlanautPrincelyBaits.Add((Primary, resolved, Now.AddSeconds(8.3d), ++serial));
        }
        var slot = Party.FirstOrDefault(p => p.EntityId == targetId)?.Slot ?? -1;
        if (slot >= 0)
        {
            if (kamlanautPrincelyKbTargets == 0)
                kamlanautPrincelyKbActivation = Now.AddSeconds(8.3d);
            kamlanautPrincelyKbTargets |= 1UL << slot;
            kamlanautPrincelyKbStopAtWall = kamlanautRadius == 29.5f;
        }
    }

    private bool StartKamlanaut(BozjaActor actor, BozjaRule rule)
    {
        if (!IsKamlanaut)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "ArenaChanges" when aid == 45065:
                kamlanautArenaAoe = new(++serial, rule, actor, spell.Location, 0f, Activation(actor))
                {
                    ShapeOverride = KamlanautProvingCircle,
                };
                return true;
            case "LightBladeIllumedEstoc":
                kamlanautLightBlades.Add((new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
                {
                    ShapeOverride = KamlanautLightBladeRect,
                }, true));
                return true;
            case "ShieldBash" when aid == 44222:
                kamlanautShieldBash = new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor));
                return true;
            case "TranscendentUnion" when aid == 44212:
                kamlanautTranscendentActivation = Activation(actor, 6.6d);
                return true;
            case "SublimeEstoc":
                return true;
        }
        return false;
    }

    private bool FinishKamlanaut(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsKamlanaut)
            return false;
        switch (rule.Component)
        {
            case "ArenaChanges":
            case "TranscendentUnion":
                return true;
            case "LightBladeIllumedEstoc":
                kamlanautLightBlades.RemoveAll(c => ReferenceEquals(c.Cast.Source, actor));
                return true;
            case "ShieldBash" when spell.ActionId == 44222:
                if (kamlanautShieldBash != null && ReferenceEquals(kamlanautShieldBash.Source, actor))
                    kamlanautShieldBash = null;
                return true;
            case "SublimeEstoc" when spell.ActionId == 44204:
                kamlanautSublimeEstocs.Clear();
                return true;
        }
        return false;
    }

    private void KamlanautEffect(uint action)
    {
        if (!IsKamlanaut || !Active)
            return;
        switch (action)
        {
            case 44213:
                kamlanautTranscendentActivation = default;
                break;
            case 44220:
                if (kamlanautPrincelyBaits.Count != 0)
                    kamlanautPrincelyBaits.RemoveAt(0);
                kamlanautPrincelyKbTargets = 0;
                kamlanautPrincelyKbActivation = default;
                break;
        }
    }

    private void UpdateKamlanaut()
    {
        if (!IsKamlanaut)
            return;
        for (var i = kamlanautPrincelyBaits.Count - 1; i >= 0; --i)
            if (kamlanautPrincelyBaits[i].Target.Actor.Dead)
                kamlanautPrincelyBaits.RemoveAt(i);
    }

    private (BozjaCast Cast, float Rotation)[] KamlanautBaitViews(BozjaRule rule)
    {
        if (Primary is { Actor.Dead: true } || kamlanautPrincelyBaits.Count == 0)
            return [];
        var list = new (BozjaCast, float)[kamlanautPrincelyBaits.Count];
        for (var i = 0; i < kamlanautPrincelyBaits.Count; ++i)
        {
            var (source, target, act, gen) = kamlanautPrincelyBaits[i];
            var origin = source.Actor.Position;
            var dir = target.Actor.Position - origin;
            var rot = MathF.Atan2(dir.X, dir.Z);
            list[i] = (new(gen, rule, source, origin, rot, act)
            {
                Target = target,
                ShapeOverride = KamlanautPrincelyRect,
            }, rot);
        }
        return list;
    }

    internal Vector3? KamlanautProjectedMarker(Vector3 from, Vector3 to)
    {
        if (!IsKamlanaut)
            return null;
        var poly = KamlanautActivePolygon();
        var dx = to.X - from.X;
        var dz = to.Z - from.Z;
        if (dx * dx + dz * dz <= 1e-6f)
            return poly.Contains(to.X - Center.X, to.Z - Center.Z) ? to : null;
        return new Vector3(to.X, Center.Y, to.Z);
    }

    private IEnumerable<BozjaAoe> KamlanautVisible(BozjaRule rule)
    {
        if (!IsKamlanaut)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when kamlanautArenaAoe != null:
                yield return new(kamlanautArenaAoe, false);
                break;
            case "LightBladeIllumedEstoc":
                for (var i = 0; i < kamlanautLightBlades.Count; ++i)
                {
                    var (c, risky) = kamlanautLightBlades[i];
                    if (kamlanautLightBlades.Count != 2)
                    {
                        risky = c.Activation.AddSeconds(-3.5d) <= Now;
                        kamlanautLightBlades[i] = (c, risky);
                    }
                    yield return new(c, false, Risky: risky);
                }
                break;
            case "SublimeEstoc":
                foreach (var c in kamlanautSublimeEstocs)
                    yield return new(c, false);
                break;
        }
    }

    internal IEnumerable<(Vector3 Origin, float Rotation, float HalfWidth, float Length, bool Filled)> KamlanautPrincelyRects(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsKamlanaut || !Active || rule.Component != "PrincelyBlow")
            yield break;
        foreach (var (cast, rot) in KamlanautBaitViews(rule))
        {
            if (ReferenceEquals(cast.Target, viewer))
                yield return (cast.Origin, rot, 5f, 60f, false);
            else if (cast.Contains(viewer.Actor.Position))
                yield return (cast.Origin, rot, 5f, 60f, true);
            else
                yield return (cast.Origin, rot, 5f, 60f, false);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> KamlanautMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsKamlanaut)
            yield break;
        var poly = KamlanautActivePolygon();
        var viewerSlot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
        switch (rule.Component)
        {
            case "ShieldBash" when kamlanautShieldBash != null && !WindImmune(viewer, kamlanautShieldBash.Activation):
                if (TryProjectKamlanaut(viewer.Actor.Position, kamlanautShieldBash.Origin, viewer.Actor.HitboxRadius,
                    30f, false, true, poly, Center, out var shieldDest))
                    yield return (viewer.Actor.Position, shieldDest);
                break;
            case "PrincelyBlowKB" when viewerSlot >= 0 && (kamlanautPrincelyKbTargets & (1UL << viewerSlot)) != 0
                && !WindImmune(viewer, kamlanautPrincelyKbActivation):
                if (TryProjectKamlanaut(viewer.Actor.Position, KamlanautArenaCenter, viewer.Actor.HitboxRadius,
                    30f, kamlanautPrincelyKbStopAtWall, !kamlanautPrincelyKbStopAtWall, poly, Center, out var princelyDest))
                    yield return (viewer.Actor.Position, princelyDest);
                break;
        }

        static bool TryProjectKamlanaut(Vector3 pos, Vector3 origin, float hitboxRadius, float distance,
            bool stopAtWall, bool stopAfterWall, ClipperPolygon polygon, Vector3 center, out Vector3 dest)
        {
            const float approxHitBoxRadius = 0.499f;
            const float maxIntersectionError = 0.5f - approxHitBoxRadius;
            var dx = pos.X - origin.X;
            var dz = pos.Z - origin.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len <= 0f)
            {
                dest = pos;
                return false;
            }
            var dir = new Vector3(dx / len, 0f, dz / len);
            var dist = distance;
            var ray = polygon.Raycast(pos.X - center.X, pos.Z - center.Z, dir.X, dir.Z);
            if (stopAtWall)
            {
                var delta = hitboxRadius - approxHitBoxRadius;
                dist = Math.Min(dist, ray - Math.Clamp(delta, maxIntersectionError, Math.Max(maxIntersectionError, delta)));
            }
            if (stopAfterWall)
                dist = Math.Min(dist, ray + maxIntersectionError);
            if (dist <= 0f)
            {
                dest = pos;
                return false;
            }
            dest = pos + dist * dir;
            return true;
        }
    }

    private IEnumerable<BozjaHint> KamlanautHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsKamlanaut)
            yield break;
        switch (rule.Component)
        {
            case "ShieldBash" when kamlanautShieldBash != null && !WindImmune(viewer, kamlanautShieldBash.Activation):
                if (KamlanautMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "PrincelyBlowKB":
                if (KamlanautMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "PrincelyBlow":
            {
                var views = KamlanautBaitViews(rule).Select(v => v.Cast).ToArray();
                if (views.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m => !ReferenceEquals(m, viewer) && b.Contains(m.Actor.Position))))
                    yield return new("Bait away from raid!");
                if (views.Any(b => !ReferenceEquals(b.Target, viewer) && b.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> KamlanautNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsKamlanaut)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when kamlanautArenaAoe != null:
                yield return new($"kamlanaut/arena/{kamlanautArenaAoe.Generation}", rule.Component,
                    kamlanautArenaAoe.Activation, kamlanautArenaAoe.Shape, kamlanautArenaAoe.Origin, 0f);
                break;
            case "LightBladeIllumedEstoc":
                foreach (var (c, risky) in kamlanautLightBlades)
                    if (risky)
                        yield return new($"kamlanaut/lightblade/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "SublimeEstoc":
                foreach (var c in kamlanautSublimeEstocs)
                    yield return new($"kamlanaut/estoc/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "ShieldBash" when kamlanautShieldBash != null && !WindImmune(viewer, kamlanautShieldBash.Activation):
                yield return new($"kamlanaut/shieldbash/{kamlanautShieldBash.Generation}", rule.Component,
                    kamlanautShieldBash.Activation,
                    new SanDoriaPolygonKnockbackTemplate(Center, kamlanautShieldBash.Origin, 30f, KamlanautP2BridgesInsetPoly, 45f),
                    Center, 0f);
                break;
            case "PrincelyBlowKB" when kamlanautRadius > 30f:
            {
                var viewerSlot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
                if (viewerSlot >= 0 && (kamlanautPrincelyKbTargets & (1UL << viewerSlot)) != 0
                    && !WindImmune(viewer, kamlanautPrincelyKbActivation))
                    yield return new("kamlanaut/princelykb", rule.Component, kamlanautPrincelyKbActivation,
                        new SanDoriaPolygonKnockbackTemplate(Center, DungeonEncounter.QuantizedDungeonPosition(KamlanautArenaCenter),
                            30f, KamlanautP2BridgesInsetPoly, 45f), Center, 0f);
                break;
            }
            case "PrincelyBlow":
                foreach (var (cast, _) in KamlanautBaitViews(rule))
                {
                    if (!ReferenceEquals(cast.Target, viewer))
                        yield return new($"kamlanaut/princely/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, cast.Rotation);
                    else
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer) || ReferenceEquals(cast.Source, cast.Target))
                                continue;
                            var dir = m.Actor.Position - cast.Origin;
                            var distSq = dir.X * dir.X + dir.Z * dir.Z;
                            if (distSq > 25f)
                            {
                                var halfAngle = MathF.Asin(5f / MathF.Sqrt(distSq));
                                yield return new($"kamlanaut/princely/own/{cast.Generation}/{m.BirthOrder}", rule.Component,
                                    cast.Activation, new FanTemplate(100f, 2f * halfAngle), cast.Origin, MathF.Atan2(dir.X, dir.Z));
                            }
                        }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> KamlanautDamage(BozjaRule rule)
    {
        if (!IsKamlanaut)
            yield break;
        switch (rule.Component)
        {
            case "TranscendentUnion" when kamlanautTranscendentActivation != default:
            {
                ulong all = 0;
                foreach (var p in Party)
                    if (p.Slot is >= 0 and < 64)
                        all |= 1UL << p.Slot;
                if (all != 0)
                    yield return new(all, kamlanautTranscendentActivation, "Raidwide");
                break;
            }
            case "PrincelyBlow" when kamlanautPrincelyBaits.Count > 0 && Primary is { Actor.Dead: false }:
            {
                ulong mask = 0;
                foreach (var (cast, _) in KamlanautBaitViews(rule))
                    if (Party.FirstOrDefault(p => p.EntityId == cast.Target!.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, kamlanautPrincelyBaits[0].Activation, "Tankbuster");
                break;
            }
        }
    }
}
