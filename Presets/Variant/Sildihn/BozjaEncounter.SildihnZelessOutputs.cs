using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private BozjaCast ZelessBaitView(BozjaCast bait)
        => bait with { Origin = bait.Source.Actor.Position with { Y = 0 },
            Rotation = ReferenceEquals(bait.Source, bait.Target) ? bait.Source.Actor.Rotation
                : MathF.Atan2(bait.Target!.Actor.Position.X - bait.Source.Actor.Position.X,
                    bait.Target.Actor.Position.Z - bait.Source.Actor.Position.Z) };

    private IEnumerable<BozjaAoe> ZelessVisible(BozjaRule rule)
    {
        if (!IsZeless) yield break;
        var list = rule.Component switch
        {
            "ArenaChange" => zelessBorder,
            "ArcaneFont" => zelessFonts,
            "BallOfFire" => zelessBalls,
            "TrespassersPyre" => zelessPyres,
            _ => null,
        };
        foreach (var cast in list ?? []) yield return new(cast, false);
        if (rule.Component == "InfernWellAOE" && zelessWellAoe != null) yield return new(zelessWellAoe, false);
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> ZelessBaitViews(BozjaActor viewer)
    {
        if (!IsZeless || !Active) yield break;
        foreach (var bait in zelessBaits)
            if (!bait.Source.Actor.Dead) yield return (ZelessBaitView(bait), bait.Target!.Actor.Id == viewer.Actor.Id);
    }

    private IEnumerable<BozjaZone> ZelessNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsZeless) yield break;
        foreach (var aoe in ZelessVisible(rule))
            yield return new($"zeless/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "InfernGale" && zelessGale is { } gale && !WindImmune(viewer, gale.Activation))
            yield return new("zeless/gale", rule.Component, gale.Activation,
                new CompoundKnockbackTemplate(Center, gale.Origin, 20, 19,
                    AllowedRectangleOrigin: Center - Vector3.UnitZ * 19, AllowedRectangleDirection: Vector3.UnitZ,
                    AllowedRectangleLength: 38, AllowedRectangleHalfWidth: 14), Center, 0);
        // The source Pull override never forwards immunity gains to GenericKnockback.
        if (rule.Component == "InfernWellPull" && zelessWell is { } well)
            yield return new("zeless/well", rule.Component, well.Activation, new CircleTemplate(23), well.Origin, 0);
        if (rule.Component != "FiresteelFracture") yield break;
        foreach (var bait in zelessBaits.Where(b => !b.Source.Actor.Dead))
        {
            var view = ZelessBaitView(bait);
            if (!ReferenceEquals(bait.Target, viewer))
                yield return new($"zeless/bait/{bait.Generation}", rule.Component, bait.Activation, view.Shape, view.Origin, view.Rotation);
            else if (!ReferenceEquals(bait.Source, bait.Target))
                foreach (var member in Members().Where(m => !ReferenceEquals(m, viewer)))
                    yield return new($"zeless/bait/{bait.Generation}/{member.BirthOrder}", rule.Component, bait.Activation,
                        new FanTemplate(100, MathF.PI / 2), view.Origin,
                        MathF.Atan2(member.Actor.Position.X - view.Origin.X, member.Actor.Position.Z - view.Origin.Z));
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ZelessMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsZeless || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        if (rule.Component == "InfernGale" && zelessGale is { } gale && !WindImmune(viewer, gale.Activation))
        {
            var direction = GeryonKnockbackTemplate.Normalized(from - gale.Origin);
            if (direction != default) yield return (from, from + 20 * direction);
        }
        if (rule.Component == "InfernWellPull" && zelessWell is { } well)
        {
            var offset = well.Origin - from;
            var distance = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            if (distance > 1) yield return (from, from + Math.Min(15, distance - 1) * GeryonKnockbackTemplate.Normalized(offset));
        }
    }

    private IEnumerable<BozjaHint> ZelessHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsZeless) yield break;
        if (rule.Component is "InfernGale" or "InfernWellPull"
            && ZelessMovements(viewer, rule).Any(m => ZelessDestinationUnsafe(rule, m.To)))
            yield return new("About to be knocked into danger!");
        if (rule.Component != "FiresteelFracture") yield break;
        var baits = zelessBaits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (baits.Any(b => b.Target!.Actor.Id == viewer.Actor.Id
            && Members().Any(m => m.Actor.Id != b.Target.Actor.Id && ZelessBaitView(b).Contains(m.Actor.Position))))
            yield return new("Bait away from raid!");
        if (baits.Any(b => b.Target!.Actor.Id != viewer.Actor.Id && ZelessBaitView(b).Contains(viewer.Actor.Position)))
            yield return new("GTFO from baited aoe!");
    }

    internal bool ZelessDestinationUnsafe(BozjaRule rule, Vector3 position)
        => rule.Component == "InfernWellPull" ? zelessWellAoe?.Contains(position) == true : !Arena.Contains(position, 0);

    private IEnumerable<BozjaDamage> ZelessDamage(BozjaRule rule)
    {
        if (!IsZeless || rule.Component != "FiresteelFracture") yield break;
        ulong mask = 0;
        foreach (var bait in zelessBaits.Where(b => !b.Source.Actor.Dead))
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == bait.Target!.Actor.Id)?.Slot;
            if (slot is >= 0 and < 64) mask |= 1UL << slot.Value;
        }
        if (mask != 0) yield return new(mask, zelessBaits[0].Activation, "Tankbuster");
    }

    internal Vector3? ZelessProjectedMarker(Vector3 from, Vector3 to)
    {
        var rectangle = (MasterPlayer.Spatial.Geometry.RectangleGeometry)Arena;
        var halfWidth = rectangle.Width * .5f;
        var halfLength = rectangle.Length * .5f;
        if (Arena.Contains(to, 0)) return to;
        var direction = to - from;
        var length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (length == 0) return null;
        direction /= length;
        var offset = from - Center;
        var inverseX = 1f / direction.X;
        var inverseZ = 1f / direction.Z;
        var tx1 = (-halfWidth - offset.X) * inverseX;
        var tx2 = (halfWidth - offset.X) * inverseX;
        var tz1 = (-halfLength - offset.Z) * inverseZ;
        var tz2 = (halfLength - offset.Z) * inverseZ;
        // Keep the source's ordered comparisons: MathF.Min/Max have different
        // NaN behavior when an axis-parallel ray starts exactly on a wall.
        static float Min(float x, float z) => x < z ? x : z;
        static float Max(float x, float z) => x > z ? x : z;
        var low = Min(Max(tx1, -float.Epsilon), Max(tx2, -float.Epsilon));
        var high = Max(Min(tx1, float.MaxValue), Min(tx2, float.MaxValue));
        low = Min(Max(tz1, low), Max(tz2, low));
        high = Max(Min(tz1, high), Min(tz2, high));
        var hit = float.MaxValue;
        if (low <= high)
        {
            if (low >= 0) hit = low;
            else if (high >= 0) hit = high;
        }
        return hit <= length ? from + hit * direction : null;
    }
}
