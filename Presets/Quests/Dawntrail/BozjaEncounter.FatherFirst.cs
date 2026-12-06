using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFatherFirst => Definition.Key == "AFatherFirst";
    internal bool HasFatherDrawing => IsFatherFirst && Primary != null && !Completed;
    internal DawntrailDualStrike FatherDual { get; private set; } = new([35421, 35422, 35423, 35424], [36390, 36392]);
    internal DawntrailBurningSun FatherSun { get; private set; } = new();
    internal DateTime FatherBrawlActivation { get; private set; }
    private List<BozjaActor>? fatherFire;
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> fatherViews = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<BozjaActor, BozjaCast> fatherFireViews = new(ReferenceEqualityComparer.Instance);
    private List<BozjaActor> FatherFire => fatherFire ??= Actors.Values.Where(a => a.Actor.Oid == 0x1E8D9B).ToList();

    private void ClearFatherFirst()
    {
        if (!IsFatherFirst) return;
        FatherDual = new([35421, 35422, 35423, 35424], [36390, 36392]);
        FatherSun = new();
        FatherBrawlActivation = default;
        fatherFire = null;
        fatherViews.Clear();
        fatherFireViews.Clear();
    }

    private void BeginFatherFirst()
    {
        if (!IsFatherFirst) return;
        Array.Clear(immunity);
        foreach (var actor in Actors.Values)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    private void FatherCreated(BozjaActor actor)
    {
        if (IsFatherFirst && actor.Actor.Oid == 0x1E8D9B) fatherFire?.Add(actor);
    }

    private void FatherDestroyed(BozjaActor actor)
    {
        fatherFire?.Remove(actor);
        fatherFireViews.Remove(actor);
    }

    private bool StartFatherFirst(BozjaActor actor, BozjaRule rule)
    {
        if (!IsFatherFirst || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "DualBlowsSteeledStrike":
                FatherDual.Start(spell.ActionId, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor));
                break;
            case "BurningSun": FatherSun.Start(spell.ActionId, spell.Location, Activation(actor, 4d)); break;
            case "BrawlEnder": FatherBrawlActivation = Activation(actor, .9d); break;
        }
        return true;
    }

    private bool FinishFatherFirst(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsFatherFirst || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (actor.NativeNpc && rule.Component == "DualBlowsSteeledStrike")
        {
            FatherDual.Finish(spell.ActionId);
            PruneFatherViews();
        }
        return true;
    }

    private void FatherEffect(uint action)
    {
        if (!IsFatherFirst) return;
        FatherSun.Effect(action);
        PruneFatherViews();
        if (action == 36397) FatherBrawlActivation = default;
    }

    private void PruneFatherViews()
    {
        foreach (var aoe in fatherViews.Keys.Where(a => !FatherDual.Aoes.Contains(a) && !FatherSun.Aoes.Contains(a)).ToArray())
            fatherViews.Remove(aoe);
    }

    private IEnumerable<BozjaAoe> FatherVisible(BozjaRule rule)
    {
        if (!IsFatherFirst) yield break;
        if (rule.Component == "FireVoidzone")
        {
            foreach (var actor in FatherFire.Where(a => a.Actor.EventState != 7))
            {
                if (!fatherFireViews.TryGetValue(actor, out var cast))
                    fatherFireViews.Add(actor, cast = new(++serial, rule, actor, default, 0, default));
                yield return new(cast with { Origin = actor.Actor.Position with { Y = 0 }, Rotation = actor.Actor.Rotation }, false, true);
            }
            yield break;
        }
        var aoes = rule.Component switch
        {
            "DualBlowsSteeledStrike" => FatherDual.Visible(),
            "BurningSun" => FatherSun.Visible(),
            _ => [],
        };
        foreach (var aoe in aoes)
        {
            if (!fatherViews.TryGetValue(aoe, out var cast))
                fatherViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> FatherMovements(BozjaActor viewer)
    {
        if (!IsFatherFirst || !Active || FatherBrawlActivation == default || WindImmune(viewer, FatherBrawlActivation)) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        var (sin, cos) = Math.SinCos(viewer.Actor.Rotation);
        var direction = new Vector3((float)sin, 0, (float)cos);
        var distance = Math.Min(20f, AllianceRectangleRay((RectangleGeometry)Arena, from, direction)
            - Math.Clamp(viewer.Actor.HitboxRadius - .499f, .5f - .499f, viewer.Actor.HitboxRadius - .499f));
        yield return (from, from + direction * distance);
    }

    private bool FatherBrawlUnsafe(BozjaActor viewer)
        => FatherMovements(viewer).Any(m => FatherFire.Any(a => a.Actor.EventState != 7
            && DistanceSquared(a.Actor.Position, m.To) <= 36));

    internal Vector3 FatherMarkerPoint(Vector3 point)
    {
        var rectangle = (RectangleGeometry)Arena;
        return new(Math.Clamp(point.X, Center.X - rectangle.Width * .5f, Center.X + rectangle.Width * .5f),
            point.Y, Math.Clamp(point.Z, Center.Z - rectangle.Length * .5f, Center.Z + rectangle.Length * .5f));
    }

    internal (Vector3 Position, float Direction, bool Inside)? FatherBrawlMarker(
        (Vector3 From, Vector3 To) movement, float rotation)
    {
        if (movement.From == movement.To) return null;
        if (Arena.Contains(movement.To)) return (movement.To, rotation, true);
        var direction = movement.To - movement.From;
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        direction /= length;
        var distance = AllianceRectangleRay((RectangleGeometry)Arena, movement.From, direction);
        return distance <= length ? (movement.From + direction * distance, rotation, false) : null;
    }
}
