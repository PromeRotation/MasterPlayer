using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsUltimaOmega => Definition == UltimaOmegaCatalog.Definition;
    internal bool HasUltimaOmegaDrawing => IsUltimaOmega && !Completed && Primary != null;

    private static readonly Vector3 UltimaArenaCenter1 = new(800f, 0f, 800f);
    private static readonly Vector3 UltimaArenaCenter2 = new(735f, 0f, 800f);
    private static readonly IGeometryShape UltimaDefaultArena = new RectangleGeometry(UltimaArenaCenter1, 0f, 40f, 47f);
    private static readonly GeometryTemplate UltimaOmegaBlasterCone = new FanTemplate(50f, 180f * (MathF.PI / 180f));
    private static readonly GeometryTemplate UltimaEnergyRayShort = RayRectangleTemplate.Symmetric(16f, 40f);
    private static readonly GeometryTemplate UltimaEnergyRayLong = RayRectangleTemplate.Symmetric(20f, 48f);
    private static readonly GeometryTemplate UltimaSiegeRect = RayRectangleTemplate.Symmetric(10f, 48f);
    private static readonly GeometryTemplate UltimaSiegeSafeRect = RayRectangleTemplate.Symmetric(4f, 47f);
    private static readonly GeometryTemplate UltimaSiegeGoalRect = new RectangleTemplate(4f, 47f);
    private static readonly GeometryTemplate UltimaSurfaceMissileRect = RayRectangleTemplate.Symmetric(20f, 12f);
    private static readonly GeometryTemplate UltimaGuidedCircle = new CircleTemplate(6f);

    private static readonly (Vector3 InitialPos, int[] Indices)[] UltimaRayInitialMap =
    [
        (new(755f, 0f, 816f), [0, 1]),
        (new(755f, 0f, 800f), [2, 3]),
        (new(820f, 0f, 784f), [4]),
        (new(820f, 0f, 816f), [5]),
        (new(755f, 0f, 784f), [6, 7]),
    ];

    private static readonly (Vector3 FirstReflect, int AngleFirstIdx, Vector3 SecondReflect, int AngleSecondIdx)[] UltimaRayReflectMap =
    [
        (new(725f, 0f, 816f), 2, new(725f, 0f, 784f), 3),
        (new(745f, 0f, 816f), 2, new(745f, 0f, 800f), 0),
        (new(745f, 0f, 800f), 1, new(745f, 0f, 816f), 0),
        (new(725f, 0f, 800f), 2, new(725f, 0f, 784f), 3),
        (new(810f, 0f, 784f), 1, default, 0),
        (new(810f, 0f, 816f), 2, default, 0),
        (new(745f, 0f, 784f), 1, new(745f, 0f, 816f), 0),
        (new(725f, 0f, 784f), 1, new(725f, 0f, 800f), 3),
    ];

    private static readonly float[] UltimaCardinalsRad =
    [
        -90.004f * (MathF.PI / 180f),
        -0.003f * (MathF.PI / 180f),
        180f * (MathF.PI / 180f),
        89.999f * (MathF.PI / 180f),
    ];

    private BozjaActor? ultimaOmegaActor;
    private float ultimaSampleRadius = 23.5f;
    private IGeometryShape? ultimaCurrentArena1Bounds;
    private Vector3 ultimaCurrentArena1Center;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Generation)> ultimaOmegaBlasters = [];
    private readonly List<BozjaCast> ultimaEnergyRays = [];
    private readonly List<BozjaCast> ultimaSiegeAoes = [];
    private bool ultimaSiegeHintActive;
    private DateTime ultimaSiegeHintActivation;
    private BozjaCast? ultimaTractorBeam;
    private readonly List<BozjaCast> ultimaSurfaceMissiles = [];
    private DateTime ultimaProjectionActivation;
    private readonly List<(BozjaActor Source, BozjaActor Target, Vector3 Offset, DateTime Activation, long Generation)> ultimaTrajectoryBaits = [];

    private BozjaRule UltimaRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private void ClearUltimaOmega()
    {
        ultimaOmegaActor = null;
        ultimaSampleRadius = 23.5f;
        ultimaCurrentArena1Bounds = null;
        ultimaCurrentArena1Center = default;
        if (IsUltimaOmega)
        {
            Arena = UltimaDefaultArena;
            Center = UltimaArenaCenter1;
        }
        ultimaOmegaBlasters.Clear();
        ultimaEnergyRays.Clear();
        ultimaSiegeAoes.Clear();
        ultimaSiegeHintActive = false;
        ultimaSiegeHintActivation = default;
        ultimaTractorBeam = null;
        ultimaSurfaceMissiles.Clear();
        ultimaProjectionActivation = default;
        ultimaTrajectoryBaits.Clear();
    }

    private void UltimaMap(byte index, uint state)
    {
        if (!IsUltimaOmega || !Active)
            return;
        switch (index)
        {
            case 0x19:
                switch (state)
                {
                    case 0x00020001u:
                        SetStage(0);
                        ultimaSiegeHintActivation = Now.AddSeconds(20.5d);
                        ultimaSiegeHintActive = true;
                        break;
                    case 0x00080004u:
                        Arena = new RectangleGeometry(UltimaArenaCenter2, 0f, 40f, 47f);
                        Center = UltimaArenaCenter2;
                        ultimaSampleRadius = 23.5f;
                        ultimaSiegeHintActive = false;
                        break;
                }
                break;
            case 0x18:
                switch (state)
                {
                    case 0x00020001u: SetStage(1); break;
                    case 0x00200010u: SetStage(2); break;
                    case 0x00800040u: SetStage(3); break;
                    case 0x02000100u: ultimaSiegeAoes.Clear(); break;
                }
                break;
        }

        void SetStage(int stage)
        {
            var halfW = 20f - 5f * stage;
            var c = UltimaArenaCenter1 - new Vector3(5f * stage, 0f, 0f);
            ultimaCurrentArena1Center = c;
            ultimaCurrentArena1Bounds = new RectangleGeometry(c, 0f, halfW * 2f, 47f);
            Arena = ultimaCurrentArena1Bounds;
            Center = c;
            ultimaSampleRadius = MathF.Max(halfW, 23.5f);
            if (ultimaSiegeAoes.Count != 0)
                ultimaSiegeAoes.RemoveAt(0);
        }
    }

    internal void UpdateUltimaArenaForViewer(BozjaActor? viewer)
    {
        if (!IsUltimaOmega || ultimaCurrentArena1Bounds == null || viewer == null)
            return;
        var posX = viewer.Actor.Position.X;
        var curBounds = ReferenceEquals(Arena, ultimaCurrentArena1Bounds);
        if (posX > 780f && !curBounds)
        {
            Arena = ultimaCurrentArena1Bounds;
            Center = ultimaCurrentArena1Center;
        }
        else if (posX < 780f && curBounds)
        {
            Arena = new RectangleGeometry(UltimaArenaCenter2, 0f, 40f, 47f);
            Center = UltimaArenaCenter2;
        }
    }

    private void UltimaIcon(BozjaActor actor, uint icon)
    {
        if (!IsUltimaOmega || !Active)
            return;
        switch (icon)
        {
            case 616:
            {
                var delay = ultimaSurfaceMissiles.Count switch
                {
                    < 4 => 10.1d,
                    < 8 => 9.2d,
                    _ => 8.2d,
                };
                var rot = actor.Actor.Rotation;
                var roundedRot = MathF.Round(rot * (180f / MathF.PI)) * (MathF.PI / 180f);
                var origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position - 6f * WindurstArenaHelper.Direction(roundedRot));
                ultimaSurfaceMissiles.Add(new(++serial, UltimaRule("SurfaceMissile"), actor, origin, rot, Now.AddSeconds(delay))
                {
                    ShapeOverride = UltimaSurfaceMissileRect,
                });
                break;
            }
            case 617 when Primary != null:
                AddBait(new(5f, 0f, 0f));
                break;
            case 618 when Primary != null:
                AddBait(new(-5f, 0f, 0f));
                break;
            case 619 when Primary != null:
                AddBait(new(0f, 0f, 5f));
                break;
            case 620 when Primary != null:
                AddBait(new(0f, 0f, -5f));
                break;
        }

        void AddBait(Vector3 offset)
            => ultimaTrajectoryBaits.Add((Primary!, actor, offset, ultimaProjectionActivation, ++serial));
    }

    private bool StartUltimaOmega(BozjaActor actor, BozjaRule rule)
    {
        if (!IsUltimaOmega)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        var castRot = spell.Rotation ?? actor.Actor.Rotation;
        switch (rule.Component)
        {
            case "OmegaBlaster":
            {
                var activation = Activation(actor);
                ultimaOmegaBlasters.Add((spell.Location, castRot, activation, ++serial));
                if (ultimaOmegaBlasters.Count > 1)
                {
                    if (ultimaOmegaBlasters[0].Activation > ultimaOmegaBlasters[1].Activation)
                        (ultimaOmegaBlasters[0], ultimaOmegaBlasters[1]) = (ultimaOmegaBlasters[1], ultimaOmegaBlasters[0]);
                    var second = ultimaOmegaBlasters[1];
                    ultimaOmegaBlasters[1] = second with { Origin = second.Origin + 5f * WindurstArenaHelper.Direction(second.Rotation) };
                }
                return true;
            }
            case "EnergyRay" when aid == 44338:
            {
                AddRay(UltimaEnergyRayShort, DungeonEncounter.QuantizedDungeonPosition(spell.Location), castRot, 0d);
                var screens = Actors.Values.Where(a => a.Actor.Oid is 0x1EBE8B or 0x1EBE8C && !a.Destroyed).ToArray();
                if (screens.Length == 0)
                    return true;
                var pos = actor.Actor.Position;
                for (var i = 0; i < UltimaRayInitialMap.Length; ++i)
                {
                    ref readonly var init = ref UltimaRayInitialMap[i];
                    if (pos.X != init.InitialPos.X || pos.Z != init.InitialPos.Z)
                        continue;
                    foreach (var idx in init.Indices)
                    {
                        ref readonly var entry = ref UltimaRayReflectMap[idx];
                        foreach (var scr in screens)
                        {
                            if (scr.Actor.Position.X == entry.FirstReflect.X && scr.Actor.Position.Z == entry.FirstReflect.Z)
                            {
                                AddRay(UltimaEnergyRayLong, DungeonEncounter.QuantizedDungeonPosition(entry.FirstReflect),
                                    UltimaCardinalsRad[entry.AngleFirstIdx], 0.7d);
                                if (entry.SecondReflect != default)
                                    AddRay(UltimaEnergyRayShort, DungeonEncounter.QuantizedDungeonPosition(entry.SecondReflect),
                                        UltimaCardinalsRad[entry.AngleSecondIdx], 1.2d);
                                return true;
                            }
                        }
                    }
                }
                return true;
            }
            case "CitadelSiege" when aid == 44312:
                ultimaSiegeAoes.Add(new(++serial, rule, actor, spell.Location, castRot, Activation(actor))
                {
                    ShapeOverride = UltimaSiegeRect,
                });
                return true;
            case "TractorBeam" when aid == 45190:
                ultimaTractorBeam = new(++serial, rule, actor, spell.Location, castRot, Activation(actor));
                return true;
            case "SurfaceMissile":
                return true;
            case "TrajectoryProjection" when aid == 44323:
                ultimaProjectionActivation = Activation(actor, 9.8d);
                return true;
            case "TrajectoryProjection" when aid == 44324:
                ultimaTrajectoryBaits.Clear();
                return false;
        }
        return false;

        void AddRay(GeometryTemplate shape, Vector3 loc, float rot, double delay)
            => ultimaEnergyRays.Add(new(++serial, rule, actor, loc, rot, Activation(actor, delay)) { ShapeOverride = shape });
    }

    private bool FinishUltimaOmega(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsUltimaOmega)
            return false;
        switch (rule.Component)
        {
            case "OmegaBlaster":
                if (ultimaOmegaBlasters.Count > 0)
                {
                    ultimaOmegaBlasters.RemoveAt(0);
                    if (ultimaOmegaBlasters.Count == 1)
                    {
                        var first = ultimaOmegaBlasters[0];
                        ultimaOmegaBlasters[0] = first with { Origin = first.Origin - 5f * WindurstArenaHelper.Direction(first.Rotation) };
                    }
                }
                return true;
            case "EnergyRay":
            case "CitadelSiege":
            case "TrajectoryProjection":
                return true;
            case "TractorBeam" when spell.ActionId == 45190:
                if (ultimaTractorBeam != null && ReferenceEquals(ultimaTractorBeam.Source, actor))
                    ultimaTractorBeam = null;
                return true;
            case "SurfaceMissile" when spell.ActionId == 45174:
                if (ultimaSurfaceMissiles.Count != 0)
                    ultimaSurfaceMissiles.RemoveAt(0);
                return true;
        }
        return false;
    }

    private void UltimaEffect(uint action)
    {
        if (!IsUltimaOmega || !Active)
            return;
        if (action is 44338 or 44300 or 44301 or 44298 or 44299 && ultimaEnergyRays.Count != 0)
            ultimaEnergyRays.RemoveAt(0);
    }

    private void UpdateUltimaOmega()
    {
        if (!IsUltimaOmega)
            return;
        ultimaOmegaActor ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x4918);
        for (var i = ultimaTrajectoryBaits.Count - 1; i >= 0; --i)
            if (ultimaTrajectoryBaits[i].Target.Actor.Dead)
                ultimaTrajectoryBaits.RemoveAt(i);
    }

    private IEnumerable<BozjaAoe> UltimaVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsUltimaOmega)
            yield break;
        switch (rule.Component)
        {
            case "OmegaBlaster":
                foreach (var b in ultimaOmegaBlasters)
                    yield return new(new(b.Generation, rule, Primary!, b.Origin, b.Rotation, b.Activation) { ShapeOverride = UltimaOmegaBlasterCone }, false);
                break;
            case "EnergyRay":
                foreach (var c in ultimaEnergyRays)
                    yield return new(c, false);
                break;
            case "CitadelSiege":
                foreach (var c in ultimaSiegeAoes)
                    yield return new(c, false);
                break;
            case "CitadelSiegeHint" when ultimaSiegeHintActive && viewer != null && viewer.Actor.Position.X > 780f:
                yield return new(new(-1, rule, Primary!, new(782f, 0f, 776.5f), 0f, ultimaSiegeHintActivation)
                {
                    ShapeOverride = UltimaSiegeSafeRect,
                }, false, SafeColor: true);
                break;
            case "SurfaceMissile":
            {
                var max = Math.Min(4, ultimaSurfaceMissiles.Count);
                for (var i = 0; i < max; ++i)
                    yield return new(ultimaSurfaceMissiles[i], false);
                break;
            }
        }
    }

    internal IEnumerable<(Vector3 Origin, float Radius, bool Filled)> UltimaTrajectoryOutlines(BozjaRule rule)
    {
        if (!IsUltimaOmega || !Active || rule.Component != "TrajectoryProjection" || Primary is { Actor.Dead: true })
            yield break;
        foreach (var (_, target, offset, _, _) in ultimaTrajectoryBaits)
            yield return (target.Actor.Position + offset, 6f, false);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> UltimaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsUltimaOmega || rule.Component != "TractorBeam" || ultimaTractorBeam == null || WindImmune(viewer, ultimaTractorBeam.Activation))
            yield break;
        var origin = viewer.Actor.Position;
        var backAngle = ultimaTractorBeam.Rotation + 180f * MathConstants.DegToRad;
        var dir = new Vector3(MathF.Sin(backAngle), 0f, MathF.Cos(backAngle));
        var fwdX = MathF.Sin(ultimaTractorBeam.Rotation);
        var fwdZ = MathF.Cos(ultimaTractorBeam.Rotation);
        var perpX = fwdZ;
        var perpZ = -fwdX;
        var relX = origin.X - ultimaTractorBeam.Origin.X;
        var relZ = origin.Z - ultimaTractorBeam.Origin.Z;
        var perpLen = MathF.Sqrt(perpX * perpX + perpZ * perpZ);
        var perpDist = Math.Abs((relX * perpZ - relZ * perpX) / perpLen);
        var distance = Math.Min(25f, perpDist - (-5f));
        if (distance <= 0f)
            yield break;
        yield return (origin, origin + distance * dir);
    }

    private IEnumerable<BozjaHint> UltimaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsUltimaOmega)
            yield break;
        switch (rule.Component)
        {
            case "CitadelSiegeHint" when ultimaSiegeHintActive && viewer.Actor.Position.X > 780f:
                yield return new("Go towards edge to escape platform!", false);
                break;
            case "TractorBeam" when ultimaTractorBeam != null && !WindImmune(viewer, ultimaTractorBeam.Activation):
                if (UltimaMovements(viewer, rule).Any(m => MathF.Abs(m.To.X - Center.X) > 19f || MathF.Abs(m.To.Z - Center.Z) > 23.5f))
                    yield return new("About to be knocked into danger!");
                break;
            case "TrajectoryProjection" when Primary is { Actor.Dead: false }:
            {
                var own = ultimaTrajectoryBaits.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m =>
                    !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, b.Target.Actor.Position + b.Offset) <= 36f));
                var other = ultimaTrajectoryBaits.Any(b => !ReferenceEquals(b.Target, viewer) &&
                    DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position + b.Offset) <= 36f);
                if (own) yield return new("Bait away from raid!");
                if (other) yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> UltimaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsUltimaOmega)
            yield break;
        switch (rule.Component)
        {
            case "OmegaBlaster":
                foreach (var b in ultimaOmegaBlasters)
                    yield return new($"ultima/blaster/{b.Generation}", rule.Component, b.Activation, UltimaOmegaBlasterCone, b.Origin, b.Rotation);
                break;
            case "EnergyRay":
                foreach (var c in ultimaEnergyRays)
                    yield return new($"ultima/ray/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "CitadelSiegeHint" when ultimaSiegeHintActive && viewer.Actor.Position.X > 780f:
                yield return new("ultima/siegegoal", rule.Component, default, UltimaSiegeGoalRect, new(782f, 0f, 800f), 0f, Goal: true, GoalPriority: 99);
                break;
            case "TractorBeam" when ultimaTractorBeam != null && !WindImmune(viewer, ultimaTractorBeam.Activation):
            {
                var dir = -25f * WindurstArenaHelper.Direction(ultimaTractorBeam.Rotation);
                yield return new($"ultima/tractor/{ultimaTractorBeam.Generation}", rule.Component, ultimaTractorBeam.Activation,
                    new SanDoriaRectKnockbackTemplate(Center, dir, 19f, 23.5f), Center, 0f);
                break;
            }
            case "SurfaceMissile":
            {
                var max = Math.Min(4, ultimaSurfaceMissiles.Count);
                for (var i = 0; i < max; ++i)
                {
                    var m = ultimaSurfaceMissiles[i];
                    yield return new($"ultima/surface/{m.Generation}", rule.Component, m.Activation, m.Shape, m.Origin, m.Rotation);
                }
                break;
            }
            case "TrajectoryProjection" when Primary is { Actor.Dead: false }:
                foreach (var (_, target, offset, act, gen) in ultimaTrajectoryBaits)
                {
                    if (!ReferenceEquals(target, viewer))
                        yield return new($"ultima/traj/{gen}", rule.Component, act, UltimaGuidedCircle, target.Actor.Position + offset, 0f);
                    else
                        foreach (var m in Members())
                            if (!ReferenceEquals(m, viewer))
                                yield return new($"ultima/traj/own/{gen}/{m.BirthOrder}", rule.Component, act,
                                    UltimaGuidedCircle, m.Actor.Position - offset, 0f);
                }
                break;
        }
    }

    internal IEnumerable<BozjaActor> UltimaEnemies()
    {
        if (Primary != null && Primary.Actor.Targetable)
            yield return Primary;
        if (ultimaOmegaActor != null && ultimaOmegaActor.Actor.Targetable)
            yield return ultimaOmegaActor;
    }
}
