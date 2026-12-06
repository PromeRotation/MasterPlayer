using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonDamagePrediction(ulong TargetId, int PartySlot, string Role, string Name, DateTime Activation, string DamageType);
