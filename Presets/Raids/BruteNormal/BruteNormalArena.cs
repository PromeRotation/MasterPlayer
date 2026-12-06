using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BruteNormalArena
{
    internal static readonly Vector3 FirstCenter = new(100, 0, 100);
    internal static readonly Vector3 FinalCenter = new(100, 0, 5);
    internal static readonly Vector3 KnockbackCenter = new(100, 0, 50);
    internal static readonly IGeometryShape Knockback = BuildKnockback(0);
    internal static readonly IGeometryShape KnockbackInset = BuildKnockback(1);
    internal static readonly IGeometryShape KnockbackInsetRelative = new AllianceArenaGeometry(default,
        ((AllianceArenaGeometry)KnockbackInset).RelativeContours.ToArray(), null);

    internal static IGeometryShape DefaultAt(Vector3 center) => new RectangleGeometry(center, 0, 40, 40);
    internal static IGeometryShape FinalAt(Vector3 center) => new RectangleGeometry(center, 0, 25, 50);

    private static IGeometryShape BuildKnockback(float inset)
    {
        Vector2[] Rectangle(Vector3 position, float halfWidth, float halfHeight)
        {
            var p = new Vector2(position.X - KnockbackCenter.X, position.Z - KnockbackCenter.Z);
            return [p + new Vector2(-halfWidth, -halfHeight), p + new Vector2(halfWidth, -halfHeight),
                p + new Vector2(halfWidth, halfHeight), p + new Vector2(-halfWidth, halfHeight)];
        }
        Vector2[][] contours = [Rectangle(FirstCenter, 20 - inset, 20 - inset),
            Rectangle(FinalCenter, 12.5f - inset, 25 - inset)];
        return new AllianceArenaGeometry(KnockbackCenter, contours, DungeonPolygonFill.Create(contours));
    }
}
