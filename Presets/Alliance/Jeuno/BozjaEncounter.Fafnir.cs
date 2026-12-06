using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFafnir => Definition == FafnirCatalog.Definition;
    internal bool HasFafnirDrawing => IsFafnir && !Completed && Primary != null;

    private static readonly Vector3 FafnirDefaultCenter = new(-500f, 0f, 600f);
    internal static readonly IGeometryShape FafnirStartArena = new CircleGeometry(FafnirDefaultCenter, 34.5f);
    private static readonly IGeometryShape FafnirDefaultArena = new CircleGeometry(FafnirDefaultCenter, 30f);
    private static readonly IGeometryShape FafnirFireArena = new CircleGeometry(FafnirDefaultCenter, 16f);

    private static readonly GeometryTemplate FafnirStartDonut = new DonutTemplate(30f, 35f);
    private static readonly GeometryTemplate FafnirDragonBreathDonut = new DonutTemplate(16f, 30f);
    private static readonly GeometryTemplate FafnirTouchdownCircle = new CircleTemplate(24f);
    private static readonly GeometryTemplate FafnirSharpSpikeCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate FafnirBalefulRect = RayRectangleTemplate.Symmetric(6f, 70f);
    private static readonly GeometryTemplate[] FafnirHurricaneShapes =
    [
        new CircleTemplate(9f),
        new DonutTemplate(9f, 16f),
        new DonutTemplate(16f, 23f),
        new DonutTemplate(23f, 30f),
    ];
    private static readonly GeometryTemplate FafnirWhirlSmallCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate FafnirWhirlBigCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate FafnirWhirlSmallObs = new CircleTemplate(4f);
    private static readonly GeometryTemplate FafnirWhirlBigObs = new CircleTemplate(10f);
    private static readonly GeometryTemplate FafnirWhirlSmallCapVis = new BozjaCapsuleTemplate(3f, 5f);
    private static readonly GeometryTemplate FafnirWhirlSmallCapNav = new BozjaCapsuleTemplate(5f, 11f);
    private static readonly Vector2[] FafnirFireCircleContour = JeunoClipperHelper.CircleContour(FafnirDefaultCenter, 16f);

    private enum FafnirArenaMode { Start, Default, Fire, Spinning }

    private FafnirArenaMode fafnirArenaMode;
    private float fafnirSampleRadius = 34.5f;
    private BozjaCast? fafnirStartAoe;
    private BozjaCast? fafnirDragonBreath;
    private BozjaCast? fafnirTouchdown;
    private float fafnirSpinRot;
    private DateTime fafnirSpinStarted;
    private DateTime fafnirHurricaneRwAct;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> fafnirBalefulStacks = [];
    private int fafnirBalefulCasts;
    private readonly List<(BozjaActor Target, DateTime Activation, long Generation)> fafnirSpikes = [];
    private readonly List<(BozjaActor Source, GeometryTemplate Shape, Vector3 Origin, DateTime Activation, long Generation)> fafnirHurricanes = [];
    private readonly List<BozjaActor> fafnirBigWhirls = [];
    private readonly List<BozjaActor> fafnirSmallWhirls = [];

    private BozjaRule FafnirRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float FafnirExtraCastTime(uint actionId) => actionId switch
    {
        40811u or 40855u => 1f,
        40814u => 1.1f,
        40816u => 1.2f,
        40845u or 40847u => 1.4f,
        40817u => 2.5f,
        _ => 0f,
    };

    private void ClearFafnir()
    {
        fafnirArenaMode = FafnirArenaMode.Start;
        fafnirSampleRadius = 34.5f;
        if (IsFafnir)
        {
            Arena = FafnirStartArena;
            Center = FafnirDefaultCenter;
        }
        fafnirStartAoe = null;
        fafnirDragonBreath = null;
        fafnirTouchdown = null;
        fafnirSpinRot = 0f;
        fafnirSpinStarted = default;
        fafnirHurricaneRwAct = default;
        fafnirBalefulStacks.Clear();
        fafnirBalefulCasts = 0;
        fafnirSpikes.Clear();
        fafnirHurricanes.Clear();
        fafnirBigWhirls.Clear();
        fafnirSmallWhirls.Clear();
    }

    private void UpdateFafnir()
    {
        if (!IsFafnir || !Active)
            return;
        for (var i = fafnirSpikes.Count - 1; i >= 0; --i)
            if (fafnirSpikes[i].Target.Actor.Dead)
                fafnirSpikes.RemoveAt(i);
        if (fafnirSpinStarted != default)
        {
            var elapsed = (Now - fafnirSpinStarted).TotalSeconds;
            if (elapsed >= 12d)
            {
                fafnirSpinStarted = default;
                fafnirArenaMode = FafnirArenaMode.Default;
                Arena = FafnirDefaultArena;
                Center = FafnirDefaultCenter;
                fafnirSampleRadius = 30f;
                return;
            }
            var angle = fafnirSpinRot - (float)elapsed * 30f * MathConstants.DegToRad;
            var coneContour = JeunoClipperHelper.CircleSectorContour(FafnirDefaultCenter, 30f, angle, fafnirSpinRot);
            var poly = ClipperPolygon.Difference([FafnirFireCircleContour, coneContour], [],
                out var center, out _, out _, out var radius);
            Arena = poly.ToArenaGeometry(center);
            Center = center;
            fafnirSampleRadius = radius;
            fafnirArenaMode = FafnirArenaMode.Spinning;
        }
    }

    private void FafnirMap(byte index, uint state)
    {
        if (!IsFafnir || !Active)
            return;
        if (index == 0x22 && state == 0x00020001u)
        {
            fafnirArenaMode = FafnirArenaMode.Default;
            Arena = FafnirDefaultArena;
            Center = FafnirDefaultCenter;
            fafnirSampleRadius = 30f;
            fafnirStartAoe = null;
        }
    }

    private void FafnirAnimation(ulong source, uint state)
    {
        if (!IsFafnir || !Active || Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EBCCB } actor)
            return;
        if (state == 0x00010002u)
        {
            fafnirArenaMode = FafnirArenaMode.Fire;
            Arena = FafnirFireArena;
            Center = FafnirDefaultCenter;
            fafnirSampleRadius = 16f;
            fafnirSpinStarted = default;
        }
        else if (state == 0x00040008u)
        {
            fafnirDragonBreath = null;
            fafnirSpinRot = actor.Actor.Rotation;
            fafnirSpinStarted = Now;
        }
    }

    private void FafnirTimeline(BozjaActor actor, ushort id)
    {
        if (!IsFafnir || !Active)
            return;
        if (actor.Actor.Oid == 0x41E8u && id == 0x1E3C)
            fafnirSmallWhirls.Remove(actor);
        else if (actor.Actor.Oid == 0x41E7u && id == 0x1E39)
            fafnirBigWhirls.Remove(actor);
    }

    private void FafnirIcon(BozjaActor iconActor, uint icon, ulong targetId)
    {
        if (!IsFafnir || !Active)
            return;
        if (icon == 568u)
        {
            var target = Actors.GetValueOrDefault(targetId);
            if (target != null)
                fafnirBalefulStacks.Add((iconActor, target, Now.AddSeconds(8.2d), ++serial));
        }
        else if (icon == 342u && Primary != null)
        {
            var target = Actors.GetValueOrDefault(targetId) ?? iconActor;
            fafnirSpikes.Add((target, Now.AddSeconds(6.2d), ++serial));
        }
    }

    private void FafnirEffect(uint action)
    {
        if (!IsFafnir || !Active)
            return;
        if (action == 40853u)
        {
            if (++fafnirBalefulCasts >= 3 && fafnirBalefulStacks.Count != 0)
            {
                fafnirBalefulStacks.RemoveAt(0);
                fafnirBalefulCasts -= 3;
            }
        }
        else if (action == 40856u)
        {
            if (fafnirSpikes.Count != 0)
                fafnirSpikes.RemoveAt(0);
        }
        else if (action == 40818u)
        {
            fafnirHurricaneRwAct = default;
        }
    }

    private bool StartFafnir(BozjaActor actor, BozjaRule rule)
    {
        if (!IsFafnir || actor.Cast == null)
            return false;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "ArenaChange" when aid == 40854u && fafnirArenaMode == FafnirArenaMode.Start:
                fafnirStartAoe = new(++serial, rule, actor, Center, 0f, Activation(actor, 1.1d))
                {
                    ShapeOverride = FafnirStartDonut,
                };
                return true;
            case "DragonBreath" when aid == 40814u:
                fafnirDragonBreath = new(++serial, rule, actor, Center, 0f, Activation(actor, 1.2d))
                {
                    ShapeOverride = FafnirDragonBreathDonut,
                };
                return true;
            case "Touchdown" when aid == 41116u:
                fafnirTouchdown = new(++serial, rule, actor, actor.Cast.Location with { Y = 0 }, actor.Cast.Rotation ?? 0f, Activation(actor))
                {
                    ShapeOverride = FafnirTouchdownCircle,
                };
                return true;
            case "HurricaneWingAOE":
            {
                var shape = aid switch
                {
                    40829u or 40839u or 40827u or 40837u => FafnirHurricaneShapes[0],
                    40830u or 40840u or 40826u or 40836u => FafnirHurricaneShapes[1],
                    40831u or 40841u or 40825u or 40835u => FafnirHurricaneShapes[2],
                    40832u or 40842u or 40824u or 40834u => FafnirHurricaneShapes[3],
                    _ => null,
                };
                if (shape != null)
                {
                    fafnirHurricanes.Add((actor, shape, actor.Cast.Location with { Y = 0 }, Activation(actor), ++serial));
                    if (fafnirHurricanes.Count >= 4)
                        fafnirHurricanes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                return true;
            }
            case "Whirlwinds":
                if (aid == 39873u) fafnirBigWhirls.Add(actor);
                else if (aid == 39874u) fafnirSmallWhirls.Add(actor);
                return true;
            case "HurricaneWingRW" when aid == 40817u:
                fafnirHurricaneRwAct = Activation(actor, 2.7d);
                return true;
        }
        return false;
    }

    private bool FinishFafnir(BozjaActor actor, BozjaRule rule)
    {
        if (!IsFafnir)
            return false;
        switch (rule.Component)
        {
            case "Touchdown":
                if (fafnirTouchdown != null && ReferenceEquals(fafnirTouchdown.Source, actor))
                    fafnirTouchdown = null;
                return true;
            case "HurricaneWingAOE":
                for (var i = 0; i < fafnirHurricanes.Count; ++i)
                    if (ReferenceEquals(fafnirHurricanes[i].Source, actor))
                    {
                        fafnirHurricanes.RemoveAt(i);
                        break;
                    }
                return true;
            case "ArenaChange":
            case "DragonBreath":
            case "Whirlwinds":
            case "HurricaneWingRW":
                return true;
        }
        return false;
    }

    private static bool FafnirWhirlMoving(BozjaActor w)
        => w.Actor.Position.X != w.PrevPosition.X || w.Actor.Position.Z != w.PrevPosition.Z;

    private static bool FafnirWhirlCcw(BozjaActor w, Vector3 center)
    {
        var (s, c) = ((float, float))Math.SinCos(w.Actor.Rotation);
        var orthoRx = -c;
        var orthoRz = s;
        var dx = w.Actor.Position.X - center.X;
        var dz = w.Actor.Position.Z - center.Z;
        return orthoRx * dx + orthoRz * dz < 0f;
    }

    private IEnumerable<BozjaAoe> FafnirVisible(BozjaRule rule)
    {
        if (!IsFafnir)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChange" when fafnirStartAoe != null:
                yield return new(fafnirStartAoe, false);
                break;
            case "DragonBreath" when fafnirDragonBreath != null:
                yield return new(fafnirDragonBreath, false);
                break;
            case "Touchdown" when fafnirTouchdown != null && (fafnirDragonBreath == null || fafnirArenaMode != FafnirArenaMode.Fire):
                yield return new(fafnirTouchdown, false);
                break;
            case "HurricaneWingAOE" when fafnirHurricanes.Count != 0:
            {
                var h = fafnirHurricanes[0];
                yield return new(new(h.Generation, rule, h.Source, h.Origin, 0f, h.Activation) { ShapeOverride = h.Shape }, false);
                break;
            }
            case "Whirlwinds":
            {
                for (var i = 0; i < fafnirSmallWhirls.Count; ++i)
                {
                    var w = fafnirSmallWhirls[i];
                    var pos = DungeonEncounter.QuantizedDungeonPosition(w.Actor.Position);
                    if (!FafnirWhirlMoving(w))
                        yield return new(new(w.BirthOrder, rule, w, pos, 0f, default) { ShapeOverride = FafnirWhirlSmallCircle }, false);
                    else
                        yield return new(new(w.BirthOrder, rule, w, pos, w.Actor.Rotation, default) { ShapeOverride = FafnirWhirlSmallCapVis }, false);
                }
                const float a40 = 40f * (MathF.PI / 180f);
                for (var i = 0; i < fafnirBigWhirls.Count; ++i)
                {
                    var w = fafnirBigWhirls[i];
                    var pos = DungeonEncounter.QuantizedDungeonPosition(w.Actor.Position);
                    if (!FafnirWhirlMoving(w))
                        yield return new(new(w.BirthOrder, rule, w, pos, 0f, default) { ShapeOverride = FafnirWhirlBigCircle }, false);
                    else
                    {
                        var deg = FafnirWhirlCcw(w, Center) ? -a40 : a40;
                        yield return new(new(w.BirthOrder, rule, w, pos, 0f, default)
                        {
                            ShapeOverride = new JeunoArcCapsuleTemplate(pos, Center, deg, 9f),
                        }, false);
                    }
                }
                break;
            }
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> FafnirBalefulViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFafnir || !Active || rule.Component != "BalefulBreath")
            yield break;
        var anyOwn = fafnirBalefulStacks.Any(s => !s.Source.Actor.Dead && ReferenceEquals(s.Target, viewer));
        foreach (var (source, target, act, gen) in fafnirBalefulStacks)
        {
            if (source.Actor.Dead)
                continue;
            var sPos = source.Actor.Position;
            var tPos = target.Actor.Position;
            var rot = MathF.Atan2(tPos.X - sPos.X, tPos.Z - sPos.Z);
            var safe = ReferenceEquals(target, viewer) || !anyOwn;
            yield return (new(gen, rule, source, sPos with { Y = 0 }, rot, act) { ShapeOverride = FafnirBalefulRect }, safe);
        }
    }

    internal IEnumerable<(Vector3 Origin, float Radius)> FafnirSpikeViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFafnir || !Active || Primary is { Actor.Dead: true } || rule.Component != "SharpSpike")
            yield break;
        foreach (var (target, _, _) in fafnirSpikes)
            if (!ReferenceEquals(target, viewer))
                yield return (target.Actor.Position, 4f);
    }

    internal IEnumerable<BozjaActor> FafnirDrawEnemies()
    {
        if (Primary != null)
            yield return Primary;
        foreach (var a in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x41E9u))
            yield return a;
    }

    internal int? FafnirTargetPriority(ReplayActorState actor)
        => IsFafnir && Active ? actor.Oid switch
        {
            0x41E9u => 1,
            _ => null,
        } : null;

    private IEnumerable<BozjaHint> FafnirHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFafnir)
            yield break;
        switch (rule.Component)
        {
            case "BalefulBreath" when fafnirBalefulStacks.Count != 0:
            {
                var activeStacks = fafnirBalefulStacks.Where(s => !s.Source.Actor.Dead).ToList();
                if (activeStacks.Count == 0)
                    yield break;
                var isBaitTarget = activeStacks.Any(s => ReferenceEquals(s.Target, viewer));
                var isInShape = false;
                var isInExtra = false;
                foreach (var (source, target, _, _) in activeStacks)
                {
                    var sPos = source.Actor.Position;
                    var tPos = target.Actor.Position;
                    var rot = MathF.Atan2(tPos.X - sPos.X, tPos.Z - sPos.Z);
                    var hit = new BozjaZone("", "", default, FafnirBalefulRect, sPos with { Y = 0 }, rot).Distance(viewer.Actor.Position.X, viewer.Actor.Position.Z) <= 0f;
                    if (ReferenceEquals(target, viewer))
                        continue;
                    if (hit)
                    {
                        isInShape = true;
                        if (isBaitTarget)
                            isInExtra = true;
                    }
                }
                if (!isBaitTarget && !isInShape)
                    yield return new("Stack!");
                else if (isBaitTarget || isInShape)
                    yield return new("Stack!", true);
                if (isBaitTarget && isInExtra)
                    yield return new("GTFO from other stack!");
                break;
            }
            case "SharpSpike" when Primary is { Actor.Dead: false } && fafnirSpikes.Count != 0:
            {
                var ownBait = fafnirSpikes.Where(s => ReferenceEquals(s.Target, viewer)).ToList();
                if (ownBait.Count != 0 && Members().Any(m => !ReferenceEquals(m, viewer)
                    && DistanceSquared(m.Actor.Position, viewer.Actor.Position) <= 16f))
                    yield return new("Bait away from raid!");
                if (fafnirSpikes.Any(s => !ReferenceEquals(s.Target, viewer)
                    && DistanceSquared(viewer.Actor.Position, s.Target.Actor.Position) <= 16f))
                    yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> FafnirNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsFafnir)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChange" when fafnirStartAoe != null:
                yield return new($"fafnir/arena/{fafnirStartAoe.Generation}", rule.Component, fafnirStartAoe.Activation,
                    fafnirStartAoe.Shape, fafnirStartAoe.Origin, 0f);
                break;
            case "DragonBreath" when fafnirDragonBreath != null:
                yield return new($"fafnir/breath/{fafnirDragonBreath.Generation}", rule.Component, fafnirDragonBreath.Activation,
                    fafnirDragonBreath.Shape, fafnirDragonBreath.Origin, 0f);
                break;
            case "Touchdown" when fafnirTouchdown != null && (fafnirDragonBreath == null || fafnirArenaMode != FafnirArenaMode.Fire):
                yield return new($"fafnir/touchdown/{fafnirTouchdown.Generation}", rule.Component, fafnirTouchdown.Activation,
                    fafnirTouchdown.Shape, fafnirTouchdown.Origin, fafnirTouchdown.Rotation);
                break;
            case "HurricaneWingAOE" when fafnirHurricanes.Count != 0:
            {
                var h = fafnirHurricanes[0];
                yield return new($"fafnir/hurricane/{h.Generation}", rule.Component, h.Activation, h.Shape, h.Origin, 0f);
                break;
            }
            case "BalefulBreath":
            {
                var active = fafnirBalefulStacks.Where(s => !s.Source.Actor.Dead).ToList();
                if (active.Count == 0)
                    yield break;
                var isBaitTarget = active.Any(s => ReferenceEquals(s.Target, viewer));
                var nonTargets = new List<GeometryTemplate>();
                var nonTargetOrigins = new List<(Vector3 Origin, float Rot, DateTime Act)>();
                foreach (var (source, target, act, _) in active)
                {
                    var sPos = source.Actor.Position;
                    var tPos = target.Actor.Position;
                    var rot = MathF.Atan2(tPos.X - sPos.X, tPos.Z - sPos.Z);
                    if (!ReferenceEquals(target, viewer) && !isBaitTarget)
                    {
                        var tpl = new JeunoInvertedRectTemplate(sPos with { Y = 0 }, rot, 70f, 0f, 3f);
                        nonTargets.Add(tpl);
                        nonTargetOrigins.Add((sPos with { Y = 0 }, rot, act));
                    }
                    else if (!ReferenceEquals(target, viewer) && isBaitTarget)
                    {
                        yield return new($"fafnir/baleful/avoid/{target.Actor.Id}", rule.Component, act,
                            RayRectangleTemplate.Symmetric(12f, 70f), sPos with { Y = 0 }, rot);
                    }
                    else if (ReferenceEquals(target, viewer))
                    {
                        var buddies = Members().Where(a => !ReferenceEquals(a, viewer) && !active.Any(s => ReferenceEquals(s.Target, a)))
                            .Select(a => a.Actor.Position with { Y = 0 }).ToArray();
                        if (buddies.Length != 0)
                            yield return new("fafnir/baleful/join", rule.Component, act, null, Center, 0f, buddies, 2f);
                    }
                }
                if (nonTargets.Count == 1)
                    yield return new("fafnir/baleful/stack", rule.Component, nonTargetOrigins[0].Act, nonTargets[0],
                        nonTargetOrigins[0].Origin, nonTargetOrigins[0].Rot);
                else if (nonTargets.Count > 1)
                {
                    // Multi-bait: first inverted zone intersection fallback
                    for (var i = 0; i < nonTargets.Count; ++i)
                        yield return new($"fafnir/baleful/stack/{i}", rule.Component, nonTargetOrigins[0].Act, nonTargets[i],
                            nonTargetOrigins[i].Origin, nonTargetOrigins[i].Rot);
                }
                break;
            }
            case "SharpSpike" when Primary is { Actor.Dead: false } && fafnirSpikes.Count != 0:
            {
                var own = fafnirSpikes.FirstOrDefault(s => ReferenceEquals(s.Target, viewer));
                if (own.Target != null)
                {
                    var idx = 0;
                    foreach (var m in Members())
                        if (!ReferenceEquals(m, viewer))
                            yield return new($"fafnir/spike/avoid/{idx++}", rule.Component, own.Activation,
                                FafnirSharpSpikeCircle, m.Actor.Position with { Y = 0 }, 0f);
                }
                var j = 0;
                foreach (var (target, act, _) in fafnirSpikes)
                    if (!ReferenceEquals(target, viewer))
                        yield return new($"fafnir/spike/{j++}", rule.Component, act,
                            FafnirSharpSpikeCircle, target.Actor.Position with { Y = 0 }, 0f);
                break;
            }
            case "Whirlwinds":
            {
                if (fafnirBigWhirls.Count + fafnirSmallWhirls.Count == 0)
                    yield break;
                var t1 = Now.AddSeconds(1.1d);
                var t3 = Now.AddSeconds(3d);
                var tmax = DateTime.MaxValue;
                for (var i = 0; i < fafnirBigWhirls.Count; ++i)
                {
                    var w = fafnirBigWhirls[i];
                    var pos = w.Actor.Position with { Y = 0 };
                    if (FafnirWhirlMoving(w))
                    {
                        var mult = FafnirWhirlCcw(w, Center) ? -1f : 1f;
                        yield return new($"fafnir/whirl/big/15/{i}", rule.Component, t1,
                            new JeunoArcCapsuleTemplate(pos, Center, mult * 15f * MathConstants.DegToRad, 9f), pos, 0f);
                        yield return new($"fafnir/whirl/big/25/{i}", rule.Component, t3,
                            new JeunoArcCapsuleTemplate(pos, Center, mult * 25f * MathConstants.DegToRad, 9f), pos, 0f);
                        yield return new($"fafnir/whirl/big/40/{i}", rule.Component, tmax,
                            new JeunoArcCapsuleTemplate(pos, Center, mult * 40f * MathConstants.DegToRad, 9f), pos, 0f);
                    }
                    yield return new($"fafnir/whirl/big/obs/{i}", rule.Component, tmax,
                        FafnirWhirlBigObs, pos, 0f, Obstacle: true);
                }
                for (var i = 0; i < fafnirSmallWhirls.Count; ++i)
                {
                    var w = fafnirSmallWhirls[i];
                    var pos = w.Actor.Position with { Y = 0 };
                    var moving = FafnirWhirlMoving(w);
                    yield return new($"fafnir/whirl/small/obs/{i}", rule.Component, tmax,
                        FafnirWhirlSmallObs, pos, 0f, Obstacle: true);
                    yield return new($"fafnir/whirl/small/cap/{i}", rule.Component, t1,
                        FafnirWhirlSmallCapNav, pos, moving ? w.Actor.Rotation : w.Actor.Rotation + MathF.PI);
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> FafnirDamage(BozjaRule rule)
    {
        if (!IsFafnir)
            yield break;
        switch (rule.Component)
        {
            case "BalefulBreath":
            {
                var active = fafnirBalefulStacks.Where(s => !s.Source.Actor.Dead).ToList();
                if (active.Count == 0)
                    yield break;
                var first = active.Min(s => s.Activation);
                yield return new(ulong.MaxValue, first, "Share");
                break;
            }
            case "SharpSpike" when Primary is { Actor.Dead: false } && fafnirSpikes.Count != 0:
            {
                ulong mask = 0;
                foreach (var (target, _, _) in fafnirSpikes)
                {
                    var slot = ViewerSlot(target);
                    if (slot is >= 0 and < 64)
                        mask |= 1UL << slot;
                }
                if (mask != 0)
                    yield return new(mask, fafnirSpikes[0].Activation, "Raidwide");
                break;
            }
            case "HurricaneWingRW" when fafnirHurricaneRwAct != default:
                yield return new(PartyMask(_ => true), fafnirHurricaneRwAct, "Raidwide");
                break;
        }
    }
}
