using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record DtExDonutSectorSdfTemplate(
    Vector3 Origin,
    float InnerRadius,
    float OuterRadius,
    float RotationRad,
    float HalfAngleRad,
    bool Inverted) : SbExSdfTemplate
{
    public override float Distance(float x, float z)
    {
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var distInner = InnerRadius - dist;
        var distOuter = dist - OuterRadius;
        var maxRadial = distOuter > distInner ? distOuter : distInner;

        var coneFactor = HalfAngleRad > MathF.PI * 0.5f ? -1f : 1f;
        var a90 = MathF.PI * 0.5f;
        var (nls, nlc) = MathF.SinCos(RotationRad + HalfAngleRad + a90);
        var (nrs, nrc) = MathF.SinCos(RotationRad - HalfAngleRad - a90);
        var distLeft = dx * (coneFactor * nls) + dz * (coneFactor * nlc);
        var distRight = dx * (coneFactor * nrs) + dz * (coneFactor * nrc);
        var conef = coneFactor * (distLeft > distRight ? distLeft : distRight);

        var sdf = maxRadial > conef ? maxRadial : conef;
        return Inverted ? -sdf : sdf;
    }
}
