using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedThrownSwords
{
    private readonly List<(ulong Actor, SuperiorFlightAoe Aoe)> casts = [];
    internal IEnumerable<SuperiorFlightAoe> Displayed => casts.Select(c => c.Aoe);

    internal void Start(ulong actor, uint action, Vector3 position, Vector3 location, DateTime activation)
    {
        if (action is not (50525 or 50526)) return;
        var delta = location - position;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        casts.Add((actor, new(RayRectangleTemplate.Symmetric(7, length), position,
            MathF.Atan2(delta.X, delta.Z), activation)));
    }

    internal void Finish(ulong actor, uint action)
    {
        if (action is 50525 or 50526) casts.RemoveAll(c => c.Actor == actor);
    }

    internal IEnumerable<SuperiorFlightAoe> Navigation => casts.Select(c =>
        new SuperiorFlightAoe(RayRectangleTemplate.Symmetric(7, 24), c.Aoe.Origin, c.Aoe.Rotation, c.Aoe.Activation));
}
