using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record CrescentDualCutTemplate(Vector3 Origin, float Direction) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Rectangle;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentDualCutGeometry(Origin with { Y = position.Y }, Direction);
}
