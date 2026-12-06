using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRokkonShishio => Definition.Key == RokkonShishioCatalog.KEY;
    internal bool HasShishioDrawing => IsRokkonShishio && Primary != null && !Completed;
    private readonly List<BozjaAoe> shishioBursts = [], shishioRokujo = [];
    private readonly List<BozjaActor> shishioClouds = [];
    private List<BozjaActor>? shishioGhosts;
    private BozjaCast? shishioBorder, shishioFocus, shishioFocusCache;
    private bool shishioGhostStarted;
    private int shishioGhostCasts;
    internal bool ShishioGhostOutput => shishioGhostStarted && shishioGhostCasts != 20;
    private BozjaRule ShishioRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearShishio()
    {
        shishioBursts.Clear();
        shishioRokujo.Clear();
        shishioClouds.Clear();
        shishioGhosts = null;
        shishioBorder = shishioFocus = shishioFocusCache = null;
        shishioGhostStarted = false;
        shishioGhostCasts = 0;
    }

    private void BeginShishioRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "Levinburst") ShishioBurstCreated(actor);
        if (rule.Component == "Rokujo" && actor.Actor.Oid == 0x3F41) shishioClouds.Add(actor);
        if (actor.Cast != null) Start(actor, rule);
    }

    private void ShishioCreated(BozjaActor actor)
    {
        if (!IsRokkonShishio) return;
        if (actor.Actor.Oid == 0x3F47) shishioGhosts?.Add(actor);
        if (!Active) return;
        if (actor.Actor.Oid == 0x3F41) shishioClouds.Add(actor);
        ShishioBurstCreated(actor);
    }

    private void ShishioBurstCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x3F42)
            shishioBursts.Add(new(new(++serial, ShishioRule("Levinburst"), actor,
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position) with { Y = 0 },
                actor.Actor.Rotation, Now.AddSeconds(6.9d)) { ShapeOverride = new RectangleTemplate(40, 10) }, false));
    }

    private void ShishioDestroyed(BozjaActor actor)
    {
        if (!IsRokkonShishio) return;
        shishioClouds.Remove(actor);
        shishioGhosts?.Remove(actor);
    }

    private List<BozjaActor> ShishioGhosts
        => shishioGhosts ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F47).ToList();

    private bool StartShishio(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRokkonShishio) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(double delay = 0) => new(++serial, rule, actor, spell.Location with { Y = 0 },
            spell.Rotation ?? actor.Actor.Rotation, Activation(actor, delay));
        switch (rule.Component)
        {
            case "ArenaChange":
                shishioBorder = Cast(.7d) with { Origin = Center, Rotation = 0, ShapeOverride = new DonutTemplate(20, 28) };
                return true;
            case "FocusedTremorYokiUzu":
                shishioFocusCache = shishioFocus;
                shishioFocus = Cast() with { Rotation = 0, ShapeOverride = new DonutTemplate(23, 40) };
                return true;
            case "Reisho2":
                if (spell.ActionId == 34604) shishioGhostStarted = true;
                return true;
            case "Rokujo":
                if (spell.ActionId is 33757 or 34725) ShishioPropagate(actor, rule, spell.ActionId == 33757);
                else if (spell.ActionId == 34726)
                    foreach (var cloud in shishioClouds)
                        shishioRokujo.Add(new(Cast(7.1d) with
                        {
                            Origin = DungeonEncounter.QuantizedDungeonPosition(cloud.Actor.Position) with { Y = 0 },
                            Rotation = 0, ShapeOverride = new CircleTemplate(23),
                        }, false));
                return true;
            case "Levinburst":
            case "SplittingCry":
                return true;
            default:
                return false;
        }
    }

    private void ShishioPropagate(BozjaActor actor, BozjaRule rule, bool once)
    {
        var radius = once ? 8f : 12f;
        var position = actor.Actor.Position;
        var rotation = actor.Cast!.Rotation ?? actor.Actor.Rotation;
        var (sin, cos) = Math.SinCos(rotation);
        var dx = (float)sin;
        var dz = (float)cos;
        BozjaAoe Aoe(BozjaActor cloud, double delay) => new(new(++serial, rule, actor,
            DungeonEncounter.QuantizedDungeonPosition(cloud.Actor.Position) with { Y = 0 }, 0, Activation(actor, delay))
            { ShapeOverride = new CircleTemplate(radius) }, false);
        for (var i = shishioClouds.Count - 1; i >= 0; --i)
        {
            var delta = shishioClouds[i].Actor.Position - position;
            var along = delta.X * dx + delta.Z * dz;
            var side = delta.X * dz - delta.Z * dx;
            if (along is >= -30 and <= 30 && side is >= -7 and <= 7)
            {
                shishioRokujo.Add(Aoe(shishioClouds[i], once ? 1d : 1.6d));
                shishioClouds.RemoveAt(i);
            }
        }
        while (shishioClouds.Count != 0)
        {
            var added = new List<BozjaAoe>();
            for (var i = shishioClouds.Count - 1; i >= 0; --i)
            {
                var count = shishioRokujo.Count;
                for (var j = Math.Max(count - 2, 0); j < count; ++j)
                {
                    if (!(DistanceSquared(shishioRokujo[j].Cast.Origin, shishioClouds[i].Actor.Position) <= radius * radius)) continue;
                    added.Add(Aoe(shishioClouds[i], once ? 1d + Math.Ceiling(count / 2d) : 3.1d));
                    shishioClouds.RemoveAt(i);
                    break;
                }
            }
            if (added.Count == 0) break;
            shishioRokujo.AddRange(added);
        }
    }

    private bool FinishShishio(BozjaRule rule, ReplayCast spell)
    {
        if (!IsRokkonShishio) return false;
        if (rule.Component == "FocusedTremorYokiUzu" && spell.ActionId == 33772)
        {
            shishioFocus = shishioFocusCache;
            shishioFocusCache = null;
        }
        if (rule.Component == "Rokujo" && shishioRokujo.Count != 0 && spell.ActionId is 33758 or 33759 or 33760)
            shishioRokujo.RemoveAt(0);
        return rule.Kind == BozjaRuleKind.CastCounter || rule.Component == "SplittingCry";
    }

    private void ShishioEffect(BozjaActor actor, uint action)
    {
        if (!IsRokkonShishio || !Active) return;
        if (action == 33767) shishioBursts.Clear();
        if (action == 33754) shishioClouds.Remove(actor);
        if (action == 33778) ++shishioGhostCasts;
        else if (action == 33780) { shishioGhostStarted = false; shishioGhostCasts = 0; }
        if (action == 33782)
        {
            var first = SeekerBaits.FindIndex(b => b.Rule.Component == "SplittingCry");
            if (first >= 0) SeekerBaits.RemoveAt(first);
        }
    }

    private void ShishioIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (IsRokkonShishio && Active && icon == 471 && Primary != null)
            SeekerBaits.Add(new(++serial, ShishioRule("SplittingCry"), Primary, Actors.GetValueOrDefault(target) ?? actor,
                0, Now.AddSeconds(5d)));
    }

    private void UpdateShishio()
    {
        if (IsRokkonShishio && Active)
            SeekerBaits.RemoveAll(b => b.Rule.Component == "SplittingCry" && b.Target.Actor.Dead);
    }

    private void ShishioMap(byte index, uint state)
    {
        if (!IsRokkonShishio || !Active) return;
        if (index == 0x64)
        {
            if (state == 0x00020001)
            {
                Arena = RokkonShishioArena.Circle();
                Center = Arena.Position;
                shishioBorder = null;
            }
            else if (state == 0x00080004)
            {
                Center = Definition.Center;
                Arena = new RectangleGeometry(Center, 0, 40, 40);
            }
        }
        if (state == 0x00020001)
        {
            var (offset, rotation) = index switch
            {
                0x67 => (new Vector3(-20, 0, 0), 90f),
                0x65 => (new Vector3(20, 0, 0), -90f),
                0x66 => (new Vector3(0, 0, -20), 0f),
                0x68 => (new Vector3(0, 0, 20), 180f),
                _ => (default(Vector3), 0f),
            };
            shishioFocus = index is >= 0x65 and <= 0x68 && Primary != null
                ? new(++serial, ShishioRule("FocusedTremorYokiUzu"), Primary, Center + offset, rotation * (MathF.PI / 180), default)
                    { ShapeOverride = RayRectangleTemplate.Symmetric(40, 30) }
                : null;
        }
        else if (state == 0x00080004 && index is >= 0x65 and <= 0x68) shishioFocus = null;
    }

    private IEnumerable<BozjaAoe> ShishioVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsRokkonShishio) yield break;
        if (rule.Component == "ArenaChange" && shishioBorder is { } border) yield return new(border, false);
        if (rule.Component == "FocusedTremorYokiUzu" && shishioFocus is { } focus)
        {
            if (focus.Shape is RayRectangleTemplate)
            {
                var expire = viewer?.Statuses.FirstOrDefault(s => s?.Id == 567)?.ExpiresAt ?? DateTime.MaxValue;
                shishioFocus = focus = focus with { Activation = expire };
            }
            yield return new(focus, false, SafeColor: focus.Shape is DonutTemplate);
        }
        if (rule.Component == "Levinburst")
            foreach (var aoe in shishioBursts) yield return aoe;
        if (rule.Component == "Rokujo")
        {
            if (shishioRokujo.Count > 2)
                for (var i = 0; i < 2; ++i) shishioRokujo[i] = shishioRokujo[i] with { Danger = true };
            foreach (var aoe in shishioRokujo.Take(6)) yield return aoe;
        }
        if (rule.Component == "Reisho2")
            foreach (var ghost in ShishioGhosts)
                yield return new(new(ghost.BirthOrder, rule, ghost, ghost.Actor.Position with { Y = 0 }, ghost.Actor.Rotation, default)
                    { ShapeOverride = new BozjaCapsuleTemplate(6, 10) }, false);
    }

    private IEnumerable<BozjaZone> ShishioNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonShishio) yield break;
        foreach (var aoe in ShishioVisible(viewer, rule))
        {
            var cast = aoe.Cast;
            if (rule.Component == "Reisho2")
            {
                if (!ShishioGhostOutput) continue;
                foreach (var (length, delay) in new[] { (5f, 1.1d), (10f, 3d), (20f, 10d), (30f, double.PositiveInfinity) })
                    yield return new($"shishio/ghost/{cast.Generation}/{length}", rule.Component,
                        double.IsPositiveInfinity(delay) ? DateTime.MaxValue : Now.AddSeconds(delay),
                        new BozjaCapsuleTemplate(6, length), cast.Origin, cast.Rotation);
                yield return new($"shishio/ghost/{cast.Generation}/obstacle", rule.Component, default,
                    new CircleTemplate(6), cast.Origin, 0, Obstacle: true);
            }
            else
                yield return new($"shishio/{rule.Component}/{cast.Generation}", rule.Component, cast.Activation,
                    rule.Component == "FocusedTremorYokiUzu" && cast.Shape is DonutTemplate
                        ? new MerchantSwordInvertedTemplate(cast.Shape, cast.Origin, 0) : cast.Shape, cast.Origin, cast.Rotation);
        }
    }

    private IEnumerable<BozjaHint> ShishioHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsRokkonShishio && rule.Component == "FocusedTremorYokiUzu"
            && shishioFocus is { Shape: DonutTemplate } focus && !focus.Contains(viewer.Actor.Position))
            yield return new("Go into quicksand to avoid AOE!");
    }

    internal bool ShishioSprintIntent(BozjaActor viewer)
        => IsRokkonShishio && Active && shishioFocus?.Shape is DonutTemplate
            && ((viewer.Statuses.FirstOrDefault(s => s?.Id == 567)?.ExpiresAt ?? DateTime.MaxValue) - Now).TotalSeconds <= 8d;
}
