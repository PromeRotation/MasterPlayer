using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Scripting.Visual;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsBomberNormal => Definition == BomberNormalCatalog.Definition;
    internal bool HasBomberDrawing => IsBomberNormal && !Completed && Primary != null;
    private readonly List<BozjaCast> bomberFuses = [], bomberLariats = [], bomberPublished = [], bomberPublishedRings = [];
    private readonly List<(BozjaCast Cast, int Order)> bomberRings = [];
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> bomberSpins = [];
    private BozjaCast[] bomberKnockbacks = [];
    private BozjaActor? bomberTankSource, bomberTankTarget;
    private DateTime bomberTankActivation;
    private bool bomberFury;
    private int bomberVersion, bomberPublishedVersion;

    private BozjaRule BomberRule(string component) => Definition.Rules.Single(r => r.Component == component);
    private void ClearBomberNormal()
    {
        bomberFuses.Clear();
        bomberLariats.Clear();
        bomberPublished.Clear();
        bomberPublishedRings.Clear();
        bomberRings.Clear();
        bomberSpins.Clear();
        bomberKnockbacks = [];
        bomberTankSource = bomberTankTarget = null;
        bomberTankActivation = default;
        bomberFury = false;
        bomberVersion = bomberPublishedVersion = 0;
    }

    private bool StartBomberNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsBomberNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate shape, Vector3 point, float rotation = 0, double extra = 0)
            => new(++serial, rule, actor, point with { Y = 0 }, rotation, Activation(actor, extra)) { ShapeOverride = shape };
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                bomberTankSource = actor;
                bomberTankTarget = Actors.GetValueOrDefault(spell.TargetId);
                bomberTankActivation = Activation(actor);
                break;
            case "ExplosiveRainConcentric" when spell.ActionId == 37837:
                bomberRings.Add((Cast(new CircleTemplate(8), spell.Location), 0));
                break;
            case "FireSpin" when spell.ActionId is 37840 or 37841 or 39746 or 39747:
                var increment = (spell.ActionId is 37841 or 39747 ? 45f : -45f) * (MathF.PI / 180);
                bomberSpins.Add((Cast(new FanTemplate(40, 60 * (MathF.PI / 180)), spell.Location,
                    spell.Rotation ?? actor.Actor.Rotation, .5d), increment, 8));
                ++bomberVersion;
                break;
            case "LitFuse" when spell.ActionId == 37814:
                bomberFury = true;
                break;
            case "LariatCombo" when spell.ActionId is >= 39644 and <= 39647:
                var first = spell.ActionId is 39644 or 39645 ? 90f : -90f;
                var second = spell.ActionId is 39644 or 39647 ? -90f : 90f;
                bomberLariats.Add(Cast(new BomberLariatTemplate(first * (MathF.PI / 180)),
                    actor.Actor.Position, spell.Rotation ?? actor.Actor.Rotation));
                bomberLariats.Add(Cast(new BomberLariatTemplate(second * (MathF.PI / 180)),
                    actor.Actor.Position, spell.Rotation ?? actor.Actor.Rotation, 4.4f));
                break;
        }
        return true;
    }

    private bool FinishBomberNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsBomberNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "KnuckleSandwich" when ReferenceEquals(actor, bomberTankSource):
                bomberTankSource = bomberTankTarget = null;
                break;
            case "ExplosiveRainConcentric" when spell.ActionId is >= 37837 and <= 37839:
                var order = (int)spell.ActionId - 37837;
                var index = bomberRings.FindIndex(s => s.Order == order
                    && Math.Abs(s.Cast.Origin.X - spell.Location.X) <= 1 && Math.Abs(s.Cast.Origin.Z - spell.Location.Z) <= 1);
                if (index >= 0)
                {
                    var sequence = bomberRings[index];
                    if (order == 2) bomberRings.RemoveAt(index);
                    else bomberRings[index] = (sequence.Cast with
                    {
                        ShapeOverride = new DonutTemplate((order + 1) * 8, (order + 2) * 8),
                        Activation = Now.AddSeconds(2d),
                    }, order + 1);
                }
                break;
            case "FireSpin" when spell.ActionId is 39768 or 39769 or 39770 or 39771:
                if (bomberSpins.Count != 0)
                {
                    var spin = bomberSpins[0];
                    if (spin.Remaining == 1) bomberSpins.RemoveAt(0);
                    else bomberSpins[0] = (spin.Cast with
                    {
                        Rotation = spin.Cast.Rotation + spin.Increment,
                        Activation = Now.AddSeconds(1d),
                    }, spin.Increment, spin.Remaining - 1);
                }
                ++bomberVersion;
                break;
            case "LitFuse" when spell.ActionId is 37816 or 37817 && bomberFuses.Count != 0:
                bomberFuses.RemoveAt(0);
                bomberFury = false;
                break;
            case "LariatCombo" when spell.ActionId is >= 39652 and <= 39655 && bomberLariats.Count != 0:
                bomberLariats.RemoveAt(0);
                break;
        }
        return true;
    }

    private void BomberMap(byte index, uint state)
    {
        if (!IsBomberNormal || !Active || Primary == null || index != 1 || state != 0x20004) return;
        var rule = BomberRule("BarbarousBarrageTower");
        foreach (var point in new Vector3[] { new(106, 0, 94), new(94, 0, 106), new(106, 0, 106), new(94, 0, 94) })
            Casts.Add(new(++serial, rule, Primary, point, 0, Now.AddSeconds(10d)));
    }

    private void BomberStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsBomberNormal || !Active || !gain || status.Id is not (4015 or 4016)) return;
        bomberFuses.Add(new(++serial, BomberRule("LitFuse"), actor, actor.Actor.Position with { Y = 0 }, 0,
            Now.AddSeconds(status.Id == 4015 ? 7.4d : 10.4d)) { ShapeOverride = new CircleTemplate(8) });
        if (bomberFuses.Count != 8) return;
        var sorted = bomberFuses.ToArray();
        SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
        bomberFuses.Clear();
        bomberFuses.AddRange(sorted);
    }

    private void UpdateBomberNormal()
    {
        if (!IsBomberNormal) return;
        var towers = Towers.Where(t => t.Rule.Component == "BarbarousBarrageTower").ToArray();
        bomberKnockbacks = towers.Take(4).ToArray();
        if (bomberFury && towers.Length != 0 && bomberFuses.Count == 8)
        {
            for (var i = 0; i < bomberFuses.Count; ++i)
                bomberFuses[i] = bomberFuses[i] with { Activation = bomberFuses[i].Activation.AddSeconds(3d) };
            bomberFury = false;
        }
        bomberPublishedRings.Clear();
        bomberPublishedRings.AddRange(bomberRings.Select(s => s.Cast));
        if (bomberPublishedVersion == bomberVersion) return;
        bomberPublished.Clear();
        foreach (var spin in bomberSpins)
        {
            if (spin.Remaining > 1)
                bomberPublished.Add(spin.Cast with
                {
                    Generation = ++serial,
                    Rotation = spin.Cast.Rotation + spin.Increment,
                    Activation = (spin.Cast.Activation > Now ? spin.Cast.Activation : Now).AddSeconds(1d),
                });
            bomberPublished.Add(spin.Cast);
        }
        bomberPublishedVersion = bomberVersion;
    }

    private IEnumerable<BozjaAoe> BomberVisible(BozjaRule rule)
    {
        if (!IsBomberNormal) yield break;
        foreach (var cast in bomberPublishedRings.Where(c => c.Rule == rule))
            yield return new(cast, false, true);
        foreach (var cast in bomberPublished.Where(c => c.Rule == rule))
            yield return new(cast, rule.Component == "FireSpin" && bomberSpins.Any(s => ReferenceEquals(s.Cast, cast) && s.Remaining > 1), true);
        if (rule.Component == "LariatCombo" && bomberLariats.Count != 0) yield return new(bomberLariats[0], false, true);
        if (rule.Component == "LitFuse")
            for (var i = 0; i < bomberFuses.Count; ++i)
            {
                var early = i < 4;
                var many = bomberFuses.Count > 4;
                yield return new(bomberFuses[i], early && many,
                    early && (!many || !Towers.Any(t => t.Rule.Component == "BarbarousBarrageTower")));
            }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> BomberMovements(BozjaActor viewer)
    {
        if (!IsBomberNormal || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var tower in bomberKnockbacks)
        {
            if (WindImmune(viewer, tower.Activation) || !tower.Contains(from)) continue;
            var offset = from - tower.Origin;
            var length = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            if (length == 0) continue;
            var inverse = 1f / length;
            var to = from + 22 * new Vector3(offset.X * inverse, 0, offset.Z * inverse);
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> BomberHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBomberNormal) yield break;
        if (rule.Component == "BarbarousBarrageKnockback" && BomberMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
        if (rule.Component != "KnuckleSandwich" || bomberTankTarget == null) yield break;
        bool Inside(BozjaActor actor) => bomberTankSource != null && DistanceSquared(actor.Actor.Position, bomberTankTarget.Actor.Position) <= 36;
        if (ReferenceEquals(viewer, bomberTankTarget))
            yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p => !p.Actor.Actor.Dead
                && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
        else if (AlthykTank(viewer)) yield return new("Stack with tank!", !Inside(viewer));
        else yield return new("GTFO from tank!", Inside(viewer));
    }

    internal BozjaActor? BomberTankTarget => IsBomberNormal && Active ? bomberTankTarget : null;

    internal BozjaCast? BomberTankArea => IsBomberNormal && Active && bomberTankSource != null && bomberTankTarget != null
        ? new(-1, BomberRule("KnuckleSandwich"), bomberTankSource, bomberTankTarget.Actor.Position, bomberTankTarget.Actor.Rotation, bomberTankActivation)
            { ShapeOverride = new CircleTemplate(6) } : null;

    internal bool BomberImmunityIntent(BozjaActor viewer)
    {
        if (!IsBomberNormal || !Active) return false;
        var towers = Towers.Where(t => t.Rule.Component == "BarbarousBarrageTower").ToArray();
        return towers.Length != 0 && (towers[0].Activation - Now).TotalSeconds < 5
            && towers.Any(t => t.Contains(viewer.Actor.Position));
    }

    private IEnumerable<BozjaZone> BomberNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBomberNormal) yield break;
        foreach (var aoe in BomberVisible(rule).Where(a => a.Risky))
        {
            var cast = aoe.Cast;
            var shape = cast.Shape;
            var rotation = cast.Rotation;
            if (shape is RotationOffsetTemplate offset) { shape = offset.Inner; rotation += offset.OffsetRadians; }
            if (shape is BomberLariatTemplate lariat) { shape = lariat.Rectangle; rotation += lariat.Offset; }
            yield return new($"bomber/{cast.Generation}", rule.Component, cast.Activation, shape, cast.Origin, rotation);
        }
        if (rule.Component != "KnuckleSandwich" || bomberTankSource == null || bomberTankTarget == null) yield break;
        if (!ReferenceEquals(viewer, bomberTankTarget))
        {
            if (AlthykTank(viewer))
                yield return new("bomber/tank/join", rule.Component, bomberTankActivation, null, default, 0,
                    Join: [bomberTankTarget.Actor.Position], JoinRadius: 6);
            else yield return new("bomber/tank/avoid", rule.Component, bomberTankActivation, new CircleTemplate(6),
                bomberTankTarget.Actor.Position, bomberTankTarget.Actor.Rotation);
        }
        else
            foreach (var (_, actor) in AlthykMembers().Where(p => !p.Actor.Actor.Dead))
                if (!AlthykTank(actor) && !ReferenceEquals(actor, bomberTankTarget))
                    yield return new($"bomber/tank/avoid/{actor.Actor.Id}", rule.Component, bomberTankActivation,
                        new CircleTemplate(6), actor.Actor.Position, 0);
    }
}
