using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsZeless => Definition.Key == "V14ZelessGah";
    internal bool HasZelessDrawing => IsZeless && Primary != null && !Completed;
    private readonly List<BozjaCast> zelessBorder = [], zelessFonts = [], zelessBalls = [], zelessPyres = [], zelessBaits = [];
    private readonly List<BozjaActor> zelessFontPortals = [], zelessBallPortals = [], zelessFireActors = [];
    private readonly Dictionary<uint, List<BozjaActor>> zelessEnemies = [];
    private BozjaCast? zelessGale, zelessWell, zelessWellAoe;
    private int zelessFontCount, zelessBallCount;
    private BozjaRule ZelessRule(string component) => Definition.Rules.Single(r => r.Component == component);
    private static Vector3 ZelessPoint(Vector3 position) => DungeonEncounter.QuantizedDungeonPosition(position) with { Y = 0 };
    private static Vector3 ZelessDirection(float rotation)
    {
        var rounded = ZelessRounded(rotation);
        var (sin, cos) = Math.SinCos(rounded);
        return new((float)sin, 0, (float)cos);
    }
    private static float ZelessRounded(float rotation)
        => MathF.Round(rotation * (180f / MathF.PI) / 90) * 90 * (MathF.PI / 180);

    private void ClearZeless()
    {
        zelessBorder.Clear(); zelessFonts.Clear(); zelessBalls.Clear(); zelessPyres.Clear(); zelessBaits.Clear();
        zelessFontPortals.Clear(); zelessBallPortals.Clear(); zelessFireActors.Clear(); zelessEnemies.Clear();
        zelessGale = zelessWell = zelessWellAoe = null;
        zelessFontCount = zelessBallCount = 0;
    }

    private List<BozjaActor> ZelessEnemies(uint oid)
        => zelessEnemies.TryGetValue(oid, out var list) ? list
            : zelessEnemies[oid] = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).ToList();

    private void BeginZelessRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "ArcaneFont") ZelessFontCreated(actor);
        if (rule.Component == "BallOfFire") ZelessBallCreated(actor);
        if (rule.Component is "InfernGale" or "InfernWellAOE" or "InfernWellPull" or "TrespassersPyre")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ZelessStatus(actor, status, true, rule.Component);
        if (rule.Component == "InfernGale")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (actor.Cast != null) Start(actor, rule);
    }

    private void ZelessCreated(BozjaActor actor)
    {
        if (!IsZeless) return;
        zelessEnemies.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        if (!Active) return;
        ZelessFontCreated(actor);
        ZelessBallCreated(actor);
    }

    private void ZelessDestroyed(BozjaActor actor)
    {
        if (IsZeless) zelessEnemies.GetValueOrDefault(actor.Actor.Oid)?.Remove(actor);
        // Created mechanics retain their own original actor references.
    }

    private BozjaCast ZelessObjectCast(BozjaActor actor, string component, GeometryTemplate shape, Vector3 origin, float rotation, double delay)
        => new(++serial, ZelessRule(component), actor, ZelessPoint(origin), rotation, Now.AddSeconds(delay)) { ShapeOverride = shape };

    private void ZelessFontCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x39B1)
        {
            var portals = ZelessEnemies(0x1EB761);
            zelessFonts.Add(ZelessObjectCast(actor, "ArcaneFont", RayRectangleTemplate.Symmetric(10, 100),
                actor.Actor.Position - 50 * ZelessDirection(actor.Actor.Rotation), actor.Actor.Rotation, portals.Count == 0 ? 10.1d : 12.8d));
        }
        else if (actor.Actor.Oid == 0x39AF) zelessFireActors.Add(actor);
        else if (actor.Actor.Oid == 0x1EB761)
        {
            if (zelessFonts.Count != 0 && zelessFireActors.Count != 0)
            {
                zelessFontPortals.Clear();
                return;
            }
            if (!TeleportZelessFont(actor, false)) zelessFontPortals.Add(actor);
        }
    }

    private bool TeleportZelessFont(BozjaActor portal, bool firstOnly)
    {
        if (zelessFonts.Count == 0) return false;
        var direction = ZelessDirection(zelessFonts[0].Rotation);
        var found = false;
        for (var i = 0; i < zelessFonts.Count; ++i)
        {
            var aoe = zelessFonts[i];
            if (aoe.Action != 0) continue;
            aoe = aoe with { Activation = Now.AddSeconds(12.5d) };
            var squared = DistanceSquared(aoe.Origin, portal.Actor.Position - 50 * direction);
            if (squared is > 99f and < 105f or < 1f)
            {
                aoe = aoe with { Origin = ZelessPoint(new(MathF.Round(aoe.Origin.X), 0,
                    MathF.Round(aoe.Origin.Z) + (squared < 10 ? 10 : -10))), Action = 1 };
                found = true;
            }
            zelessFonts[i] = aoe;
            if (found && firstOnly) break;
        }
        return found;
    }

    private void ZelessBallCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x39AF)
        {
            var portals = ZelessEnemies(0x1EB761);
            if (portals.Any(p => (int)(p.Actor.Rotation * (180f / MathF.PI)) is 0 or 180
                && DistanceSquared(p.Actor.Position, actor.Actor.Position) < 105)) return;
            zelessBalls.Add(ZelessObjectCast(actor, "BallOfFire", new CircleTemplate(12), actor.Actor.Position, 0,
                portals.Count == 0 ? 10.2d : 15.8f));
        }
        else if (actor.Actor.Oid == 0x1EB761)
        {
            var degrees = (int)(ZelessRounded(actor.Actor.Rotation) * (180f / MathF.PI));
            if (degrees is not 0 and not 180)
            {
                if (!TeleportZelessBall(actor, false)) zelessBallPortals.Add(actor);
            }
            else
            {
                var index = zelessBalls.FindIndex(a => DistanceSquared(a.Origin, actor.Actor.Position) < 105);
                if (index >= 0) zelessBalls.RemoveAt(index);
            }
        }
    }

    private bool TeleportZelessBall(BozjaActor portal, bool firstOnly)
    {
        var found = false;
        for (var i = 0; i < zelessBalls.Count; ++i)
        {
            var aoe = zelessBalls[i];
            if (!firstOnly) aoe = aoe with { Activation = Now.AddSeconds(12.5d) };
            if (DistanceSquared(aoe.Origin, portal.Actor.Position) < 105)
            {
                aoe = aoe with { Origin = ZelessPoint(new(MathF.Round(aoe.Origin.X) == 284 ? 294 : 284, 0, portal.Actor.Position.Z)),
                    Activation = Now.AddSeconds(12.5d) };
                found = true;
            }
            zelessBalls[i] = aoe;
            if (found && firstOnly) break;
        }
        return found;
    }

    private void UpdateZeless()
    {
        if (!IsZeless || !Active) return;
        if (zelessFontPortals.Count != 0 && ZelessEnemies(0x39AF).Count != 0) zelessFontPortals.Clear();
        for (var i = zelessFontPortals.Count - 1; i >= 0; --i)
            if (TeleportZelessFont(zelessFontPortals[i], true)) zelessFontPortals.RemoveAt(i);
        for (var i = zelessBallPortals.Count - 1; i >= 0; --i)
            if (TeleportZelessBall(zelessBallPortals[i], true)) zelessBallPortals.RemoveAt(i);
        zelessBaits.RemoveAll(b => b.Source.Actor.Dead || b.Source.Destroyed || b.Target!.Actor.Dead);
    }

    private bool StartZeless(BozjaActor actor, BozjaRule rule)
    {
        if (!IsZeless) return false;
        var spell = actor.Cast!;
        if (rule.Component == "ArenaChange" && SampleRadius > 20)
        {
            zelessBorder.Clear();
            zelessBorder.Add(new(++serial, rule, actor, Center, 0, Activation(actor, .8d))
                { ShapeOverride = new ZelessBorderTemplate(Center) });
        }
        if (rule.Component == "BallOfFire" && spell.ActionId is 29858 or 29863)
            for (var i = 0; i < zelessBalls.Count; ++i)
                zelessBalls[i] = zelessBalls[i] with { Activation = Now.AddSeconds(spell.ActionId == 29858 ? 16.5d : 18.7d) };
        if (rule.Component == "FiresteelFracture" && Actors.GetValueOrDefault(spell.TargetId) is { } target)
            zelessBaits.Add(new(++serial, rule, actor, default, 0, Activation(actor))
                { Target = target, ShapeOverride = new FanTemplate(50, MathF.PI / 2) });
        return rule.Kind == BozjaRuleKind.CastCounter;
    }

    private bool FinishZeless(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsZeless) return false;
        if (rule.Component == "ArcaneFont")
        {
            if (spell.ActionId == 29839) { zelessFireActors.Remove(actor); zelessFontPortals.Clear(); }
            if (spell.ActionId == 29861 && ++zelessFontCount == zelessFonts.Count)
            {
                zelessFontCount = 0; zelessFonts.Clear();
            }
        }
        if (rule.Component == "BallOfFire")
        {
            if (spell.ActionId == 29839 && (++zelessBallCount & 3) == 0) zelessBalls.Clear();
            if (spell.ActionId == 29861) zelessBallPortals.Clear();
        }
        if (rule.Component == "InfernWellAOE" && spell.ActionId == 29866) zelessWellAoe = null;
        return rule.Kind == BozjaRuleKind.CastCounter;
    }

    private void ZelessStatus(BozjaActor actor, ReplayStatus status, bool gain, string? component = null)
    {
        if (!IsZeless || !Active || status.Id != 2397) return;
        BozjaCast Cast(string name, double delay, GeometryTemplate? shape = null)
            => new(++serial, ZelessRule(name), actor, ZelessPoint(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(delay))
                { ShapeOverride = shape };
        if (gain && status.Param == 0x1CA && component is null or "InfernGale") zelessGale = Cast("InfernGale", 5.6d);
        if (gain && status.Param == 0x1CB)
        {
            if (component is null or "InfernWellAOE") zelessWellAoe = Cast("InfernWellAOE", 9.1d, new CircleTemplate(8)) with { Rotation = 0 };
            if (component is null or "InfernWellPull") zelessWell = Cast("InfernWellPull", 7.6d);
        }
        if (component is null or "TrespassersPyre")
        {
            if (gain && status.Param == 0x1C1) zelessPyres.Add(Cast("TrespassersPyre", 7.7d, RayRectangleTemplate.Symmetric(2, 100)));
            if (!gain && status.Param == 0x1F3) zelessPyres.Clear();
        }
    }

    private void ZelessEffect(BozjaActor actor, uint action)
    {
        if (!IsZeless || !Active) return;
        if (action == 29859) zelessGale = null;
        if (action == 29864) zelessWell = null;
        if (action == 29868)
        {
            var index = zelessBaits.FindIndex(b => b.Source.Actor.Id == actor.Actor.Id);
            if (index >= 0) zelessBaits.RemoveAt(index);
        }
    }

    private void ZelessMap(byte index, uint state)
    {
        if (!IsZeless || !Active || index != 0x14 || state != 0x80004) return;
        Arena = new RectangleGeometry(Center, 0, 30, 40);
        zelessBorder.Clear();
    }

    private void ZelessAnimation(BozjaActor actor, uint state)
    {
        if (!IsZeless || !Active || actor.Actor.Oid != 0x1EB761 || state is not (0x400080 or 0x1000200)) return;
        var activation = Now.AddSeconds(12.5d);
        for (var i = 0; i < zelessBalls.Count; ++i) zelessBalls[i] = zelessBalls[i] with { Activation = activation };
        var rotation = ZelessRounded(actor.Actor.Rotation) + (state == 0x400080 ? -90 : 90) * (MathF.PI / 180);
        var (sin, cos) = Math.SinCos(rotation);
        var offset = new Vector3((float)sin, 0, (float)cos);
        zelessBalls.Add(ZelessObjectCast(actor, "BallOfFire", new CircleTemplate(12), actor.Actor.Position + 10 * offset, 0, 12.5d));
    }
}
