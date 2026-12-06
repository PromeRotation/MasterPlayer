using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal readonly record struct WindurstSafeWall(Vector3 Vertex1, Vector3 Vertex2);
