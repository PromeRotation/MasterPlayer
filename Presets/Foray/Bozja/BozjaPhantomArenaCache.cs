using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

/// <summary>
/// Upstream Phantom reuses one AOEShapeCustom, so its polygon and distance queries each lock the first
/// origin they see. The lock lives on the owning encounter and is released by <see cref="Reset"/>.
/// </summary>
internal sealed class BozjaPhantomArenaCache
{
    internal Vector3? PolygonOrigin { get; set; }
    internal Vector3? DistanceOrigin { get; set; }
    internal void Reset() => PolygonOrigin = DistanceOrigin = null;
}
