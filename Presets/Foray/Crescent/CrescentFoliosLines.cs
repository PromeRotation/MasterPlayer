using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentFoliosLines
{
    private static readonly GeometryTemplate shape = new RectangleTemplate(6, 100);
    private readonly List<(ulong Actor, SuperiorFlightAoe Aoe)> pending = [];
    private readonly HashSet<uint> seen = [];
    internal int NumCasts { get; private set; }

    internal void Start(BozjaActor actor, DateTime activation, DateTime now)
    {
        var cast = actor.Cast!;
        if (cast.EffectSeen) return;
        Update(now);
        var delta = cast.Location - actor.Actor.Position;
        if (activation <= now || delta.X * delta.X + delta.Z * delta.Z < .01f) return;
        if (pending.Count != 0 && Math.Abs((pending[0].Aoe.Activation - activation).TotalSeconds) > .5d)
            pending.Clear();
        var rotation = MathF.Round(MathF.Atan2(delta.X, delta.Z) / (MathF.PI / 2f)) * (MathF.PI / 2f);
        pending.Add((actor.Actor.Id, new(shape, actor.Actor.Position with { Y = 0 }, rotation, activation)));
        pending.Sort((a, b) => a.Aoe.Activation.CompareTo(b.Aoe.Activation));
    }

    internal void Finish(ulong actor, DateTime activation, bool effectSeen, DateTime now)
    {
        if (effectSeen || activation <= now.AddSeconds(.5d))
            pending.RemoveAll(p => p.Actor == actor && p.Aoe.Activation <= now.AddSeconds(.5d));
    }

    internal void Effect(ulong actor, uint sequence, DateTime now)
    {
        if (sequence != 0 && !seen.Add(sequence)) return;
        pending.RemoveAll(p => p.Actor == actor && p.Aoe.Activation <= now.AddSeconds(.5d));
        ++NumCasts;
    }

    internal void Remove(ulong actor) => pending.RemoveAll(p => p.Actor == actor);
    internal void Update(DateTime now) => pending.RemoveAll(p => now > p.Aoe.Activation.AddSeconds(2d));

    internal IEnumerable<SuperiorFlightAoe> Visible(DateTime now)
    {
        Update(now);
        if (pending.Count == 0) yield break;
        var deadline = pending[0].Aoe.Activation.AddSeconds(.25d);
        foreach (var (_, aoe) in pending)
        {
            aoe.Risky = aoe.Activation <= deadline;
            aoe.Danger = aoe.Risky;
            yield return aoe;
        }
    }
}
