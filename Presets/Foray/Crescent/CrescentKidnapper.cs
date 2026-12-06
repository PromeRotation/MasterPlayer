using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentKidnapper
{
    internal Dictionary<ulong, DateTime> BloomClocks { get; } = [];
    internal List<CrescentDisplacement> Gusts { get; } = [];
    private static readonly GeometryTemplate shape = RayRectangleTemplate.Symmetric(60, 60);
    internal int NumCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime activation)
    {
        var cast = actor.Cast!;
        if (cast.ActionId == 0xB953 && actor.Actor.Oid == 0x4BE3)
            BloomClocks[actor.Actor.Id] = activation;
        if (cast.ActionId != 0xBC7A || cast.EffectSeen) return;
        Gusts.RemoveAll(source => source.Actor == actor.Actor.Id);
        Gusts.Add(new(cast.Location, 24, activation.AddSeconds(.60d), shape, cast.Rotation ?? 0, actor.Actor.Id, 2));
    }

    internal void Effect(uint action)
    {
        if (action != 0xB950) return;
        Gusts.Clear();
        ++NumCasts;
    }

    internal void Prune(DateTime now)
        => Gusts.RemoveAll(source => now > source.Activation.AddSeconds(1d));
}
