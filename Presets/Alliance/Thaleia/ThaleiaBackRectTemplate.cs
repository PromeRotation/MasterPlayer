using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ThaleiaBackRectTemplate(float HalfWidth, float LengthFront, float LengthBack) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.RayRectangle;

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        var (s, c) = MathF.SinCos(rotation);
        return RayRectangleTemplate.Symmetric(HalfWidth * 2f, (lengthOverride ?? LengthFront) + LengthBack)
            .Resolve(position - new Vector3(LengthBack * s, 0f, LengthBack * c), rotation, null);
    }

    internal float Distance(Vector3 origin, float rotation, float x, float z)
    {
        var dx = x - origin.X;
        var dz = z - origin.Z;
        var (s, c) = MathF.SinCos(rotation);
        var along = dx * s + dz * c;
        var side = dx * c - dz * s;
        return MathF.Max(MathF.Max(along - LengthFront, -LengthBack - along), MathF.Abs(side) - HalfWidth);
    }
}
