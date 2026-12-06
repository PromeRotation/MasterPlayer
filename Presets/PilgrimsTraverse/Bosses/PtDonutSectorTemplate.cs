using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.PilgrimsTraverse;

internal sealed record PtDonutSectorTemplate(float Inner, float Outer, float Angle) : GeometryTemplate, IDangerInflatableTemplate
{
    public GeometryTemplate Inflate(float margin) => this with { Inner = MathF.Max(0, Inner - margin), Outer = Outer + margin };

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new PtDonutSectorGeometry(position, rotation, Inner, Outer, Angle);
}
