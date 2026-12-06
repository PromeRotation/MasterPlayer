using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsInfernalShadow => Definition == InfernalShadowCatalog.Definition;
    internal bool HasInfernalDrawing => IsInfernalShadow && !Completed && Primary != null;
    private readonly List<BozjaCast> infernalCleaves = [], infernalCharges = [], infernalEruptions = [], infernalRings = [];
    private readonly List<(BozjaCast Cast, int Order)> infernalSequences = [];
    private readonly Dictionary<uint, List<BozjaActor>> infernalEnemies = [];
    private int infernalStomps, infernalConcentricVersion, infernalPublishedVersion;
    private bool infernalDefending, infernalQte;
    internal DateTime InfernalHellfire { get; private set; }

    private void ClearInfernalShadow()
    {
        infernalCleaves.Clear();
        infernalCharges.Clear();
        infernalEruptions.Clear();
        infernalRings.Clear();
        infernalSequences.Clear();
        infernalEnemies.Clear();
        infernalStomps = infernalConcentricVersion = infernalPublishedVersion = 0;
        infernalDefending = infernalQte = false;
        InfernalHellfire = default;
    }

    private bool StartInfernalShadow(BozjaActor actor, BozjaRule rule)
    {
        if (!IsInfernalShadow || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate shape, Vector3 point, float rotation = 0)
            => new(++serial, rule, actor, point with { Y = 0 }, rotation, Activation(actor)) { ShapeOverride = shape };
        switch (rule.Component)
        {
            case "SpreadingFire" when spell.ActionId == 36247:
                infernalSequences.Add((Cast(new CircleTemplate(10), spell.Location), 0));
                ++infernalConcentricVersion;
                break;
            case "CrimsonStreak" when spell.ActionId == 35060:
                var delta = spell.Location - actor.Actor.Position;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                infernalCharges.Add(Cast(RayRectangleTemplate.Symmetric(20, length),
                    DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), MathF.Atan2(delta.X, delta.Z)));
                break;
            case "Hellfire":
                InfernalHellfire = Activation(actor, .6f);
                break;
            case "FireRampageCleave" when spell.ActionId is 35084 or 35086:
                infernalCleaves.Add(Cast(new FanTemplate(40, MathF.PI), spell.Location, spell.Rotation ?? actor.Actor.Rotation));
                InfernalSort(infernalCleaves);
                break;
            case "Eruption2" when spell.ActionId is 36257 or 36260 or 36263:
                infernalEruptions.Add(Cast(new CircleTemplate(8), spell.Location));
                InfernalSort(infernalEruptions);
                break;
            case "BurningStrike":
                infernalDefending = true;
                break;
            case "SearingStomp" when spell.ActionId == 35046:
                if (++infernalStomps == 2) infernalQte = true;
                break;
        }
        return true;
    }

    private bool FinishInfernalShadow(BozjaRule rule, ReplayCast spell)
    {
        if (!IsInfernalShadow || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "SpreadingFire":
                var order = (int)spell.ActionId - 36247;
                var index = infernalSequences.FindIndex(s => s.Order == order
                    && Math.Abs(s.Cast.Origin.X - spell.Location.X) <= 1
                    && Math.Abs(s.Cast.Origin.Z - spell.Location.Z) <= 1);
                if (index >= 0)
                {
                    var sequence = infernalSequences[index];
                    if (order == 3) infernalSequences.RemoveAt(index);
                    else infernalSequences[index] = (sequence.Cast with
                    {
                        ShapeOverride = new DonutTemplate((order + 1) * 10, (order + 2) * 10),
                        Activation = Now.AddSeconds(2d),
                    }, order + 1);
                }
                ++infernalConcentricVersion;
                break;
            case "CrimsonStreak" when spell.ActionId == 35060:
                if (infernalCharges.Count != 0) infernalCharges.RemoveAt(0);
                break;
            case "FireRampageCleave" when spell.ActionId is 35084 or 35086:
                if (infernalCleaves.Count != 0) infernalCleaves.RemoveAt(0);
                break;
            case "Eruption2" when spell.ActionId is 36257 or 36260 or 36263:
                if (infernalEruptions.Count != 0) infernalEruptions.RemoveAt(0);
                break;
            case "SearingStomp" when spell.ActionId == 36130:
                infernalQte = false;
                break;
        }
        return true;
    }

    private void UpdateInfernalShadow()
    {
        if (!IsInfernalShadow) return;
        if (InfernalDefendClive is { Actor.Targetable: true }) infernalDefending = false;
        if (infernalPublishedVersion != infernalConcentricVersion)
        {
            infernalRings.Clear();
            infernalRings.AddRange(infernalSequences.Select(s => s.Cast));
            infernalPublishedVersion = infernalConcentricVersion;
        }
    }

    private static void InfernalSort(List<BozjaCast> list)
    {
        var sorted = list.ToArray();
        SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
        list.Clear();
        list.AddRange(sorted);
    }

    private List<BozjaActor> InfernalEnemies(uint oid)
    {
        if (!infernalEnemies.TryGetValue(oid, out var list))
            infernalEnemies.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    internal BozjaActor? InfernalDefendClive => IsInfernalShadow ? InfernalEnemies(0x1EB947).FirstOrDefault() : null;

    private IEnumerable<BozjaAoe> InfernalVisible(BozjaRule rule)
    {
        if (!IsInfernalShadow) yield break;
        var list = rule.Component switch
        {
            "SpreadingFire" => infernalRings,
            "CrimsonStreak" => infernalCharges,
            "FireRampageCleave" => infernalCleaves.Take(1),
            "Eruption2" => infernalEruptions,
            _ => Enumerable.Empty<BozjaCast>(),
        };
        foreach (var cast in list)
        {
            var danger = rule.Component == "CrimsonStreak" && infernalCharges.Count > 1 && ReferenceEquals(cast, infernalCharges[0]);
            var risky = true;
            if (rule.Component == "Eruption2")
            {
                risky = (cast.Activation - infernalEruptions[0].Activation).TotalSeconds < 1;
                danger = risky && (infernalEruptions[^1].Activation - infernalEruptions[0].Activation).TotalSeconds > 1;
            }
            yield return new(cast, danger, risky);
        }
    }

    private IEnumerable<BozjaHint> InfernalHints(BozjaRule rule)
    {
        if (!IsInfernalShadow) yield break;
        if (rule.Component == "SearingStomp" && infernalQte) yield return new("Prepare to solve a QTE!");
        if (rule.Component == "BurningStrike" && InfernalDefendClive is { } clive)
        {
            if (infernalDefending && !clive.Actor.Targetable) yield return new("Prepare to defend Clive!");
            else if (clive.Actor.Targetable) yield return new($"Interact with {clive.Actor.Name} and solve a QTE!");
        }
    }

    internal IEnumerable<(BozjaActor Actor, int Color)> InfernalDrawEnemies()
    {
        if (!HasInfernalDrawing) yield break;
        if (Primary != null) yield return (Primary, 0);
        foreach (var oid in new uint[] { 0x3FE5, 0x404F, 0x1EB947 })
            foreach (var actor in InfernalEnemies(oid))
                yield return (actor, oid switch { 0x3FE5 => 1, 0x1EB947 => 2, _ => 0 });
    }
}
