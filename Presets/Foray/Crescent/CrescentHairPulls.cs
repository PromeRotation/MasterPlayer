using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHairPulls
{
    internal List<CrescentDisplacement> Weaves { get; } = [];
    internal List<CrescentDisplacement> Shears { get; } = [];
    private readonly HashSet<uint> sequences = [];
    internal bool MissingRotation { get; private set; }
    internal int WeaveNumCasts { get; private set; }
    internal int ShearNumCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime activation, DateTime shearActivation)
    {
        var cast = actor.Cast!;
        if (cast.ActionId is 0xB7E0 or 0xB7E6)
            Weaves.Add(new(cast.Location with { Y = 0 }, 60, activation, new CircleTemplate(6),
                cast.Rotation ?? 0, actor.Actor.Id, 1));
        if (cast.ActionId == 0xB7E5 && !cast.EffectSeen)
        {
            Shears.RemoveAll(s => s.Actor == actor.Actor.Id);
            Shears.Add(new(actor.Actor.Position with { Y = 0 }, 60, shearActivation, new DungeonCrossTemplate(60, 2),
                cast.Rotation ?? 0, actor.Actor.Id, 1));
            Shears.Sort((a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    internal void Finish(ulong actor)
    {
        var index = Weaves.FindIndex(s => s.Actor == actor);
        if (index >= 0) Weaves.RemoveAt(index);
    }

    internal void Effect(BozjaActor actor, uint action, uint sequence, ushort? rotation)
    {
        if (action is 0xB7E0 or 0xB7E6) ++WeaveNumCasts;
        if (action != 0xB9EF || sequence != 0 && !sequences.Add(sequence)) return;
        ++ShearNumCasts;
        if (rotation == null)
        {
            MissingRotation = Shears.Count != 0;
            return;
        }
        MissingRotation = false;
        var angle = rotation.Value * (float)(1d / 65535 * 2 * Math.PI) - MathF.PI;
        var index = Shears.FindIndex(s => Math.Abs(s.Origin.X - actor.Actor.Position.X) <= .5f
            && Math.Abs(s.Origin.Z - actor.Actor.Position.Z) <= .5f
            && Math.Abs(Normalize(s.Rotation - angle)) <= 2f * (MathF.PI / 180f));
        if (index >= 0) Shears.RemoveAt(index);
    }

    internal void Destroyed(ulong actor) => Shears.RemoveAll(s => s.Actor == actor);
    internal void Prune(DateTime now)
    {
        Shears.RemoveAll(s => now > s.Activation.AddSeconds(1d));
        if (Shears.Count == 0) MissingRotation = false;
    }

    private static float Normalize(float angle)
    {
        while (angle < -MathF.PI) angle += 2 * MathF.PI;
        while (angle > MathF.PI) angle -= 2 * MathF.PI;
        return angle;
    }
}
