using System.Numerics;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRidorana => IsConstruct7 || Definition.Key is "A21Famfrit" or "A22Belias" or "A24Yiazmat";
    private readonly Dictionary<uint, List<BozjaActor>> ridoranaEnemies = [];
    internal bool HasRidoranaDrawing => IsRidorana && Primary != null && !Completed;

    internal IEnumerable<BozjaActor> RidoranaDrawEnemies()
    {
        if (!HasRidoranaDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary)
            yield return primary;
        uint[] extra = Definition.Key switch
        {
            "A22Belias" => [0x22A5],
            "A24Yiazmat" => [0x2254, 0x2257, 0x2255],
            "A23Construct7" => [0x22A3, 0x22A2, 0x2260],
            _ => [],
        };
        foreach (var oid in extra)
        {
            if (!ridoranaEnemies.TryGetValue(oid, out var enemies))
                ridoranaEnemies.Add(oid, enemies = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
            foreach (var actor in enemies.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
                yield return actor;
        }
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> RidoranaDangerPlayers(BozjaActor viewer)
    {
        if (!Active || !IsRidorana) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer)
                && Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
    }

    internal Vector3 RidoranaMarkerPoint(Vector3 position)
    {
        if (Arena is RectangleGeometry rect)
            return new(Math.Clamp(position.X, Center.X - rect.Width * .5f, Center.X + rect.Width * .5f),
                position.Y, Math.Clamp(position.Z, Center.Z - rect.Length * .5f, Center.Z + rect.Length * .5f));
        var offset = position - Center;
        offset.Y = 0;
        var lengthSq = offset.X * offset.X + offset.Z * offset.Z;
        return (Center + (lengthSq > SampleRadius * SampleRadius
            ? offset * SampleRadius * (1f / MathF.Sqrt(lengthSq)) : offset)) with { Y = position.Y };
    }
}
