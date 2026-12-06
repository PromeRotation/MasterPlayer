using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// These two CE constraints deliberately return the source's boolean 0/1.
internal sealed record CrescentKnockbackTemplate(Vector3 Center, Vector3 Origin, float Distance, float Radius,
    (Vector3 Origin, float Rotation)[] Rects, Vector3[]? Circles = null, float CircleRadius = 18) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal Vector3 Project(Vector3 point)
    {
        var delta = point - Origin;
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        var direction = length > 0 ? delta * (1f / length) : default;
        return point + Distance * direction;
    }
    internal float SourceDistance(float x, float z)
    {
        var p = Project(new(x, 0, z));
        var dx = p.X - Center.X;
        var dz = p.Z - Center.Z;
        if (!(dx * dx + dz * dz <= Radius * Radius)) return 0;
        foreach (var center in Circles ?? [])
        {
            var cx = p.X - center.X;
            var cz = p.Z - center.Z;
            if (cx * cx + cz * cz <= CircleRadius * CircleRadius) return 0;
        }
        foreach (var rect in Rects)
        {
            var (sin, cos) = Math.SinCos(rect.Rotation);
            var rx = p.X - rect.Origin.X;
            var rz = p.Z - rect.Origin.Z;
            var along = rx * (float)sin + rz * (float)cos;
            var side = rx * (float)cos + rz * -(float)sin;
            if (along >= 0 && along <= 60 && MathF.Abs(side) <= 4) return 0;
        }
        return 1;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => new CrescentKnockbackGeometry(this, position.Y);
}
