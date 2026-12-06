using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMustadio => Definition.Key == "A31Mustadio";
    internal bool HasMustadioDrawing => IsMustadio && Primary != null && !Completed;
    internal bool IsAgrias => Definition.Key == "A32Agrias";
    internal bool HasAgriasDrawing => IsAgrias && Primary != null && !Completed;
    internal string OrbonneMarkerGroup => Definition.Key switch
    {
        "A31Mustadio" => "mustadio",
        "A32Agrias" => "agrias",
        _ => "ultima",
    };

    internal Vector3 MustadioMarkerPoint(Vector3 point)
    {
        // ArenaBoundsSquare clamps in its original float orientation basis.
        var (s, c) = Math.SinCos(MustadioCatalog.ROTATION);
        var direction = new Vector2((float)s, (float)c);
        var left = new Vector2(direction.Y, -direction.X);
        var offset = new Vector2(point.X - Center.X, point.Z - Center.Z);
        var x = Math.Clamp(offset.X * left.X + offset.Y * left.Y, -30, 30);
        var z = Math.Clamp(offset.X * direction.X + offset.Y * direction.Y, -30, 30);
        var clamped = left * x + direction * z;
        return Center + new Vector3(clamped.X, 0, clamped.Y);
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> OrbonnePriorityPlayers(BozjaActor viewer)
    {
        if (!(IsMustadio || IsAgrias || IsUltimaAlliance) || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            if (Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
        }
    }
}
