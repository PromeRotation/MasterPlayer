using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonCapsuleTemplate(float Radius, float Length) : GeometryTemplate, IDangerInflatableTemplate
{
    public GeometryTemplate Inflate(float margin) => this with { Radius = Radius + margin };

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new DungeonCapsuleGeometry(position, rotation, Radius, lengthOverride ?? Length);
}
