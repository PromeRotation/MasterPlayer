using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsGladiator => Definition.Key == "V13Gladiator";
    internal bool HasGladiatorDrawing => IsGladiator && Primary != null && !Completed;
    internal SuperiorFlightVoidzone GladiatorWind { get; } = new(31222, 0x3AEC, 4, .3d, includeAllGrounds: true);
    private readonly Dictionary<uint, List<BozjaActor>> gladiatorEnemies = [];
    private readonly List<(BozjaCast Cast, int Stage)>[] gladiatorRings = [[], [], []];
    private readonly List<BozjaAoe>[] gladiatorRingViews = [[], [], []];
    private readonly int[] gladiatorRingVersion = new int[3], gladiatorRingPublished = new int[3];
    private readonly List<BozjaAoe> gladiatorRush = [], gladiatorSilverViews = [];
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> gladiatorSilvers = [];
    private readonly BozjaSight gladiatorSight = new();
    private BozjaCast? gladiatorUpdraft;
    private DateTime gladiatorUpdraftActivation = DateTime.MaxValue;
    private bool gladiatorUpdraftActive, gladiatorUpdraftInverted;
    private int gladiatorSilverCount, gladiatorSilverVersion, gladiatorSilverSize;
    private BozjaRule GladiatorRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private void ClearGladiator()
    {
        GladiatorWind.Clear(); gladiatorEnemies.Clear();
        foreach (var list in gladiatorRings) list.Clear();
        foreach (var list in gladiatorRingViews) list.Clear();
        Array.Clear(gladiatorRingVersion); Array.Clear(gladiatorRingPublished);
        gladiatorRush.Clear(); gladiatorSilvers.Clear(); gladiatorSilverViews.Clear();
        gladiatorSight.Casters.Clear(); gladiatorSight.Safezones.Clear(); gladiatorSight.Origin = null;
        gladiatorUpdraft = null; gladiatorUpdraftActivation = DateTime.MaxValue;
        gladiatorUpdraftActive = gladiatorUpdraftInverted = false;
        gladiatorSilverCount = gladiatorSilverVersion = gladiatorSilverSize = 0;
    }

    private List<BozjaActor> GladiatorEnemies(uint oid)
    {
        if (!gladiatorEnemies.TryGetValue(oid, out var list))
            gladiatorEnemies[oid] = list = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).ToList();
        return list;
    }

    private void GladiatorCreated(BozjaActor actor)
    {
        if (!IsGladiator) return;
        gladiatorEnemies.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        GladiatorWind.Created(actor);
    }

    private void GladiatorDestroyed(BozjaActor actor)
    {
        if (!IsGladiator) return;
        gladiatorEnemies.GetValueOrDefault(actor.Actor.Oid)?.Remove(actor);
        GladiatorWind.Destroyed(actor);
        if (actor.Actor.Oid == 0x39A2) gladiatorUpdraftActive = false;
    }

    private void BeginGladiatorRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "ShatteringSteelMeteor") _ = GladiatorEnemies(0x39A3);
        if (actor.Cast != null) Start(actor, rule);
    }

    private bool StartGladiator(BozjaActor actor, BozjaRule rule)
    {
        if (!IsGladiator) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate? shape = null) => new(++serial, rule, actor,
            spell.Location with { Y = 0 }, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)) { ShapeOverride = shape };
        if (rule.Component.StartsWith("RingOfMight", StringComparison.Ordinal))
        {
            var ring = rule.Component[^1] - '1';
            if (spell.ActionId == 30271 + ring)
            {
                gladiatorRings[ring].Add((Cast() with { Rotation = 0 }, 0));
                ++gladiatorRingVersion[ring];
            }
            return true;
        }
        switch (rule.Component)
        {
            case "BitingWindSmall":
                GladiatorWind.Start(spell.ActionId, actor, Activation(actor));
                return true;
            case "BitingWindUpdraftVoidzone":
                if (gladiatorUpdraftActive && spell.ActionId == 30283)
                    gladiatorUpdraftActivation = Activation(actor, -5d);
                return true;
            case "RushOfMight":
                gladiatorRush.Add(new(Cast(new FanTemplate(60, MathF.PI)), false, false));
                if (gladiatorRush.Count == 2 && gladiatorRush[0].Cast.Activation > gladiatorRush[1].Cast.Activation)
                    (gladiatorRush[0], gladiatorRush[1]) = (gladiatorRush[1], gladiatorRush[0]);
                return true;
            case "ShatteringSteelMeteor":
                if (GladiatorEnemies(0x39A2).Count != 0)
                {
                    gladiatorSight.Casters.Add(actor);
                    RefreshGladiatorSight();
                    var blocker = GladiatorEnemies(0x39A3).FirstOrDefault(a => a.Actor.AnimationState2 != 1);
                    if (gladiatorSight.Origin is { } origin && blocker != null)
                        gladiatorSight.Safezones.Add(Cast(new BozjaMeteorTemplate(
                            new(Center, origin, [blocker], 60, false, sourceIndexedDistance: true))) with { Origin = Center, Rotation = 0 });
                }
                return true;
            case "SilverFlame":
                if (spell.ActionId is 30291 or 30292)
                    gladiatorSilvers.Add((Cast(RayRectangleTemplate.Symmetric(10, 60)),
                        (spell.ActionId == 30291 ? -10 : 10) * (MathF.PI / 180), 5));
                return true;
            default: return false;
        }
    }

    private void RefreshGladiatorSight()
    {
        BozjaActor? earliest = null;
        var remaining = double.MaxValue;
        foreach (var caster in gladiatorSight.Casters)
            if (caster.RawCast is { } spell && BurnRawTotal(spell) - caster.RawElapsed < remaining)
            {
                remaining = BurnRawTotal(spell) - caster.RawElapsed;
                earliest = caster;
            }
        gladiatorSight.Origin = earliest?.RawCast?.Location;
        _ = GladiatorEnemies(0x39A3);
    }

    private bool FinishGladiator(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsGladiator) return false;
        if (rule.Component.StartsWith("RingOfMight", StringComparison.Ordinal))
        {
            var ring = rule.Component[^1] - '1';
            var order = spell.ActionId == 30271 + ring ? 0 : spell.ActionId == 30274 + ring ? 1 : -1;
            var list = gladiatorRings[ring];
            if (list.Count != 0 && order >= 0)
            {
                ++gladiatorRingVersion[ring];
                var index = list.FindIndex(s => s.Stage == order && MathF.Abs(s.Cast.Origin.X - spell.Location.X) <= 1
                    && MathF.Abs(s.Cast.Origin.Z - spell.Location.Z) <= 1 && MathF.Abs(s.Cast.Rotation) <= .05f);
                if (index >= 0)
                {
                    if (order == 1) list.RemoveAt(index);
                    else list[index] = (list[index].Cast with { Activation = Now.AddSeconds(2d) }, 1);
                }
            }
            return true;
        }
        switch (rule.Component)
        {
            case "BitingWindSmall":
                GladiatorWind.Finish(spell.ActionId, actor.Actor.Id);
                return true;
            case "BitingWindUpdraftVoidzone":
                if (spell.ActionId == 30285)
                {
                    gladiatorUpdraft = new(++serial, rule, actor, spell.Location with { Y = 0 }, 0, default)
                        { ShapeOverride = new GladiatorUpdraftTemplate(false) };
                    gladiatorUpdraftActive = true; gladiatorUpdraftInverted = false;
                }
                return true;
            case "RushOfMight":
                if (spell.ActionId is 30269 or 30270 && gladiatorRush.Count != 0) gladiatorRush.RemoveAt(0);
                return true;
            case "ShatteringSteelMeteor":
                if (spell.ActionId == 30283)
                {
                    gladiatorSight.Casters.Remove(actor); RefreshGladiatorSight();
                    if (gladiatorSight.Safezones.Count != 0) gladiatorSight.Safezones.RemoveAt(0);
                }
                return true;
            case "SilverFlame": return true;
            default: return false;
        }
    }

    private void GladiatorEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsGladiator || !Active) return;
        if (action == 31222)
            GladiatorWind.Effect(action, (Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default) with { Y = 0 }, Now);
        if (action is not (30291 or 30292 or 30293)) return;
        var index = gladiatorSilvers.FindIndex(s => s.Cast.Source.Actor.Id == caster.Actor.Id);
        if (index < 0) return;
        ++gladiatorSilverCount;
        var sequence = gladiatorSilvers[index];
        if (--sequence.Remaining == 0) gladiatorSilvers.RemoveAt(index);
        else gladiatorSilvers[index] = (sequence.Cast with { Rotation = sequence.Cast.Rotation + sequence.Increment,
            Activation = Now.AddSeconds(2d) }, sequence.Increment, sequence.Remaining);
    }

    private void UpdateGladiator()
    {
        if (!IsGladiator || !Active) return;
        GladiatorWind.Update(Actors.Values);
        for (var ring = 0; ring < 3; ++ring)
        {
            if (gladiatorRingPublished[ring] != gladiatorRingVersion[ring])
            {
                gladiatorRingViews[ring].Clear();
                foreach (var (cast, stage) in gladiatorRings[ring])
                {
                    var radius = 8 + ring * 5;
                    gladiatorRingViews[ring].Add(new(cast with { ShapeOverride = stage == 0 ? new CircleTemplate(radius)
                        : new DonutTemplate(radius, 30) }, false));
                }
                gladiatorRingPublished[ring] = gladiatorRingVersion[ring];
            }
            for (var i = 0; i < gladiatorRingViews[ring].Count; ++i)
                gladiatorRingViews[ring][i] = gladiatorRingViews[ring][i] with
                    { Risky = gladiatorRingViews[ring][i].Cast.Activation.AddSeconds(-3 - ring) <= Now };
        }
        if (gladiatorSilverSize != gladiatorSilvers.Count || gladiatorSilverVersion != gladiatorSilverCount)
        {
            gladiatorSilverSize = gladiatorSilvers.Count; gladiatorSilverVersion = gladiatorSilverCount;
            gladiatorSilverViews.Clear();
            foreach (var (cast, increment, remaining) in gladiatorSilvers)
            {
                var rotation = cast.Rotation;
                var time = cast.Activation > Now ? cast.Activation : Now;
                for (var i = 1; i < Math.Min(5, remaining); ++i)
                {
                    rotation += increment; time = time.AddSeconds(2d);
                    gladiatorSilverViews.Add(new(cast with { Generation = ++serial, Rotation = rotation, Activation = time }, false));
                }
                if (remaining != 0) gladiatorSilverViews.Add(new(cast, remaining > 1));
            }
        }
    }
}
