using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Source AOEShapeRect applies its offset to drawing and distance, but not Check.
internal sealed record BomberLariatTemplate(float Offset) : GeometryTemplate
{
    internal MokoSpearTemplate Rectangle { get; } = new(20, 5, 30);
    public override GeometryKind Kind => GeometryKind.Rectangle;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new BomberLariatGeometry(this, position, rotation);
}
