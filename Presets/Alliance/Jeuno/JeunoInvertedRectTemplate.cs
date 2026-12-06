using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record JeunoInvertedRectTemplate(
    Vector3 Origin,
    float Rotation,
    float LenFront,
    float LenBack,
    float HalfWidth,
    Vector2? ExactDir = null) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new JeunoInvertedRectGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var (dirX, dirZ) = ExactDir is { } d ? (d.X, d.Y) : MathF.SinCos(Rotation);
        var px = x - Origin.X;
        var pz = z - Origin.Z;
        var parr = px * dirX + pz * dirZ;
        var ortho = px * dirZ - pz * dirX;
        var maxParr = MathF.Max(parr - LenFront, -parr - LenBack);
        var maxOrtho = MathF.Max(ortho - HalfWidth, -ortho - HalfWidth);
        return -(maxParr > maxOrtho ? maxParr : maxOrtho);
    }

    internal bool Contains(float x, float z) => Distance(x, z) <= 0f;
}
