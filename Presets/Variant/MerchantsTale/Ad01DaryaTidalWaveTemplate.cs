using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record Ad01DaryaTidalWaveTemplate(Vector3 Origin, float DirX, float DirZ, float LenFront, float LenBack, float HalfWidth) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    internal float Distance(float x, float z)
    {
        var normalX = DirZ;
        var normalZ = -DirX;
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var distParr = dx * DirX + dz * DirZ;
        var distOrtho = dx * normalX + dz * normalZ;
        var distFront = distParr - LenFront;
        var distBack = -distParr - LenBack;
        var distLeft = distOrtho - HalfWidth;
        var distRight = -distOrtho - HalfWidth;
        var maxParr = distFront > distBack ? distFront : distBack;
        var maxOrtho = distLeft > distRight ? distLeft : distRight;
        return maxParr > maxOrtho ? maxParr : maxOrtho;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        var offset = (LenFront - LenBack) * 0.5f;
        var center = new Vector3(Origin.X + DirX * offset, position.Y, Origin.Z + DirZ * offset);
        return new RectangleGeometry(center, MathF.Atan2(DirX, DirZ), HalfWidth * 2f, LenFront + LenBack);
    }
}
