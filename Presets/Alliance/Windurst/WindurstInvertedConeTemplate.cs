using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record WindurstInvertedConeTemplate(
    Vector3 Origin,
    float Radius,
    float Rotation,
    float HalfAngleRadians) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new WindurstInvertedConeGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var half = HalfAngleRadians;
        var factor = half > MathF.PI * .5f ? -1f : 1f;
        var (leftSin, leftCos) = Math.SinCos(Rotation + half);
        var (rightSin, rightCos) = Math.SinCos(Rotation - half);
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var left = dx * (factor * (float)leftCos) + dz * (-factor * (float)leftSin);
        var right = dx * (-factor * (float)rightCos) + dz * (factor * (float)rightSin);
        var side = factor * (left > right ? left : right);
        var outer = MathF.Sqrt(dx * dx + dz * dz) - Radius;
        return -(outer > side ? outer : side);
    }

    internal bool Contains(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var distSq = dx * dx + dz * dz;
        if (distSq > Radius * Radius)
            return true;
        if (distSq <= 1e-12f)
            return false;
        var (sin, cos) = Math.SinCos(Rotation);
        var dot = dx * (float)sin + dz * (float)cos;
        return dot < MathF.Sqrt(distSq) * MathF.Cos(HalfAngleRadians);
    }
}
