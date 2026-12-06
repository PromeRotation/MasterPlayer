using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal abstract record SbExSdfTemplate : GeometryTemplate, ISbExDistanceTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public abstract float Distance(float x, float z);
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new SbExSdfGeometry(this, this, position);
}
