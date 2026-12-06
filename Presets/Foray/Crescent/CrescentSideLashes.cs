using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentSideLashes
{
    private readonly List<(uint Action, ulong Actor, SuperiorFlightAoe Aoe)> lashes = [];

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var action = actor.Cast!.ActionId;
        var offset = action == 0xB875 ? -MathF.PI / 2 : action == 0xC241 ? MathF.PI / 2 : 0;
        if (offset == 0 || actor.Cast.EffectSeen || activation <= now) return;
        var rotation = actor.Actor.Rotation + offset;
        var (sin, cos) = MathF.SinCos(rotation);
        var origin = actor.Actor.Position + new Vector3(sin, 0, cos) * 5;
        var aoe = new SuperiorFlightAoe(new FanTemplate(30, MathF.PI), origin with { Y = 0 }, rotation, activation);
        var index = lashes.FindIndex(l => l.Action == action && l.Actor == actor.Actor.Id);
        if (index >= 0) lashes[index] = (action, actor.Actor.Id, aoe);
        else lashes.Add((action, actor.Actor.Id, aoe));
    }

    internal void Effect(uint action, ulong actor)
    {
        if (action is 0xB875 or 0xC241) lashes.RemoveAll(l => l.Action == action && l.Actor == actor);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Prune(now);
        return lashes.Select(l => l.Aoe);
    }

    internal void Prune(DateTime now) => lashes.RemoveAll(l => now > l.Aoe.Activation.AddSeconds(2d));
}
