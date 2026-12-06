using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonCastObservation(uint Action, Vector3 Location, float? Rotation, DateTime StartedAt, DateTime FinishAt, ulong TargetId = 0, Vector3? SourcePosition = null, float? TotalTime = null, bool? IsSpell = null);
