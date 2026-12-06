using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal static class GardenerStatusExtensions
{
    internal static DateTime ExpireOrFallback(this ReplayStatus status, DateTime now)
        => status.ExpiresAt == default ? now.AddSeconds(10d) : status.ExpiresAt;
}
