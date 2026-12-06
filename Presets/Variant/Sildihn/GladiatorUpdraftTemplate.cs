using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Source Check/Draw stay circular; inversion changes only the navigation SDF.
internal sealed record GladiatorUpdraftTemplate(bool Inverted) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.Circle;
    internal float Distance(Vector3 origin, float x, float z)
    {
        var distance = MathF.Sqrt((x - origin.X) * (x - origin.X) + (z - origin.Z) * (z - origin.Z)) - 6;
        return Inverted ? -distance : distance;
    }
    internal bool Check(Vector3 origin, Vector3 point)
    {
        var distance = (point.X - origin.X) * (point.X - origin.X) + (point.Z - origin.Z) * (point.Z - origin.Z);
        return distance <= 36;
    }
    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride) => new CircleGeometry(position, 6);
}
