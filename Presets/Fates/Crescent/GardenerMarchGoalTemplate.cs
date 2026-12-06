using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed record GardenerMarchGoalTemplate(
    CrescentFateEncounter Encounter,
    Vector3 Center,
    float Radius,
    Vector3 PlayerPos,
    float PlayerRot,
    ulong PlayerId) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal bool Check(Vector3 point) => Encounter.GardenerCandidateMarchSafe(PlayerPos, PlayerRot, point, PlayerId);
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new GardenerMarchGoalGeometry(this, Center);
}
