using System.Numerics;
using MasterPlayer.Dodge;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonDefinition(uint BossOid, string Name, Func<Vector3, IGeometryShape> Arena, DungeonCastRule[] Casts, uint[] VisualActions, uint[]? PrimaryAliases = null);
