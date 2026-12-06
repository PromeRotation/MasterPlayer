using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentFoliosCovers
{
    private static readonly GeometryTemplate shape = new FanTemplate(30, MathF.PI);
    private (ulong Actor, SuperiorFlightAoe Aoe)? first;
    private (ulong Actor, SuperiorFlightAoe Aoe)? second;

    internal void Start(BozjaActor actor, DateTime activation)
    {
        var cast = actor.Cast!;
        if (cast.EffectSeen) return;
        var value = (actor.Actor.Id, new SuperiorFlightAoe(shape, actor.Actor.Position with { Y = 0 },
            cast.Rotation ?? 0, activation) { Danger = true });
        if (cast.ActionId == 0xB8C6) first = value;
        if (cast.ActionId == 0xB8C7) second = value;
    }

    internal void Finish(BozjaActor actor, ReplayCast cast, DateTime now)
    {
        if (cast.ActionId == 0xB8C6)
        {
            first = null;
            second = (actor.Actor.Id, new(shape, actor.Actor.Position with { Y = 0 },
                (cast.Rotation ?? 0) + 180f * (MathF.PI / 180f), now.AddSeconds(4.2d)) { Danger = true });
        }
        if (cast.ActionId == 0xB8C7) second = null;
    }

    internal void Destroy(ulong actor)
    {
        if (first?.Actor == actor) first = null;
        if (second?.Actor == actor) second = null;
    }

    internal void Update(DateTime now)
    {
        if (first is { } a && now > a.Aoe.Activation.AddSeconds(1d)) first = null;
        if (second is { } b && now > b.Aoe.Activation.AddSeconds(1d)) second = null;
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Update(now);
        if (first is { } a) yield return a.Aoe;
        if (second is { } b) yield return b.Aoe;
    }
}
