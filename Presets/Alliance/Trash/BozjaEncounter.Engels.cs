using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEngels => Definition.Key == "A13MarxEngels";

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> EngelsPriorityPlayers(BozjaActor viewer)
    {
        if (!Active || !IsEngels) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                && !ReferenceEquals(actor, viewer))
            {
                var spread = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
                if (spread || ArtChasers.Any(c => ReferenceEquals(c.Target, actor)))
                    yield return (member.Slot, actor, spread);
            }
    }

    private void EngelsMap(byte index, uint state)
    {
        if (!Active || !IsEngels || index != 0x0B || state != 0x00020001) return;
        Center = EngelsCatalog.SecondCenter;
        Arena = new RectangleGeometry(Center, 0, 60, 60);
        Casts.RemoveAll(c => c.Rule.Kind == BozjaRuleKind.EngelsArena);
    }

    private IEnumerable<BozjaZone> EngelsNavigation(BozjaRule rule)
    {
        if (rule.Kind != BozjaRuleKind.EngelsArena) yield break;
        foreach (var cast in Casts.Where(c => c.Rule == rule))
            yield return new($"engels/transition/{cast.Generation}", rule.Component, cast.Activation,
                new EngelsTransitionTemplate(), cast.Origin, 0);
    }
}
