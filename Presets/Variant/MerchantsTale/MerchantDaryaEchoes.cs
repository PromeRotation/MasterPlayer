using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class MerchantDaryaEchoes
{
    private readonly List<BozjaActor> steeds = [];
    private readonly List<BozjaActor> stalwarts = [];
    internal readonly List<BozjaCast> Aoes = [];
    internal DateTime CastFinished;

    internal void Created(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x4A90) steeds.Add(actor);
        else if (actor.Actor.Oid == 0x4A91) stalwarts.Add(actor);
    }

    internal void Destroyed(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x4A90) steeds.Clear();
        else if (actor.Actor.Oid == 0x4A91) stalwarts.Clear();
    }

    internal void Vfx(BozjaActor actor, uint id, BozjaRule rule, Func<long> nextSerial)
    {
        if (actor.Actor.Oid != 0x4A8F || id is not (2741 or 2742)) return;
        var activation = CastFinished.AddSeconds(3.8d + Aoes.Count * 2d);
        foreach (var source in id == 2741 ? steeds : stalwarts)
            Aoes.Add(new(nextSerial(), rule, source, source.Actor.Position with { Y = 0 }, source.Actor.Rotation, activation)
                { ShapeOverride = RayRectangleTemplate.Symmetric(8, 40) });
    }

    internal void Finish()
    {
        if (Aoes.Count > 0) Aoes.RemoveAt(0);
    }

    internal IEnumerable<BozjaCast> Visible()
        => Aoes.Count == 0 ? [] : Aoes.Where(c => c.Activation == Aoes[0].Activation);

    internal void Clear()
    {
        steeds.Clear();
        stalwarts.Clear();
        Aoes.Clear();
        CastFinished = default;
    }
}
