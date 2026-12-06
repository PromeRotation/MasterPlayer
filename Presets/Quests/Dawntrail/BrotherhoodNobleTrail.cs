using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class BrotherhoodNobleTrail
{
    internal SuperiorFlightAoe[] Aoes { get; private set; } = [];
    internal IEnumerable<SuperiorFlightAoe> Visible(bool primaryTargetable) => primaryTargetable ? Aoes : [];

    internal void Start(uint action, Vector3 sourcePosition, Vector3 targetPosition, DateTime activation)
    {
        if (action != 37218) return;
        var dx = targetPosition.X - sourcePosition.X;
        var dz = targetPosition.Z - sourcePosition.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        Aoes = [new(RayRectangleTemplate.Symmetric(20, length), sourcePosition with { Y = 0 },
            MathF.Atan2(dx, dz), activation)];
    }

    internal void Finish(uint action)
    {
        if (action == 37218) Aoes = [];
    }
}
