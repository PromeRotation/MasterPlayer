using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// These are the three source GoalZones plus CE209's weak rim preference.
// Keep source boolean checks separate from the host's positive goal priority.
internal sealed record CrescentPreferenceTemplate(Vector3 Center, float Radius, Vector3[] Blades,
    BozjaZone[] Risky, BozjaZone? Stage, bool RequireStage = false, bool Rim = false,
    CrescentPreferenceTemplate[]? Sources = null, int Mask = 0) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal bool Check(Vector3 point)
    {
        if (Sources != null)
        {
            for (var i = 0; i < Sources.Length; ++i)
                if (Sources[i].Check(point) != ((Mask & (1 << i)) != 0)) return false;
            return true;
        }
        if (Rim)
        {
            var x = point.X - Center.X;
            var z = point.Z - Center.Z;
            return x * x + z * z is >= 289f and <= 361f;
        }
        if (RequireStage && (Stage == null || !Inside(Stage, point))) return false;
        return Blades.All(p =>
        {
            var x = point.X - p.X;
            var z = point.Z - p.Z;
            return x * x + z * z > 49f;
        }) && Risky.All(a => !Inside(a, point));
    }

    private static bool Inside(BozjaZone zone, Vector3 point)
        => DungeonSourceGeometry.Contains(zone.Shape!, zone.Origin, zone.Rotation, point);

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentPreferenceGeometry(this, position);
}
