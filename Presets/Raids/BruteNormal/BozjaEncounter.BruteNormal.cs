using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsBruteNormal => Definition == BruteNormalCatalog.Definition;
    internal bool HasBruteDrawing => IsBruteNormal && !Completed && Primary != null;
    private int bruteBounds;
    private float bruteRadius = 20;
    private readonly List<BozjaCast> bruteKnockbacks = [];
    private readonly BozjaSight bruteSight = new();
    private readonly List<BozjaCast> bruteBaits = [];
    private List<BozjaActor>? bruteAdds;
    private BozjaActor? bruteTankSource, bruteTankTarget;
    private DateTime bruteTankActivation;
    private int bruteStackCounter;
    private BozjaRule BruteRule(string name) => Definition.Rules.Single(r => r.Component == name);
    private List<BozjaActor> BruteAdds => bruteAdds ??= Actors.Values
        .Where(a => a.Actor.Oid == 0x4782).OrderBy(a => a.BirthOrder).ToList();

    private void ClearBruteNormal()
    {
        bruteBounds = 0;
        bruteRadius = 20;
        bruteKnockbacks.Clear();
        bruteSight.Casters.Clear();
        bruteSight.Safezones.Clear();
        bruteSight.Origin = null;
        bruteBaits.Clear();
        bruteAdds = null;
        bruteTankSource = bruteTankTarget = null;
        bruteTankActivation = default;
        bruteStackCounter = 0;
    }

    private bool StartBruteNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsBruteNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "NeoBombarianSpecialKB")
        {
            bruteBounds = 1;
            bruteRadius = 70;
            Center = BruteNormalArena.KnockbackCenter;
            Arena = BruteNormalArena.Knockback;
            bruteKnockbacks.Add(new(++serial, rule, actor, actor.Cast!.Location with { Y = 0 }, 0, Activation(actor)));
        }
        else if (rule.Component == "QuarrySwamp")
        {
            bruteSight.Casters.Add(actor);
            RefreshCrystalSight(bruteSight);
            AddBruteSight(actor, Activation(actor));
        }
        return true;
    }

    private bool FinishBruteNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsBruteNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "NeoBombarianSpecialKB" && spell.ActionId == 42287)
        {
            var index = bruteKnockbacks.FindIndex(c => ReferenceEquals(c.Source, actor));
            if (index >= 0) bruteKnockbacks.RemoveAt(index);
        }
        else if (rule.Component == "QuarrySwamp" && spell.ActionId == 42285)
        {
            bruteSight.Casters.Remove(actor);
            RefreshCrystalSight(bruteSight);
            if (bruteSight.Safezones.Count != 0) bruteSight.Safezones.RemoveAt(0);
        }
        return true;
    }

    private void AddBruteSight(BozjaActor caster, DateTime activation)
    {
        if (bruteSight.Origin is not { } origin || BruteAdds.Count == 0) return;
        bruteSight.Safezones.Add(new(++serial, BruteRule("QuarrySwamp"), caster, Center, 0, activation)
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, origin, BruteAdds, 60, false, sourceIndexedDistance: true)),
        });
    }

    private void UpdateBruteNormal()
    {
        if (!IsBruteNormal) return;
        bruteBaits.RemoveAll(b => b.Target!.Actor.Dead);
        if (bruteSight.Casters.Count != 0 && BruteAdds.Count != 0)
        {
            bruteSight.Safezones.Clear();
            RefreshCrystalSight(bruteSight);
            var first = bruteSight.Casters[0];
            AddBruteSight(first, first.Cast != null ? Activation(first) : Now);
        }
    }

    private void BruteIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsBruteNormal || !Active || Primary == null) return;
        if (icon == 600)
        {
            bruteTankSource = Primary;
            bruteTankTarget = actor;
            bruteTankActivation = Now.AddSeconds(5.9d);
        }
        else if (icon == 161)
            Casts.Add(new(++serial, BruteRule("PulpSmash"), actor, actor.Actor.Position, 0, Now.AddSeconds(5.2f))
                { Target = actor });
        else if (icon == 327)
            bruteBaits.Add(new(++serial, BruteRule("AbominableBlink"), Primary, default, 0, Now.AddSeconds(6.3d))
                { Target = Actors.GetValueOrDefault(target) ?? actor });
    }

    private void BruteEffect(uint action, ulong target)
    {
        if (!IsBruteNormal || !Active) return;
        if (action is 42272 or 42273) bruteTankSource = bruteTankTarget = null;
        else if (action == 42278 && ++bruteStackCounter == 1)
        {
            var index = Casts.FindIndex(c => c.Rule.Component == "PulpSmash" && c.Target?.Actor.Id == target);
            if (index < 0) index = Casts.FindIndex(c => c.Rule.Component == "PulpSmash");
            if (index >= 0)
            {
                Casts.RemoveAt(index);
                bruteStackCounter = 0;
            }
        }
        else if (action == 43154 && bruteBaits.Count != 0) bruteBaits.RemoveAt(0);
    }

    private IEnumerable<BozjaAoe> BruteVisible(BozjaRule rule)
    {
        if (IsBruteNormal && rule.Component == "QuarrySwamp" && bruteSight.Safezones.FirstOrDefault() is { } safe)
            yield return new(safe, false, true, true);
    }

    internal IEnumerable<BozjaCast> BruteActiveBaits => IsBruteNormal && Active
        ? bruteBaits.Where(b => !b.Source.Actor.Dead) : [];
    internal BozjaActor? BruteTankTarget => IsBruteNormal && Active ? bruteTankTarget : null;
    internal IEnumerable<BozjaActor> BruteEnemies()
    {
        if (!HasBruteDrawing) yield break;
        yield return Primary!;
        foreach (var actor in BruteAdds) yield return actor;
    }
    internal IEnumerable<BozjaActor> BruteInterruptTargets => IsBruteNormal && Active
        ? Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Interrupt).Select(c => c.Source) : [];

    internal BozjaCast? BruteTankArea => IsBruteNormal && Active && bruteTankSource != null && bruteTankTarget != null
        ? new(-1, BruteRule("BrutalSmashTB"), bruteTankSource, bruteTankTarget.Actor.Position, 0, bruteTankActivation)
            { ShapeOverride = new CircleTemplate(6) } : null;

    private IEnumerable<BozjaHint> BruteHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBruteNormal) yield break;
        if (rule.Component == "NeoBombarianSpecialKB" && BruteMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
        if (rule.Component == "QuarrySwamp" && bruteSight.Safezones.FirstOrDefault() is { } safe
            && bruteSight.Origin is { } origin && DistanceSquared(viewer.Actor.Position, origin) < 3600
            && !safe.Contains(viewer.Actor.Position))
            yield return new("Hide behind obstacle!");
        if (rule.Component == "AbominableBlink")
        {
            var baits = BruteActiveBaits.ToArray();
            if (baits.Any(b => b.Target!.Actor.Id == viewer.Actor.Id
                && AlthykMembers().Any(p => !p.Actor.Actor.Dead && p.Actor.Actor.Id != b.Target.Actor.Id
                    && DistanceSquared(p.Actor.Actor.Position, b.Target.Actor.Position) <= 576)))
                yield return new("Bait away from raid!");
            if (baits.Any(b => b.Target!.Actor.Id != viewer.Actor.Id
                && DistanceSquared(b.Target!.Actor.Position, viewer.Actor.Position) <= 576))
                yield return new("GTFO from baited aoe!");
            if (baits.Any(b => ReferenceEquals(b.Target, viewer))) yield return new("Bait away!");
        }
        if (rule.Component == "BrutalSmashTB" && bruteTankTarget != null)
        {
            bool Inside(BozjaActor actor) => DistanceSquared(actor.Actor.Position, bruteTankTarget.Actor.Position) <= 36;
            if (ReferenceEquals(viewer, bruteTankTarget))
                yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p =>
                    !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
            else if (AlthykTank(viewer)) yield return new("Stack with tank!", !Inside(viewer));
            else yield return new("GTFO from tank!", Inside(viewer));
        }
    }

    private static Vector3 BruteLanding(Vector3 point, Vector3 origin)
    {
        var dx = point.X - origin.X;
        var dz = point.Z - origin.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        if (!(length > 0)) return point;
        var inverse = 1f / length;
        return point + new Vector3(58 * (dx * inverse), 0, 58 * (dz * inverse));
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> BruteMovements(BozjaActor viewer)
    {
        if (!IsBruteNormal || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var cast in bruteKnockbacks)
        {
            if (DistanceSquared(from, cast.Origin) == 0) continue;
            var to = BruteLanding(from, cast.Origin);
            yield return (from, to);
            from = to;
        }
    }

    internal Vector3? BruteProjectedMarker(Vector3 from, Vector3 to)
    {
        if (Arena.Contains(to, 0)) return to;
        var direction = new Vector2(to.X - from.X, to.Z - from.Z);
        var length = MathF.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
        if (!(length > 0)) return null;
        direction *= 1f / length;
        var bounds = Arena.GetBounds();
        var cap = float.MaxValue;
        if (bruteBounds == 1)
        {
            var low = -float.Epsilon;
            void Clip(float origin, float component, float minimum, float maximum)
            {
                if (MathF.Abs(component) <= 1e-7f)
                {
                    if (origin < minimum - 1e-7f || origin > maximum + 1e-7f) cap = -1;
                    return;
                }
                var inverse = 1f / component;
                var a = (minimum - origin) * inverse;
                var b = (maximum - origin) * inverse;
                if (a > b) (a, b) = (b, a);
                low = MathF.Max(low, a);
                cap = MathF.Min(cap, b);
            }
            Clip(from.X, direction.X, bounds.MinX, bounds.MaxX);
            Clip(from.Z, direction.Y, bounds.MinZ, bounds.MaxZ);
            if (cap < 0 || low > cap) return null;
        }
        var best = float.MaxValue;
        foreach (var contour in Arena.GetContours())
            for (var i = 0; i < contour.Count; ++i)
            {
                var a = contour[i];
                var b = contour[(i + 1) % contour.Count];
                // The custom polygon index stores non-horizontal edges bottom-up.
                if (a.Z > b.Z) (a, b) = (b, a);
                var edge = new Vector2(b.X - a.X, b.Z - a.Z);
                if (bruteBounds == 1 && edge.Y == 0 && MathF.Abs(direction.Y) > 1e-7f)
                {
                    var horizontalT = (a.Z - from.Z) * (1f / direction.Y);
                    var x = from.X + horizontalT * direction.X;
                    if (horizontalT >= 0 && horizontalT <= MathF.Min(cap, best)
                        && x >= MathF.Min(a.X, b.X) - 1e-6f && x <= MathF.Max(a.X, b.X) + 1e-6f)
                        best = horizontalT;
                    continue;
                }
                var denominator = direction.X * edge.Y - direction.Y * edge.X;
                if (denominator == 0) continue;
                var offset = new Vector2(a.X - from.X, a.Z - from.Z);
                var tNum = offset.X * edge.Y - offset.Y * edge.X;
                var uNum = offset.X * direction.Y - offset.Y * direction.X;
                var absDen = MathF.Abs(denominator);
                if (denominator < 0) { tNum = -tNum; uNum = -uNum; }
                if (bruteBounds == 1 && MathF.Abs(direction.Y) > 1e-7f && edge.Y != 0)
                {
                    // Source rejects before division, including float cancellation
                    // at the AABB exit; a normal segment intersection is different.
                    if (tNum < 0 || tNum > MathF.Min(cap, best) * absDen
                        || uNum < 0 || uNum >= (1 - 1e-6f) * absDen) continue;
                }
                var t = tNum / absDen;
                var u = uNum / absDen;
                if (t >= 0 && t <= cap && u >= 0 && u <= 1 && t < best) best = t;
            }
        return best <= length ? from + new Vector3(best * direction.X, 0, best * direction.Y) : null;
    }

    private IEnumerable<BozjaDamage> BruteDamage(BozjaRule rule)
    {
        if (!IsBruteNormal) yield break;
        if (rule.Component == "BrutalSmashTB" && bruteTankSource != null)
        {
            var mask = PartyMask(AlthykTank);
            if (mask != 0) yield return new(mask, bruteTankActivation, "Tankbuster");
        }
        if (rule.Component == "AbominableBlink" && bruteBaits.Count != 0)
        {
            var mask = PartyMask(a => BruteActiveBaits.Any(b => b.Target!.Actor.Id == a.Actor.Id));
            if (mask != 0) yield return new(mask, bruteBaits[0].Activation, "Raidwide");
        }
    }

    private IEnumerable<BozjaZone> BruteNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBruteNormal) yield break;
        if (rule.Component == "NeoBombarianSpecialKB" && bruteBounds == 1 && bruteKnockbacks.Count != 0 && Primary != null)
            yield return new("brute/knockback", rule.Component, bruteKnockbacks[0].Activation,
                new BruteNormalKnockbackTemplate(Center, Primary.Actor.Position), Center, 0);
        if (rule.Component == "QuarrySwamp" && bruteSight.Safezones.FirstOrDefault() is { } safe)
            yield return new("brute/sight", rule.Component, safe.Activation, safe.Shape, safe.Origin, 0);
        if (rule.Component == "AbominableBlink")
        {
            foreach (var bait in BruteActiveBaits)
            {
                if (!ReferenceEquals(bait.Target, viewer))
                    yield return new($"brute/bait/other/{bait.Generation}", rule.Component, bait.Activation,
                        new CircleTemplate(24), bait.Target!.Actor.Position, 0);
                else if (!ReferenceEquals(bait.Source, viewer))
                    foreach (var (_, member) in AlthykMembers().Where(p => !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer)))
                        yield return new($"brute/bait/own/{bait.Generation}/{member.BirthOrder}", rule.Component, bait.Activation,
                            new CircleTemplate(24), member.Actor.Position, 0);
            }
            if (BruteActiveBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                yield return new("brute/bait/center", rule.Component, bruteBaits[0].Activation.AddSeconds(1d),
                    new RectangleTemplate(50, 48), Center, 0);
        }
        if (rule.Component == "BrutalSmashTB" && bruteTankSource != null && bruteTankTarget != null)
        {
            if (!ReferenceEquals(viewer, bruteTankTarget))
                yield return AlthykTank(viewer)
                    ? new("brute/tank/join", rule.Component, bruteTankActivation, null, default, 0, Join: [bruteTankTarget.Actor.Position])
                    : new("brute/tank/avoid", rule.Component, bruteTankActivation, new CircleTemplate(6), bruteTankTarget.Actor.Position, 0);
            else
                foreach (var (_, member) in AlthykMembers().Where(p => !p.Actor.Actor.Dead
                    && !ReferenceEquals(p.Actor, bruteTankTarget) && !AlthykTank(p.Actor)))
                    yield return new($"brute/tank/own/{member.BirthOrder}", rule.Component, bruteTankActivation,
                        new CircleTemplate(6), member.Actor.Position, 0);
        }
    }

    private void BruteMap(byte index, uint state)
    {
        if (!IsBruteNormal || !Active || state != 0x20001) return;
        if (index == 0)
        {
            bruteBounds = 2;
            bruteRadius = 25;
            Center = BruteNormalArena.FinalCenter;
            Arena = BruteNormalArena.FinalAt(Center);
        }
        else if (index == 1)
        {
            bruteBounds = 0;
            bruteRadius = 20;
            // Source changes Bounds only; the preceding phase's Center survives.
            Arena = BruteNormalArena.DefaultAt(Center);
        }
    }
}
