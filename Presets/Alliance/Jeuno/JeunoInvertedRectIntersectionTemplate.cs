using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record JeunoInvertedRectIntersectionTemplate(
    JeunoInvertedRectTemplate[] Rects,
    Vector3 Center,
    float SampleRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new JeunoInvertedRectIntersectionGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var max = float.MinValue;
        for (var i = 0; i < Rects.Length; ++i)
        {
            var d = Rects[i].Distance(x, z);
            if (d > max)
                max = d;
        }
        return max;
    }

    internal bool Contains(float x, float z) => Distance(x, z) <= 0f;
}
