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
    private static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx7Car1Bounds = DtEx7Arenas.Car1Bounds;
    private static readonly (IGeometryShape Shape, Vector3 Center, float SampleRadius, ClipperPolygon Poly) DtEx7Car2Bounds = DtEx7Arenas.Car2Bounds;
    private static readonly Vector3 DtEx7Car3Center = DtEx7Arenas.Car3Center;
    private static readonly IGeometryShape DtEx7Car3Arena = DtEx7Arenas.Car3Arena;
    private static readonly Vector3 DtEx7IntermissionCenter = DtEx7Arenas.IntermissionCenter;
    private static readonly IGeometryShape DtEx7IntermissionArena = DtEx7Arenas.IntermissionArena;

    private static readonly (Vector2 A, Vector2 B)[] DtEx7ExpressWallsCar1 =
    [
        (new(104.51f, 94.99f), new(100.48991f, 94.99f)),
        (new(99.50995f, 104.9898f), new(95.49f, 104.9898f)),
        (new(90f, 114.5f), new(110f, 114.5f)),
    ];

    private static readonly (Vector2 A, Vector2 B)[] DtEx7ExpressWallsCar2 =
    [
        (new(95.49f, 144.99001f), new(99.50995f, 144.99001f)),
        (new(100.48991f, 154.98981f), new(104.51f, 154.98981f)),
        (new(110.075f, 144.575f), new(105.075f, 144.575f)),
        (new(95.075f, 154.425f), new(90.075f, 154.425f)),
        (new(90f, 164.5f), new(110f, 164.5f)),
    ];

    private static readonly (Vector2 A, Vector2 B)[] DtEx7WindpipeWallsCar1 =
    [
        (new(104.51f, 100.01f), new(100.49f, 100.01f)),
        (new(95.49f, 110.01f), new(99.51f, 110.01f)),
        (new(110f, 85.5f), new(90f, 85.5f)),
    ];

    private static readonly (Vector2 A, Vector2 B)[] DtEx7WindpipeWallsCar2 =
    [
        (new(110.075f, 150.575f), new(105.075f, 150.575f)),
        (new(95.075f, 160.425f), new(90.075f, 160.425f)),
        (new(95.49f, 150.01f), new(99.51f, 150.00998f)),
        (new(100.49f, 160.01f), new(104.51f, 160.01f)),
        (new(110f, 135.5f), new(90f, 135.5f)),
    ];

    private static readonly GeometryTemplate DtEx7PlasmaLong = RayRectangleTemplate.Symmetric(5f, 30f);
    private static readonly GeometryTemplate DtEx7PlasmaMedium = RayRectangleTemplate.Symmetric(5f, 20f);
    private static readonly GeometryTemplate DtEx7PlasmaShort = RayRectangleTemplate.Symmetric(5f, 10f);
    private static readonly GeometryTemplate DtEx7BlastpipeRect = RayRectangleTemplate.Symmetric(20f, 10f);
    private static readonly GeometryTemplate DtEx7LightningCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx7AetherialCone = new FanTemplate(50f, 45f * MathConstants.DegToRad);

    private float dtEx7SampleRadius;
    private ClipperPolygon? dtEx7ActivePoly;
    private uint dtEx7Car = 1u;
    private bool dtEx7OverdraughtSet;
    private bool dtEx7OverdraughtStack;
    private readonly List<EwExStackEntry> dtEx7OverStacks = [];
    private readonly List<EwExSpreadEntry> dtEx7OverSpreads = [];
    private uint dtEx7OverCounter;

    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> dtEx7PlasmaBeams = [];
    private int dtEx7PlasmaBeamCasts;

    private (Vector3 Origin, float Direction, DateTime Activation, (Vector2 A, Vector2 B)[] Walls)? dtEx7ExpressKb;
    private int dtEx7ExpressCasts;
    private (Vector3 Origin, float Rotation, DateTime Activation)? dtEx7BlastpipeAoe;
    private int dtEx7BlastpipeCasts;
    private (Vector3 Origin, float Direction, DateTime Activation, (Vector2 A, Vector2 B)[] Walls)? dtEx7WindpipeKb;
    private int dtEx7WindpipeCasts;

    private DateTime? dtEx7UnlimitedActivation;
    private int dtEx7UnlimitedCasts;
    private int dtEx7ElectrayLongCasts;

    private readonly List<EwExBait> dtEx7LightningBaits = [];
    private int dtEx7LightningCasts;

    private readonly List<EwExStackEntry> dtEx7AetherStacks = [];
    private readonly List<EwExSpreadEntry> dtEx7AetherSpreads = [];
    private int dtEx7AetherCastCounter;
    private int dtEx7AetherFinishedStacks;
    private readonly List<EwExBait> dtEx7RayBaits = [];
    private int dtEx7RayCasts;
    private DateTime? dtEx7RunawayActivation;

    internal uint DtEx7OverCounter => dtEx7OverCounter;
    internal int DtEx7PlasmaBeamCasts => dtEx7PlasmaBeamCasts;
    internal int DtEx7ExpressCasts => dtEx7ExpressCasts;
    internal int DtEx7BlastpipeCasts => dtEx7BlastpipeCasts;
    internal int DtEx7WindpipeCasts => dtEx7WindpipeCasts;
    internal int DtEx7UnlimitedCasts => dtEx7UnlimitedCasts;
    internal int DtEx7ElectrayLongCasts => dtEx7ElectrayLongCasts;
    internal int DtEx7LightningCasts => dtEx7LightningCasts;

    internal void DtEx7ResetElectrayLongCasts() => dtEx7ElectrayLongCasts = 0;

    internal void DtEx7AddOverdraughtStackSpread(double delay)
    {
        if (!dtEx7OverdraughtSet) return;
        var act = Now.AddSeconds(delay);
        foreach (var (_, p) in SbExLivingParty())
        {
            if (dtEx7OverdraughtStack)
            {
                if (EwExSupport(p))
                    dtEx7OverStacks.Add(new(p, 5f, act, 2, 2, 0UL));
            }
            else
            {
                dtEx7OverSpreads.Add(new(p, 5f, act));
            }
        }
    }

    private void ClearDtEx7()
    {
        dtEx7Car = 1u;
        dtEx7ActivePoly = DtEx7Car1Bounds.Poly;
        dtEx7SampleRadius = DtEx7Car1Bounds.SampleRadius;
        dtEx7OverdraughtSet = false;
        dtEx7OverdraughtStack = false;
        dtEx7OverStacks.Clear();
        dtEx7OverSpreads.Clear();
        dtEx7OverCounter = 0;
        dtEx7PlasmaBeams.Clear();
        dtEx7PlasmaBeamCasts = 0;
        dtEx7ExpressKb = null;
        dtEx7ExpressCasts = 0;
        dtEx7BlastpipeAoe = null;
        dtEx7BlastpipeCasts = 0;
        dtEx7WindpipeKb = null;
        dtEx7WindpipeCasts = 0;
        dtEx7UnlimitedActivation = null;
        dtEx7UnlimitedCasts = 0;
        dtEx7ElectrayLongCasts = 0;
        dtEx7LightningBaits.Clear();
        dtEx7LightningCasts = 0;
        dtEx7AetherStacks.Clear();
        dtEx7AetherSpreads.Clear();
        dtEx7AetherCastCounter = 0;
        dtEx7AetherFinishedStacks = 0;
        dtEx7RayBaits.Clear();
        dtEx7RayCasts = 0;
        dtEx7RunawayActivation = null;
    }

    private void ClearDtEx7Rule(string name)
    {
        switch (name)
        {
            case "DeadMansOverdraught":
                dtEx7OverdraughtSet = false; dtEx7OverdraughtStack = false;
                dtEx7OverStacks.Clear(); dtEx7OverSpreads.Clear(); dtEx7OverCounter = 0;
                break;
            case "PlasmaBeam": dtEx7PlasmaBeams.Clear(); dtEx7PlasmaBeamCasts = 0; break;
            case "DeadMansExpress": dtEx7ExpressKb = null; dtEx7ExpressCasts = 0; break;
            case "DeadMansBlastpipe": dtEx7BlastpipeAoe = null; dtEx7BlastpipeCasts = 0; break;
            case "DeadMansWindpipe": dtEx7WindpipeKb = null; dtEx7WindpipeCasts = 0; break;
            case "UnlimitedExpress": dtEx7UnlimitedActivation = null; dtEx7UnlimitedCasts = 0; break;
            case "ElectrayLong": dtEx7ElectrayLongCasts = 0; break;
            case "LightningBurst": dtEx7LightningBaits.Clear(); dtEx7LightningCasts = 0; break;
            case "AetherocharAetherosote":
                dtEx7AetherStacks.Clear(); dtEx7AetherSpreads.Clear();
                dtEx7AetherCastCounter = 0; dtEx7AetherFinishedStacks = 0;
                break;
            case "AetherialRay": dtEx7RayBaits.Clear(); dtEx7RayCasts = 0; break;
            case "RunawayTrain": dtEx7RunawayActivation = null; break;
        }
    }

    private void ReplayDtEx7Rule(BozjaRule rule)
    {
        if (rule.Component == "PlasmaBeam")
        {
            foreach (var a in Actors.Values)
                if (!a.Destroyed) DtEx7ActorCreated(a);
        }
    }

    private void UpdateDtEx7()
    {
        if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x4A3Au))
        {
            Active = false;
            Completed = true;
            ClearEndwalkerExtreme();
        }
    }

    private void DtEx7ActorCreated(BozjaActor actor)
    {
        if (!actor.NativeNpc || !EwExHas("PlasmaBeam")) return;
        if (actor.Actor.Oid == 0x4A38u && actor.Actor.Position.Y == 0f)
        {
            var pos = actor.Actor.Position;
            var shape = DtEx7PlasmaLong;
            if (dtEx7Car == 2u)
            {
                if (pos.X == 92.5f) shape = DtEx7PlasmaMedium;
                else if (pos.X == 107.5f) shape = DtEx7PlasmaShort;
            }
            dtEx7PlasmaBeams.Add((shape, DungeonEncounter.QuantizedDungeonPosition(pos), actor.Actor.Rotation, Now.AddSeconds(6.9d)));
        }
    }

    private void DtEx7MapEffect(byte index, uint state)
    {
        if (!EwExHas("ArenaChanges") || state != 0x00020001u) return;
        if (index == 0x04)
        {
            ++dtEx7Car;
            Arena = DtEx7Car2Bounds.Shape;
            Center = DtEx7Car2Bounds.Center;
            dtEx7SampleRadius = DtEx7Car2Bounds.SampleRadius;
            dtEx7ActivePoly = DtEx7Car2Bounds.Poly;
        }
        else if (index == 0x05)
        {
            ++dtEx7Car;
            Arena = DtEx7Car3Arena;
            Center = DtEx7Car3Center;
            dtEx7SampleRadius = 14.5f;
            dtEx7ActivePoly = null;
        }
    }

    private void DtEx7ActorTargetable(BozjaActor actor, bool targetable)
    {
        if (!targetable || !EwExHas("ArenaChanges")) return;
        if (actor.Actor.Oid == 0x4A3Au)
        {
            Arena = DtEx7IntermissionArena;
            Center = DtEx7IntermissionCenter;
            dtEx7SampleRadius = 14.495f;
            dtEx7ActivePoly = null;
        }
        else if (actor.Actor.Oid == 0x4A37u && dtEx7Car == 3u)
        {
            Arena = DtEx7Car3Arena;
            Center = DtEx7Car3Center;
            dtEx7SampleRadius = 14.5f;
            dtEx7ActivePoly = null;
        }
    }

    private void DtEx7Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon == 343u && EwExHas("LightningBurst") && Primary != null)
            dtEx7LightningBaits.Add(new(Primary, actor, DtEx7LightningCircle, Now.AddSeconds(5.6d)));
        if (icon == 412u && EwExHas("AetherialRay"))
        {
            var src = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4B81u);
            if (src != null) dtEx7RayBaits.Add(new(src, actor, DtEx7AetherialCone, Now.AddSeconds(7.6d)));
        }
        if (icon is 637u or 638u && EwExHas("AetherocharAetherosote"))
        {
            var act = Now.AddSeconds(6.5d);
            foreach (var (_, member) in SbExLivingParty(true))
            {
                if (icon == 637u)
                {
                    if (EwExHealer(member))
                        dtEx7AetherStacks.Add(new(member, 6f, act, 3, 3, 0UL));
                }
                else if (!EwExTank(member))
                {
                    dtEx7AetherSpreads.Add(new(member, 6f, act));
                }
            }
        }
    }

    private bool StartDtEx7Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "DeadMansOverdraught":
                if (aid is 45663u or 45664u)
                {
                    dtEx7OverdraughtSet = true;
                    dtEx7OverdraughtStack = aid == 45664u;
                }
                return true;
            case "DeadMansExpress":
                if (aid == 45670u)
                {
                    var walls = dtEx7Car == 1u ? DtEx7ExpressWallsCar1 : DtEx7ExpressWallsCar2;
                    dtEx7ExpressKb = (cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor), walls);
                }
                return true;
            case "DeadMansBlastpipe":
                if (aid == 45696u)
                {
                    var origin = dtEx7Car == 1u ? new Vector3(99.992f, 0f, 84.978f) : new Vector3(99.992f, 0f, 124.987f);
                    dtEx7BlastpipeAoe = (origin, -0.003f * MathConstants.DegToRad, AllianceRaidwideActivation(actor, 2d));
                }
                return true;
            case "DeadMansWindpipe":
                if (aid == 45696u)
                {
                    var walls = dtEx7Car == 1u ? DtEx7WindpipeWallsCar1 : DtEx7WindpipeWallsCar2;
                    dtEx7WindpipeKb = (cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor), walls);
                }
                return true;
            case "UnlimitedExpress":
                if (aid == 45680u) dtEx7UnlimitedActivation = AllianceRaidwideActivation(actor);
                return true;
            case "RunawayTrain":
                if (aid == 45644u) dtEx7RunawayActivation = Now.AddSeconds(15d);
                return true;
        }
        return false;
    }

    private bool FinishDtEx7Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "PlasmaBeam":
                if (aid == 45671u) { ++dtEx7PlasmaBeamCasts; dtEx7PlasmaBeams.Clear(); }
                return true;
            case "DeadMansExpress":
                if (aid == 45670u) dtEx7ExpressKb = null;
                return true;
            case "DeadMansBlastpipe":
                if (aid == 45679u) { dtEx7BlastpipeAoe = null; ++dtEx7BlastpipeCasts; }
                return true;
            case "DeadMansWindpipe":
                if (aid == 45696u) dtEx7WindpipeKb = null;
                return true;
            case "UnlimitedExpress":
                if (aid == 45680u) { dtEx7UnlimitedActivation = null; ++dtEx7UnlimitedCasts; }
                return true;
            case "ElectrayLong":
                if (aid is 45681u or 45682u) ++dtEx7ElectrayLongCasts;
                return false;
        }
        return false;
    }

    private void DtEx7Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        if (action is 45675u or 45676u && EwExHas("DeadMansOverdraught") && dtEx7OverdraughtSet)
        {
            dtEx7OverdraughtSet = false;
            dtEx7OverStacks.Clear();
            dtEx7OverSpreads.Clear();
            ++dtEx7OverCounter;
        }
        if (action == 45715u && EwExHas("LightningBurst"))
        {
            ++dtEx7LightningCasts;
            dtEx7LightningBaits.Clear();
        }
        if (action == 45693u && EwExHas("AetherialRay"))
        {
            ++dtEx7RayCasts;
            dtEx7RayBaits.Clear();
        }
        if (action == 45645u && EwExHas("RunawayTrain"))
            dtEx7RunawayActivation = null;
        if (EwExHas("AetherocharAetherosote"))
        {
            if (action == 45698u && ++dtEx7AetherCastCounter == 1)
            {
                var idx = dtEx7AetherStacks.FindIndex(s => s.Target.Actor.Id == target);
                ++dtEx7AetherFinishedStacks;
                dtEx7AetherCastCounter = 0;
                if (idx >= 0) dtEx7AetherStacks.RemoveAt(idx);
                else if (dtEx7AetherStacks.Count != 0) dtEx7AetherStacks.RemoveAt(0);
            }
            else if (action == 45697u)
            {
                dtEx7AetherSpreads.Clear();
            }
        }
    }

    private float DtEx7IntersectArena(Vector3 from, float dx, float dz)
    {
        if (dtEx7ActivePoly != null)
            return dtEx7ActivePoly.Raycast(from.X - Center.X, from.Z - Center.Z, dx, dz);
        if (Arena is RectangleGeometry rect)
            return AllianceRectangleRay(rect, from, new(dx, 0f, dz));
        if (Arena is WorldPolygonGeometry)
        {
            var r = 14.495f;
            var ox = from.X - Center.X;
            var oz = from.Z - Center.Z;
            var b = ox * dx + oz * dz;
            var c = ox * ox + oz * oz - r * r;
            var disc = b * b - c;
            return disc >= 0f ? MathF.Max(0f, -b + MathF.Sqrt(disc)) : 0f;
        }
        return float.MaxValue;
    }

    private static float DtEx7RaySegment(Vector2 origin, Vector2 dir, Vector2 a, Vector2 b)
    {
        var lineX = b.X - a.X;
        var lineY = b.Y - a.Y;
        var lineNormX = lineY;
        var lineNormY = -lineX;
        var ddn = dir.X * lineNormX + dir.Y * lineNormY;
        var oax = origin.X - a.X;
        var oay = origin.Y - a.Y;
        var odn = oax * lineNormX + oay * lineNormY;
        if (ddn == 0f)
            return odn == 0f ? 0f : float.MaxValue;
        var t = -odn / ddn;
        if (t < 0f || t == float.MaxValue) return float.MaxValue;
        var px = origin.X + t * dir.X;
        var py = origin.Y + t * dir.Y;
        var u = lineX * (px - a.X) + lineY * (py - a.Y);
        var lenSq = lineX * lineX + lineY * lineY;
        return u >= 0f && u <= lenSq ? t : float.MaxValue;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> DtEx7Movements(BozjaActor viewer, BozjaRule rule)
    {
        const float approxHitBoxRadius = 0.499f;
        const float maxIntersectionError = 0.5f - approxHitBoxRadius;
        if (rule.Component == "DeadMansExpress" && dtEx7ExpressKb is { } exp && !EwExIsKnockbackImmune(viewer, exp.Activation))
        {
            var from = viewer.Actor.Position;
            var (sx, sz) = EwExDir(exp.Direction);
            var dist = 30f;
            var wallDist = float.MaxValue;
            foreach (var w in exp.Walls)
            {
                var t = DtEx7RaySegment(new(from.X, from.Z), new(sx, sz), w.A, w.B);
                if (t < wallDist && t <= 30f) wallDist = t;
            }
            var hr = viewer.Actor.HitboxRadius < approxHitBoxRadius ? 0.5f : viewer.Actor.HitboxRadius;
            dist = wallDist < float.MaxValue
                ? MathF.Min(dist, wallDist - Math.Clamp(hr - approxHitBoxRadius, maxIntersectionError, hr - approxHitBoxRadius))
                : MathF.Min(dist, DtEx7IntersectArena(from, sx, sz) + maxIntersectionError);
            if (dist > 0f)
                yield return (from, new(from.X + dist * sx, from.Y, from.Z + dist * sz));
        }
        else if (rule.Component == "DeadMansWindpipe" && dtEx7WindpipeKb is { } wp && !EwExIsKnockbackImmune(viewer, wp.Activation))
        {
            var from = viewer.Actor.Position;
            var (fsx, fsz) = EwExDir(wp.Direction);
            var (dsx, dsz) = EwExDir(wp.Direction + MathF.PI);
            var perpX = -fsz;
            var perpZ = fsx;
            var perpDist = MathF.Abs((from.X - wp.Origin.X) * perpZ - (from.Z - wp.Origin.Z) * perpX);
            var dist = MathF.Min(28f, perpDist + 10f);
            if (dist <= 0f) yield break;
            var wallDist = float.MaxValue;
            foreach (var w in wp.Walls)
            {
                var t = DtEx7RaySegment(new(from.X, from.Z), new(dsx, dsz), w.A, w.B);
                if (t < wallDist && t <= 28f) wallDist = t;
            }
            var hr = viewer.Actor.HitboxRadius < approxHitBoxRadius ? 0.5f : viewer.Actor.HitboxRadius;
            dist = wallDist < float.MaxValue
                ? MathF.Min(dist, wallDist - Math.Clamp(hr - approxHitBoxRadius, maxIntersectionError, hr - approxHitBoxRadius))
                : MathF.Min(dist, DtEx7IntersectArena(from, dsx, dsz) + maxIntersectionError);
            if (dist > 0f)
                yield return (from, new(from.X + dist * dsx, from.Y, from.Z + dist * dsz));
        }
    }

    private bool DtEx7BlastpipeContains(Vector3 pos)
        => dtEx7BlastpipeAoe is { } bp && EwExDir(bp.Rotation) is var (s, c) && SbExRectCheck(pos, bp.Origin, s, c, 10f, 0f, 10f);

    private IEnumerable<BozjaAoe> DtEx7Visible(BozjaActor? viewer, BozjaRule rule) => rule.Component switch
    {
        "PlasmaBeam" => dtEx7PlasmaBeams.Select(b => new BozjaAoe(EwExMakeCast(rule, Primary!, b.Shape, b.Origin, b.Rotation, b.Activation), false)),
        "DeadMansBlastpipe" => dtEx7BlastpipeAoe is { } bp ? [new(EwExMakeCast(rule, Primary!, DtEx7BlastpipeRect, bp.Origin, bp.Rotation, bp.Activation), false)] : [],
        "LightningBurst" => EwExBaitVisible(viewer, rule, dtEx7LightningBaits, true),
        "AetherialRay" => EwExBaitVisible(viewer, rule, dtEx7RayBaits, false),
        _ => [],
    };

    private IEnumerable<BozjaHint> DtEx7Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeadMansOverdraught":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx7OverStacks, dtEx7OverSpreads)) yield return h;
                yield break;
            case "DeadMansWindpipe":
                if (DtEx7Movements(viewer, rule).Any(m => DtEx7BlastpipeContains(m.To)))
                    yield return new("About to be knocked into danger!");
                yield break;
            case "LightningBurst":
                foreach (var h in EwExBaitHints(viewer, dtEx7LightningBaits, true, 0UL)) yield return h;
                yield break;
            case "AetherocharAetherosote":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx7AetherStacks, dtEx7AetherSpreads)) yield return h;
                yield break;
            case "AetherialRay":
                foreach (var h in EwExBaitHints(viewer, dtEx7RayBaits, false, 0UL)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx7GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeadMansOverdraught":
                if (dtEx7OverdraughtSet)
                    yield return $"Stored: {(dtEx7OverdraughtStack ? "Partner stack" : "Spread")}";
                yield break;
            case "UnlimitedExpress":
                if (dtEx7UnlimitedActivation != null) yield return "Raidwide";
                yield break;
            case "LightningBurst":
                if (dtEx7LightningBaits.Count != 0) yield return "Tankbuster cleave";
                yield break;
            case "AetherialRay":
                if (dtEx7RayBaits.Count != 0) yield return "Tankbuster cleave";
                yield break;
            case "RunawayTrain":
                if (dtEx7RunawayActivation != null) yield return "Choo choo, the train is coming! (Raidwide)";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> DtEx7Navigation(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "DeadMansOverdraught" => EwExUniformStackSpreadNavigation(viewer, rule, dtEx7OverStacks, dtEx7OverSpreads),
        "PlasmaBeam" => dtEx7PlasmaBeams.Select((b, i) => new BozjaZone($"dtex7/plasma/{i}", rule.Component, b.Activation, b.Shape, b.Origin, b.Rotation)),
        "DeadMansBlastpipe" => dtEx7BlastpipeAoe is { } bp ? [new("dtex7/blastpipe", rule.Component, bp.Activation, DtEx7BlastpipeRect, bp.Origin, bp.Rotation)] : [],
        "LightningBurst" => EwExBaitNavigation(viewer, rule, dtEx7LightningBaits, true),
        "AetherocharAetherosote" => EwExUniformStackSpreadNavigation(viewer, rule, dtEx7AetherStacks, dtEx7AetherSpreads),
        "AetherialRay" => EwExBaitNavigation(viewer, rule, dtEx7RayBaits, false),
        _ => [],
    };

    private IEnumerable<BozjaDamage> DtEx7Damage(BozjaRule rule) => rule.Component switch
    {
        "DeadMansOverdraught" => EwExUniformStackSpreadDamage(dtEx7OverStacks, dtEx7OverSpreads),
        "UnlimitedExpress" => dtEx7UnlimitedActivation is { } u ? [new(PartyMask(_ => true), u, "Raidwide")] : [],
        "LightningBurst" => EwExBaitDamage(dtEx7LightningBaits, true, "Tankbuster"),
        "AetherocharAetherosote" => EwExUniformStackSpreadDamage(dtEx7AetherStacks, dtEx7AetherSpreads),
        "AetherialRay" => EwExBaitDamage(dtEx7RayBaits, true, "Tankbuster"),
        "RunawayTrain" => dtEx7RunawayActivation is { } r ? [new(PartyMask(_ => true), r, "Raidwide")] : [],
        _ => [],
    };

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx7ForegroundOutlines(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "DeadMansOverdraught" => EwExUniformStackSpreadOutlines(viewer, rule, dtEx7OverStacks, dtEx7OverSpreads),
        "LightningBurst" => EwExBaitOutlines(viewer, rule, dtEx7LightningBaits, true),
        "AetherocharAetherosote" => EwExUniformStackSpreadOutlines(viewer, rule, dtEx7AetherStacks, dtEx7AetherSpreads),
        "AetherialRay" => EwExBaitOutlines(viewer, rule, dtEx7RayBaits, false),
        _ => [],
    };

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx7ImportantPlayers(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "LightningBurst" => EwExBaitImportantPlayers(dtEx7LightningBaits),
        "AetherialRay" => EwExBaitImportantPlayers(dtEx7RayBaits),
        _ => [],
    };
}
