using System.Numerics;
using MasterPlayer.Dodge;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonCastRule(uint Action, uint CasterOid, string Name, GeometryTemplate? Shape, string? Hint = null, string? PartyAoe = null);
