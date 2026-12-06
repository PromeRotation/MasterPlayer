using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record BozjaDuelInvertedConeIntersectionTemplate(
    WindurstInvertedConeTemplate[] Cones,
    Vector3 Center,
    float SampleRadius) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new BozjaDuelInvertedConeIntersectionGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var max = float.MinValue;
        for (var i = 0; i < Cones.Length; ++i)
        {
            var c = Cones[i];
            var half = c.HalfAngleRadians;
            var factor = half > MathF.PI * 0.5f ? -1f : 1f;
            var (leftSin, leftCos) = MathF.SinCos(c.Rotation + half);
            var (rightSin, rightCos) = MathF.SinCos(c.Rotation - half);
            var nlX = factor * leftCos;
            var nlZ = factor * -leftSin;
            var nrX = factor * -rightCos;
            var nrZ = factor * rightSin;
            var dx = x - c.Origin.X;
            var dz = z - c.Origin.Z;
            var distOuter = MathF.Sqrt(dx * dx + dz * dz) - c.Radius;
            var distLeft = dx * nlX + dz * nlZ;
            var distRight = dx * nrX + dz * nrZ;
            var maxSideDist = distLeft > distRight ? distLeft : distRight;
            var conef = factor * maxSideDist;
            var d = distOuter > conef ? -distOuter : -conef;
            if (d > max)
                max = d;
        }
        return max;
    }

    internal bool Contains(float x, float z) => Distance(x, z) <= 0f;
}
