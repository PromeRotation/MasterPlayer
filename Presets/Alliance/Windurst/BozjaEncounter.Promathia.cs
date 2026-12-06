using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsPromathia => Definition == PromathiaCatalog.Definition;
    internal bool HasPromathiaDrawing => IsPromathia && !Completed && Primary != null;

    private static readonly Vector3 PromathiaDefaultCenter = new(-820f, 0f, -820f);
    private static readonly IGeometryShape PromathiaDefaultArena = new CircleGeometry(PromathiaDefaultCenter, 25f);
    private static readonly GeometryTemplate PromathiaWheelCircle = new CircleTemplate(13f);
    private static readonly GeometryTemplate PromathiaBastionDonut = new DonutTemplate(8f, 50f);
    private static readonly GeometryTemplate PromathiaCometCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate PromathiaWindsRect = RayRectangleTemplate.Symmetric(6f, 16f);
    private static readonly GeometryTemplate PromathiaSeedCircle = new CircleTemplate(10f);
    private static readonly (Vector3 Origin, float Rotation)[] PromathiaPlatforms =
    [
        (new(-820f, 0f, -807f), 0f),
        (new(-808.724f, 0f, -826.5f), 120f * (MathF.PI / 180f)),
        (new(-831.258f, 0f, -826.5f), -120f * (MathF.PI / 180f)),
    ];
    private static readonly GeometryTemplate PromathiaPlatformSquare = new RectangleTemplate(13f, 13f);

    private float promathiaRadius = 25f;
    private bool promathiaCustomArena;
    private ClipperPolygon? promathiaArenaPoly;
    private bool promathiaWheelOn;
    private bool promathiaBastionOn;
    private bool promathiaGenesisCasting;
    private readonly List<BozjaCast> promathiaComets = [];
    private readonly List<BozjaCast> promathiaMeteors = [];

    private sealed class PromathiaWindsSeq(Vector3 origin, float rotation, float increment, DateTime nextActivation, int remaining)
    {
        public readonly Vector3 Origin = origin;
        public float Rotation = rotation;
        public readonly float Increment = increment;
        public DateTime NextActivation = nextActivation;
        public int Remaining = remaining;
    }

    private BozjaActor? promathiaWindsCaster;
    private readonly List<PromathiaWindsSeq> promathiaWindsSeqs = [];
    private readonly List<BozjaAoe> promathiaWindsAoes = [];
    private int promathiaWindsVersion;
    private int promathiaWindsLastVersion = -1;
    private int promathiaWindsLastCount = -1;

    private readonly List<(BozjaActor Source, Vector3 Origin, float Distance, DateTime Activation, WindurstSafeWall[] Walls)> promathiaSeeds = [];

    private BozjaRule PromathiaRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float PromathiaExtraCastTime(uint actionId) => actionId switch
    {
        50318 or 50319 or 50321 or 50322 or 50333 => 1f,
        50326 or 50327 => .8f,
        50330 or 50352 => .6f,
        50334 => 1.5f,
        50337 or 50339 or 50343 => .5f,
        50694 => 2f,
        _ => 0f,
    };

    private void ClearPromathia()
    {
        promathiaRadius = 25f;
        promathiaCustomArena = false;
        promathiaArenaPoly = null;
        promathiaWheelOn = false;
        promathiaBastionOn = false;
        promathiaGenesisCasting = false;
        promathiaComets.Clear();
        promathiaMeteors.Clear();
        promathiaWindsCaster = null;
        promathiaWindsSeqs.Clear();
        promathiaWindsAoes.Clear();
        promathiaWindsVersion = 0;
        promathiaWindsLastVersion = promathiaWindsLastCount = -1;
        promathiaSeeds.Clear();
    }

    private void PromathiaIcon(BozjaActor actor, uint icon)
    {
        if (!IsPromathia || !Active)
            return;
        switch (icon)
        {
            case 344:
                promathiaComets.Add(new(++serial, PromathiaRule("Comet"), actor, actor.Actor.Position, 0f, Now.AddSeconds(4d))
                {
                    Target = actor,
                    ShapeOverride = PromathiaCometCircle,
                });
                break;
            case 466:
                promathiaMeteors.Add(new(++serial, PromathiaRule("Meteor"), actor, actor.Actor.Position, 0f, Now.AddSeconds(5d))
                {
                    Target = actor,
                    ShapeOverride = PromathiaCometCircle,
                });
                break;
            case 690:
                promathiaWindsCaster = actor;
                promathiaWindsSeqs.Add(new(actor.Actor.Position, actor.Actor.Rotation, 30f * (MathF.PI / 180f),
                    Now.AddSeconds(4.5d), 4));
                break;
            case 689:
                promathiaWindsCaster = actor;
                promathiaWindsSeqs.Add(new(actor.Actor.Position, actor.Actor.Rotation, -30f * (MathF.PI / 180f),
                    Now.AddSeconds(4.5d), 4));
                break;
        }
    }

    private void PromathiaMap(byte index, uint state)
    {
        if (!IsPromathia || !Active || index != 0x0C || state != 0x00080004u)
            return;
        promathiaCustomArena = false;
        promathiaArenaPoly = null;
        promathiaRadius = 25f;
        Center = PromathiaDefaultCenter;
        Arena = PromathiaDefaultArena;
    }

    private void PromathiaRenderFlags(BozjaActor actor, int? renderFlags)
    {
        if (!IsPromathia || !Active || promathiaWindsCaster == null
            || actor.Actor.Id != promathiaWindsCaster.Actor.Id || renderFlags != 16384)
            return;
        promathiaWindsSeqs.Clear();
        ++promathiaWindsVersion;
    }

    private float PromathiaPlatformOrientation(Vector3 p)
    {
        if (p.Z > Center.Z) return 0f;
        if (p.X < Center.X) return -120f * (MathF.PI / 180f);
        return 120f * (MathF.PI / 180f);
    }

    private bool StartPromathia(BozjaActor actor, BozjaRule rule)
    {
        if (!IsPromathia)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "WheelofImpregnability" when aid == 50321:
                promathiaWheelOn = true;
                return true;
            case "BastionOfTwilight" when aid == 50322:
                promathiaBastionOn = true;
                return true;
            case "FalseGenesis" when aid == 50343:
                promathiaGenesisCasting = true;
                return true;
            case "ArenaChanges":
                return true;
            case "EmptySeed" when aid == 50349:
            {
                var firstCornerDir = PromathiaPlatformOrientation(actor.Actor.Position) + 45f * (MathF.PI / 180f);
                var walls = new WindurstSafeWall[8];
                const float dist = 3.5f;
                for (var i = 0; i < 4; ++i)
                {
                    var z = i * 2;
                    var angle = firstCornerDir + i * 90f * (MathF.PI / 180f);
                    var corner = actor.Actor.Position + WindurstArenaHelper.Direction(angle) * 8.9f;
                    var end1 = corner + WindurstArenaHelper.Direction(angle + 225f * (MathF.PI / 180f)) * dist;
                    var end2 = corner + WindurstArenaHelper.Direction(angle - 225f * (MathF.PI / 180f)) * dist;
                    walls[z] = new(corner, end1);
                    walls[z + 1] = new(corner, end2);
                }
                promathiaSeeds.Add((actor, spell.Location, 10f, Activation(actor), walls));
                return true;
            }
        }
        return false;
    }

    private bool FinishPromathia(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsPromathia)
            return false;
        switch (rule.Component)
        {
            case "WheelofImpregnability":
            case "BastionOfTwilight":
                return true;
            case "FalseGenesis" when spell.ActionId == 50343:
                promathiaGenesisCasting = false;
                return true;
            case "ArenaChanges" when spell.ActionId == 50343:
            {
                var unions = PromathiaPlatforms
                    .Select(p => WindurstArenaHelper.RotatedRectContour(p.Origin, 6.5f, 6.5f, p.Rotation))
                    .ToArray();
                var poly = ClipperPolygon.Difference(unions, [], out var center, out _, out _, out var radius);
                promathiaCustomArena = true;
                promathiaArenaPoly = poly;
                promathiaRadius = radius > 0f ? radius : 25f;
                Center = center;
                Arena = poly.ToArenaGeometry(center);
                return true;
            }
            case "EmptySeed" when spell.ActionId == 50349:
                promathiaSeeds.RemoveAll(s => s.Source.Actor.Id == actor.Actor.Id);
                return true;
        }
        return false;
    }

    private void PromathiaFinishExtra(ReplayCast spell)
    {
        if (!IsPromathia || !Active)
            return;
        if (spell.ActionId is 50340 or 50341)
            promathiaComets.Clear();
    }

    private void PromathiaEffect(uint action, ulong target)
    {
        if (!IsPromathia || !Active)
            return;
        switch (action)
        {
            case 50323:
                promathiaWheelOn = false;
                break;
            case 50324:
                promathiaBastionOn = false;
                break;
            case 50338:
                RemoveSpread(promathiaComets, target);
                break;
            case 50341:
                RemoveSpread(promathiaMeteors, target);
                break;
            case 50353 or 50354:
                ++promathiaWindsVersion;
                if (promathiaWindsSeqs.Count > 0)
                {
                    var s = promathiaWindsSeqs[0];
                    if (--s.Remaining <= 0)
                        promathiaWindsSeqs.RemoveAt(0);
                    else
                    {
                        s.Rotation += s.Increment;
                        s.NextActivation = Now.AddSeconds(1.4d);
                    }
                }
                break;
        }

        static void RemoveSpread(List<BozjaCast> list, ulong targetId)
        {
            var idx = list.FindIndex(s => s.Target!.Actor.Id == targetId);
            if (idx >= 0) list.RemoveAt(idx);
            else list.Clear();
        }
    }

    private void UpdatePromathia()
    {
        if (!IsPromathia)
            return;
        if (promathiaWindsLastCount == promathiaWindsSeqs.Count && promathiaWindsLastVersion == promathiaWindsVersion)
            return;
        promathiaWindsLastCount = promathiaWindsSeqs.Count;
        promathiaWindsLastVersion = promathiaWindsVersion;
        promathiaWindsAoes.Clear();
        if (promathiaWindsSeqs.Count == 0)
            return;
        var rule = PromathiaRule("WindsOfPromyvion");
        foreach (var s in promathiaWindsSeqs)
        {
            var remaining = s.Remaining;
            var num = Math.Min(remaining, 2);
            var rot = s.Rotation;
            var nextAct = s.NextActivation;
            var time = nextAct > Now ? nextAct : Now;
            for (var i = 1; i < num; ++i)
            {
                rot += s.Increment;
                time = time.AddSeconds(1.4d);
                promathiaWindsAoes.Add(new(new(++serial, rule, Primary!, s.Origin, rot, time)
                {
                    ShapeOverride = PromathiaWindsRect,
                }, false));
            }
            if (remaining != 0)
                promathiaWindsAoes.Add(new(new(++serial, rule, Primary!, s.Origin, s.Rotation, nextAct)
                {
                    ShapeOverride = PromathiaWindsRect,
                }, remaining > 1));
        }
    }

    private IEnumerable<BozjaAoe> PromathiaVisible(BozjaRule rule)
    {
        if (!IsPromathia)
            yield break;
        switch (rule.Component)
        {
            case "WheelofImpregnability" when promathiaWheelOn && Primary != null:
                yield return new(new(-1, rule, Primary, Primary.Actor.Position, 0f, Now.AddSeconds(10.5d))
                {
                    ShapeOverride = PromathiaWheelCircle,
                }, false, true);
                break;
            case "BastionOfTwilight" when promathiaBastionOn && Primary != null:
                yield return new(new(-2, rule, Primary, Primary.Actor.Position, 0f, Now.AddSeconds(10.5d))
                {
                    ShapeOverride = PromathiaBastionDonut,
                }, false, true);
                break;
            case "WindsOfPromyvion":
                foreach (var aoe in promathiaWindsAoes)
                    yield return aoe;
                break;
        }
    }

    internal IEnumerable<(Vector3 Origin, float Rotation)> PromathiaFalseGenesisPlatforms(BozjaRule rule)
    {
        if (!IsPromathia || !Active || !promathiaGenesisCasting || rule.Component != "FalseGenesis")
            yield break;
        foreach (var p in PromathiaPlatforms)
            yield return p;
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> PromathiaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPromathia || !Active || rule.Component != "EmptySeed")
            yield break;
        var from = viewer.Actor.Position with { Y = 0f };
        foreach (var seed in promathiaSeeds)
        {
            if (WindImmune(viewer, seed.Activation))
                continue;
            if (!DungeonSourceGeometry.Contains(PromathiaSeedCircle, seed.Origin, 0f, from))
                continue;
            var delta = from - seed.Origin;
            if (delta == Vector3.Zero)
                continue;
            var dir = Vector3.Normalize(delta);
            var hit = WindurstKnockbackHelper.ResolveSafeWallMovement(from, dir, seed.Distance,
                viewer.Actor.HitboxRadius, seed.Walls, IntersectPromathiaArena);
            yield return hit;
            from = hit.To;
        }
    }

    private float IntersectPromathiaArena(Vector3 origin, Vector3 dir)
    {
        if (promathiaCustomArena && promathiaArenaPoly != null)
            return promathiaArenaPoly.Raycast(origin.X - Center.X, origin.Z - Center.Z, dir.X, dir.Z);
        return WindurstArenaHelper.IntersectCircleBounds(origin - Center, dir, promathiaRadius);
    }

    internal Vector3? PromathiaProjectedMarker(Vector3 from, Vector3 to)
    {
        if (Arena.Contains(to, 0f))
            return to;
        var delta = to - from;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (length <= 0f)
            return null;
        var dir = delta / length;
        var ray = IntersectPromathiaArena(from, dir);
        return ray <= length ? from + ray * dir : to;
    }

    internal IEnumerable<BozjaActor> PromathiaDrawEnemies()
    {
        if (!HasPromathiaDrawing)
            yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
            yield return Primary;
        foreach (var add in Actors.Values.Where(a => a.Actor.Oid == 0x4DF0 && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            yield return add;
    }

    private int? PromathiaTargetPriority(ReplayActorState actor)
        => actor.Oid is 0x4DEE or 0x4DF0 ? 0 : null;

    private IEnumerable<BozjaHint> PromathiaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPromathia)
            yield break;
        switch (rule.Component)
        {
            case "Comet":
                foreach (var h in UniformSpreadHints(viewer, promathiaComets, 6f))
                    yield return h;
                break;
            case "Meteor":
                foreach (var h in UniformSpreadHints(viewer, promathiaMeteors, 6f))
                    yield return h;
                break;
            case "FalseGenesis" when promathiaGenesisCasting:
            {
                var pos = viewer.Actor.Position;
                bool InPlatform((Vector3 Origin, float Rotation) plat)
                    => DungeonSourceGeometry.Contains(PromathiaPlatformSquare, plat.Origin, plat.Rotation, pos);
                if (!InPlatform(PromathiaPlatforms[0]) || InPlatform(PromathiaPlatforms[1]) || InPlatform(PromathiaPlatforms[2]))
                    yield return new("Move to platform spawn!");
                break;
            }
            case "EmptySeed":
                if (promathiaSeeds.Count != 0 && PromathiaMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<BozjaZone> PromathiaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPromathia)
            yield break;
        switch (rule.Component)
        {
            case "WheelofImpregnability" when promathiaWheelOn && Primary != null:
                yield return new("promathia/wheel", rule.Component, Now.AddSeconds(10.5d),
                    PromathiaWheelCircle, Primary.Actor.Position, 0f);
                break;
            case "BastionOfTwilight" when promathiaBastionOn && Primary != null:
                yield return new("promathia/bastion", rule.Component, Now.AddSeconds(10.5d),
                    PromathiaBastionDonut, Primary.Actor.Position, 0f);
                break;
            case "Comet":
                foreach (var z in UniformSpreadNavigation(viewer, "promathia/comet", rule, promathiaComets, 6f))
                    yield return z;
                break;
            case "Meteor":
                foreach (var z in UniformSpreadNavigation(viewer, "promathia/meteor", rule, promathiaMeteors, 6f))
                    yield return z;
                break;
            case "WindsOfPromyvion":
                foreach (var aoe in promathiaWindsAoes)
                    yield return new($"promathia/winds/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "EmptySeed":
            {
                var viewerPos = viewer.Actor.Position;
                for (var i = 0; i < promathiaSeeds.Count; ++i)
                {
                    var source = promathiaSeeds[i].Origin;
                    if (MathF.Sqrt(DistanceSquared(viewerPos, source)) < 9f)
                    {
                        var firstCornerDir = PromathiaPlatformOrientation(source) + 45f * (MathF.PI / 180f);
                        var corner = source + WindurstArenaHelper.Direction(firstCornerDir) * 9f;
                        yield return new($"promathia/seed/{i}", rule.Component, default,
                            new WindurstInvertedConeTemplate(corner, 5f, firstCornerDir + MathF.PI, 22.5f * (MathF.PI / 180f)),
                            corner, 0f);
                    }
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> PromathiaDamage(BozjaRule rule)
    {
        if (!IsPromathia)
            yield break;
        switch (rule.Component)
        {
            case "Comet" when promathiaComets.Count != 0:
            {
                ulong mask = 0;
                foreach (var s in promathiaComets)
                    if (Party.FirstOrDefault(p => p.EntityId == s.Target!.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, promathiaComets[0].Activation, "Raidwide");
                break;
            }
            case "Meteor" when promathiaMeteors.Count != 0:
            {
                ulong mask = 0;
                foreach (var s in promathiaMeteors)
                    if (Party.FirstOrDefault(p => p.EntityId == s.Target!.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, promathiaMeteors[0].Activation, "Raidwide");
                break;
            }
        }
    }
}
