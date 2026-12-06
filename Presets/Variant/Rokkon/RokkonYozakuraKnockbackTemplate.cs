using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RokkonYozakuraKnockbackTemplate(Vector3 Origin, Vector3[] Mud) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;
    internal float Distance(float x, float z)
    {
        var distance = float.MaxValue;
        foreach (var mud in Mud)
        {
            var angle = MathF.Atan2(mud.X - Origin.X, mud.Z - Origin.Z);
            var next = new BozjaZone("", "", default, new FanTemplate(20, 40f * (MathF.PI / 180f)), Origin, angle).Distance(x, z);
            if (next < distance) distance = next;
        }
        var dx = x - Origin.X;
        var dz = z - Origin.Z;
        var inverseCircle = 5 - MathF.Sqrt(dx * dx + dz * dz);
        if (inverseCircle < distance) distance = inverseCircle;
        return distance;
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        => throw new InvalidOperationException("Yozakura knockback union uses navigation conversion.");
}
