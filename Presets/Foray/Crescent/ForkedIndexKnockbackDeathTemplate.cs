using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ForkedIndexKnockbackDeathTemplate(IGeometryShape ArenaBounds) : SbExSdfTemplate
{
    private const float RadiusSq = 10f * 10f;
    private const float KnockbackDistance = 9f;

    public override float Distance(float x, float z)
    {
        var origins = ForkedNormalIndexCatalog.PhantomPositions;
        for (var i = 0; i < origins.Length; ++i)
        {
            var ox = x - origins[i].X;
            var oz = z - origins[i].Z;
            var lenSq = ox * ox + oz * oz;
            if (lenSq <= RadiusSq)
            {
                if (lenSq <= 1e-4f)
                    return 1f;
                var invLen = 1f / MathF.Sqrt(lenSq);
                var projected = new Vector3(x + KnockbackDistance * (ox * invLen), 0f, z + KnockbackDistance * (oz * invLen));
                if (ArenaBounds.Contains(projected, 0f))
                    return 1f;
            }
        }
        return 0f;
    }
}
