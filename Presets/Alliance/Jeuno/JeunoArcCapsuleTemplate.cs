using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record JeunoArcCapsuleTemplate : GeometryTemplate
{
    internal readonly Vector3 Start;
    internal readonly Vector3 OrbitCenter;
    internal readonly float AngularLengthRad;
    internal readonly float TubeRadius;
    private readonly float p0x, p0z, p1x, p1z, ox, oz, r, tube, coneFactor, nlX, nlZ, nrX, nrZ;

    internal JeunoArcCapsuleTemplate(Vector3 start, Vector3 orbitCenter, float angularLengthRad, float tubeRadius)
    {
        Start = start;
        OrbitCenter = orbitCenter;
        AngularLengthRad = angularLengthRad;
        TubeRadius = tubeRadius;

        p0x = start.X;
        p0z = start.Z;
        ox = orbitCenter.X;
        oz = orbitCenter.Z;
        var r0x = p0x - ox;
        var r0z = p0z - oz;
        r = MathF.Sqrt(r0x * r0x + r0z * r0z);
        var theta0 = MathF.Atan2(r0x, r0z);
        var theta1 = theta0 + angularLengthRad;
        var (s1, c1) = MathF.SinCos(theta1);
        p1x = ox + r * s1;
        p1z = oz + r * c1;
        tube = tubeRadius;
        var half = MathF.Abs(angularLengthRad) * 0.5f;
        coneFactor = half > MathF.PI * 0.5f ? -1f : 1f;
        var mid = theta0 + angularLengthRad * 0.5f;
        const float a90 = MathF.PI * 0.5f;
        var (nlSin, nlCos) = MathF.SinCos(mid + half + a90);
        var (nrSin, nrCos) = MathF.SinCos(mid - half - a90);
        nlX = coneFactor * nlSin;
        nlZ = coneFactor * nlCos;
        nrX = coneFactor * nrSin;
        nrZ = coneFactor * nrCos;
    }

    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new JeunoArcCapsuleGeometry(this, position.Y);

    internal float Distance(float x, float z)
    {
        var d0x = x - p0x;
        var d0z = z - p0z;
        var d0 = MathF.Sqrt(d0x * d0x + d0z * d0z) - tube;
        var d1x = x - p1x;
        var d1z = z - p1z;
        var d1 = MathF.Sqrt(d1x * d1x + d1z * d1z) - tube;
        var vx = x - ox;
        var vz = z - oz;
        var sL = vx * nlX + vz * nlZ;
        var sR = vx * nrX + vz * nrZ;
        var inWedge = coneFactor > 0f ? (sL <= 0f && sR <= 0f) : (sL >= 0f || sR >= 0f);
        var dBand = inWedge ? MathF.Abs(MathF.Sqrt(vx * vx + vz * vz) - r) - tube : float.MaxValue;
        var m = d0 < d1 ? d0 : d1;
        return dBand < m ? dBand : m;
    }

    internal float Distance(Vector3 pt) => Distance(pt.X, pt.Z);
    internal bool Contains(float x, float z) => Distance(x, z) <= 0f;
}
