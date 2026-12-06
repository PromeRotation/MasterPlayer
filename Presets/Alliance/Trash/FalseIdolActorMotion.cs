using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolActorMotion
{
    private readonly Dictionary<BozjaActor, Vector4> previous = [];

    internal void BeginFrame(IEnumerable<BozjaActor> current)
    {
        // Removed originals keep their final previous pose, just as ActorState
        // stops ticking them while component lists can still retain them.
        foreach (var actor in current) previous[actor] = Pose(actor);
    }

    internal void Created(BozjaActor actor) => previous.TryAdd(actor, Pose(actor));

    internal bool Stationary(BozjaActor actor)
        => Pose(actor) - previous.GetValueOrDefault(actor, Pose(actor)) == default;

    private static Vector4 Pose(BozjaActor actor) => new(actor.Actor.Position, actor.Actor.Rotation);

    internal void Clear() => previous.Clear();
}
