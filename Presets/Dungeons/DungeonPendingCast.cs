using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonPendingCast(ulong Source, DungeonCastRule Rule, Vector3 Location, float Rotation, DateTime StartedAt, DateTime FinishAt, ulong TargetId = 0)
{
    public bool EffectSeen { get; set; }
    public bool UntilObservedEnd { get; init; }
    public bool Observed { get; set; }
    public Vector3? SourcePosition { get; init; }
    public DateTime FinishEventBoundary { get; init; }
    public DateTime? InputFinishAt { get; init; }
}
