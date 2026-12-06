using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsShantoto => Definition == ShantotoCatalog.Definition;
    internal bool HasShantotoDrawing => IsShantoto && !Completed && Primary != null;

    private static readonly Vector3 ShantotoDefaultCenter = new(0f, 0f, -720f);
    private static readonly IGeometryShape ShantotoDefaultArena = new RectangleGeometry(ShantotoDefaultCenter, 0f, 48f, 60f);
    private static readonly GeometryTemplate ShantotoTankCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate ShantotoDoorwayDonut = new DonutTemplate(6f, 70f);

    private float shantotoRadius = 30f;
    private BozjaActor? shantotoTankSource, shantotoTankTarget;
    private DateTime shantotoTankActivation;
    private readonly List<(Vector3 Position, float Rotation)> shantotoCutoffs = [];
    private ClipperPolygon? shantotoArenaPoly;
    private readonly List<BozjaCast> shantotoDoorways = [];
    private readonly List<WindurstSafeWall> shantotoAeroWalls = [];
    private readonly List<(int Slot, float AngleDegrees, DateTime Activation)> shantotoAeroKbs = [];

    private BozjaRule ShantotoRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float ShantotoExtraCastTime(uint actionId) => actionId switch
    {
        50210 => .8f,
        50213 => 1f,
        _ => 0f,
    };

    private void ClearShantoto()
    {
        shantotoRadius = 30f;
        shantotoTankSource = shantotoTankTarget = null;
        shantotoTankActivation = default;
        shantotoCutoffs.Clear();
        shantotoArenaPoly = null;
        shantotoDoorways.Clear();
        shantotoAeroWalls.Clear();
        shantotoAeroKbs.Clear();
    }

    private void ShantotoTether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!IsShantoto || !Active || tether.Id is not (383 or 384))
            return;
        if (tether.Id == 384)
        {
            if (shantotoDoorways.Count == 0)
                shantotoDoorways.Add(new(++serial, ShantotoRule("DiagrammaticDoorway"), source, source.Actor.Position, 0f, Now.AddSeconds(10.1f))
                {
                    ShapeOverride = ShantotoDoorwayDonut,
                });
            if (Actors.GetValueOrDefault(tether.Target) is { } targetActor)
                shantotoDoorways.Add(new(++serial, ShantotoRule("DiagrammaticDoorway"), source, targetActor.Actor.Position, 0f,
                    shantotoDoorways[^1].Activation.AddSeconds(3.1f))
                {
                    ShapeOverride = ShantotoDoorwayDonut,
                });
        }
        else if (Actors.GetValueOrDefault(tether.Target) is { } targetActor && shantotoDoorways.Count > 0)
        {
            shantotoDoorways.Add(new(++serial, ShantotoRule("DiagrammaticDoorway"), source, targetActor.Actor.Position, 0f,
                shantotoDoorways[^1].Activation.AddSeconds(3.1f))
            {
                ShapeOverride = ShantotoDoorwayDonut,
            });
        }
    }

    private void ShantotoStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsShantoto || !Active || status.Id is not (5398 or 5399))
            return;
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (slot < 0)
            return;
        if (gain)
        {
            var angleDeg = status.Id == 5399 ? 90f : 270f;
            shantotoAeroKbs.Add((slot, angleDeg, status.ExpiresAt));
        }
        else
        {
            shantotoAeroKbs.Clear();
        }
    }

    private bool StartShantoto(BozjaActor actor, BozjaRule rule)
    {
        if (!IsShantoto)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Vidohunir" when aid == 50214:
                shantotoTankSource = actor;
                shantotoTankTarget = Actors.GetValueOrDefault(spell.TargetId);
                shantotoTankActivation = Activation(actor);
                return true;
            case "SuperiorStoneIIArena" when aid == 50194:
                shantotoCutoffs.Add((actor.Actor.Position, actor.Actor.Rotation));
                return true;
            case "SuperiorStoneIIArena":
                return true;
            case "AeroDynamics" when aid == 50194:
            {
                var forward = WindurstArenaHelper.Direction(actor.Actor.Rotation);
                var right90 = WindurstArenaHelper.Direction(MathF.PI * .5f);
                var left = actor.Actor.Position + forward + right90 * 6.5f;
                var leftBack = left + forward * 24f;
                shantotoAeroWalls.Add(new(left, leftBack));
                var right = actor.Actor.Position + forward - right90 * 6.5f;
                var rightBack = right + forward * 24f;
                shantotoAeroWalls.Add(new(right, rightBack));
                return true;
            }
            case "AeroDynamics" when aid == 50195:
                shantotoAeroWalls.Clear();
                return true;
        }
        return false;
    }

    private bool FinishShantoto(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsShantoto)
            return false;
        switch (rule.Component)
        {
            case "Vidohunir" when ReferenceEquals(actor, shantotoTankSource):
                shantotoTankSource = shantotoTankTarget = null;
                return true;
            case "SuperiorStoneIIArena" when spell.ActionId == 50193:
            {
                var baseContour = WindurstArenaHelper.RotatedRectContour(ShantotoDefaultCenter, 24f, 30f, 0f);
                var cuts = new List<Vector2[]>(shantotoCutoffs.Count);
                foreach (var c in shantotoCutoffs)
                {
                    var pos = c.Position + WindurstArenaHelper.Direction(c.Rotation) * 10.5f;
                    cuts.Add(WindurstArenaHelper.RotatedRectContour(pos, 6.1f, 10.5f, c.Rotation));
                }
                var poly = ClipperPolygon.Difference([baseContour], cuts, out var newCenter, out _, out _, out var radius);
                shantotoArenaPoly = poly;
                shantotoRadius = radius > 0f ? radius : 30f;
                Arena = poly.ToArenaGeometry(newCenter);
                return true;
            }
            case "SuperiorStoneIIArena" when spell.ActionId == 50196:
                shantotoArenaPoly = null;
                shantotoRadius = 30f;
                Arena = ShantotoDefaultArena;
                shantotoCutoffs.Clear();
                return true;
            case "SuperiorStoneIIArena":
            case "AeroDynamics":
                return true;
        }
        return false;
    }

    private void ShantotoEffect(uint action)
    {
        if (!IsShantoto || !Active)
            return;
        if (action is 50201 or 50202 && shantotoDoorways.Count > 0)
            shantotoDoorways.RemoveAt(0);
    }

    private IEnumerable<BozjaAoe> ShantotoVisible(BozjaRule rule)
    {
        if (!IsShantoto)
            yield break;
        if (rule.Component == "DiagrammaticDoorway" && shantotoDoorways.Count > 0)
            yield return new(shantotoDoorways[0], false, true);
    }

    internal BozjaCast? ShantotoTankArea(BozjaRule rule)
    {
        if (!IsShantoto || !Active || rule.Component != "Vidohunir"
            || shantotoTankSource == null || shantotoTankTarget == null)
            return null;
        return new(-1, rule, shantotoTankSource, shantotoTankTarget.Actor.Position, 0f, shantotoTankActivation)
        {
            Target = shantotoTankTarget,
            ShapeOverride = ShantotoTankCircle,
        };
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ShantotoMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShantoto || !Active || rule.Component != "AeroDynamics" || shantotoAeroKbs.Count == 0)
            yield break;
        var slot = ViewerSlot(viewer);
        var idx = shantotoAeroKbs.FindIndex(k => k.Slot == slot);
        if (idx < 0)
            yield break;
        var kb = shantotoAeroKbs[idx];
        if (WindImmune(viewer, kb.Activation))
            yield break;
        var dir = WindurstArenaHelper.Direction(kb.AngleDegrees * (MathF.PI / 180f));
        var from = viewer.Actor.Position with { Y = 0f };
        yield return WindurstKnockbackHelper.ResolveSafeWallMovement(from, dir, 40f, viewer.Actor.HitboxRadius,
            shantotoAeroWalls, IntersectShantotoArena);
    }

    private float IntersectShantotoArena(Vector3 origin, Vector3 dir)
    {
        if (shantotoArenaPoly != null)
            return shantotoArenaPoly.Raycast(origin.X - Center.X, origin.Z - Center.Z, dir.X, dir.Z);
        return WindurstArenaHelper.IntersectRectBounds(origin - ShantotoDefaultCenter, dir, 24f, 30f);
    }

    internal Vector3? ShantotoProjectedMarker(Vector3 from, Vector3 to)
    {
        if (Arena.Contains(to, 0f))
            return to;
        var delta = to - from;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (length <= 0f)
            return null;
        var dir = delta / length;
        var ray = IntersectShantotoArena(from, dir);
        return ray <= length ? from + ray * dir : to;
    }

    private IEnumerable<BozjaHint> ShantotoHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShantoto)
            yield break;
        switch (rule.Component)
        {
            case "Vidohunir" when ShantotoTankArea(rule) is { Target: { } tankTarget } tankArea:
            {
                bool Inside(BozjaActor a) => tankArea.Contains(a.Actor.Position);
                if (ReferenceEquals(viewer, tankTarget))
                    yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p =>
                        !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
                else if (AlthykTank(viewer))
                    yield return new("Stack with tank!", !Inside(viewer));
                else
                    yield return new("GTFO from tank!", Inside(viewer));
                break;
            }
            case "AeroDynamics":
                if (ShantotoMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<BozjaZone> ShantotoNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShantoto)
            yield break;
        switch (rule.Component)
        {
            case "DiagrammaticDoorway" when shantotoDoorways.Count > 0:
                yield return new($"shantoto/doorway/{shantotoDoorways[0].Generation}", rule.Component,
                    shantotoDoorways[0].Activation, shantotoDoorways[0].Shape, shantotoDoorways[0].Origin, 0f);
                break;
            case "Vidohunir" when ShantotoTankArea(rule) is { Target: { } tankTarget }:
                if (!ReferenceEquals(viewer, tankTarget))
                {
                    if (AlthykTank(viewer))
                        yield return new("shantoto/vidohunir/join", rule.Component, shantotoTankActivation,
                            null, default, 0f, Join: [tankTarget.Actor.Position], JoinRadius: 5f);
                    else
                        yield return new("shantoto/vidohunir/avoid", rule.Component, shantotoTankActivation,
                            ShantotoTankCircle, tankTarget.Actor.Position, 0f);
                }
                else
                {
                    foreach (var member in Members().Where(m => !ReferenceEquals(m, tankTarget) && !AlthykTank(m)))
                        yield return new($"shantoto/vidohunir/own/{member.BirthOrder}", rule.Component, shantotoTankActivation,
                            ShantotoTankCircle, member.Actor.Position, 0f);
                }
                break;
            case "AeroDynamics" when shantotoAeroKbs.Count > 0 && shantotoAeroWalls.Count > 0:
            {
                var slot = ViewerSlot(viewer);
                if (slot >= 0 && slot < shantotoAeroKbs.Count)
                {
                    var kb = shantotoAeroKbs[slot];
                    if (!WindImmune(viewer, Now))
                    {
                        var dir = WindurstArenaHelper.Direction(kb.AngleDegrees * (MathF.PI / 180f));
                        yield return new($"shantoto/aero/{slot}", rule.Component, Now,
                            new WindurstSafeWallKnockbackTemplate(Center, dir, shantotoAeroWalls.ToArray(), 60f),
                            Center, 0f);
                    }
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> ShantotoDamage(BozjaRule rule)
    {
        if (!IsShantoto || rule.Component != "Vidohunir" || shantotoTankSource == null)
            yield break;
        ulong mask = 0;
        foreach (var (slot, member) in AlthykMembers())
            if (AlthykTank(member))
                mask |= 1UL << slot;
        if (mask != 0)
            yield return new(mask, shantotoTankActivation, "Tankbuster");
    }
}
