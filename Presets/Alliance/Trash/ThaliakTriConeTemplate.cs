using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ThaliakTriConeTemplate(float SideLength, float HalfAngleRadians = 30f * (MathF.PI / 180f)) : GeometryTemplate
{
    public override GeometryKind Kind => GeometryKind.WorldPolygon;

    private (Vector2 B, Vector2 C) Directions(float rotation)
    {
        var (s1, c1) = Math.SinCos(rotation + HalfAngleRadians);
        var (s2, c2) = Math.SinCos(rotation - HalfAngleRadians);
        return (new(SideLength * (float)s1, SideLength * (float)c1),
            new(SideLength * (float)s2, SideLength * (float)c2));
    }

    public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
    {
        var (b, c) = Directions(rotation);
        return new WorldPolygonGeometry([position, position + new Vector3(b.X, 0, b.Y), position + new Vector3(c.X, 0, c.Y)]);
    }

    internal bool Check(Vector3 origin, float rotation, Vector3 point)
    {
        var (b, c) = Directions(rotation);
        // Check uses rounded world vertices; SDTri uses relative edge normals.
        b += new Vector2(origin.X, origin.Z);
        c += new Vector2(origin.X, origin.Z);
        var s = (b.X - origin.X) * (point.Z - origin.Z) - (b.Y - origin.Z) * (point.X - origin.X);
        var t = (c.X - b.X) * (point.Z - b.Y) - (c.Y - b.Y) * (point.X - b.X);
        if ((s < 0) != (t < 0) && s != 0 && t != 0) return false;
        var d = (origin.X - c.X) * (point.Z - c.Y) - (origin.Z - c.Y) * (point.X - c.X);
        return d == 0 || (d < 0) == (s + t <= 0);
    }

    internal (Vector2 Origin, Vector2 Normal)[] Planes(Vector3 origin, float rotation)
    {
        var (b, c) = Directions(rotation);
        var ab = b;
        var bc = c - b;
        var ca = -c;
        static Vector2 Normal(Vector2 edge)
        {
            var inverse = 1f / MathF.Sqrt(edge.X * edge.X + edge.Y * edge.Y);
            return new(edge.Y * inverse, -edge.X * inverse);
        }
        var n1 = Normal(ab);
        var n2 = Normal(bc);
        var n3 = Normal(ca);
        if (ab.X * bc.Y - ab.Y * bc.X < 0) { n1 = -n1; n2 = -n2; n3 = -n3; }
        b += new Vector2(origin.X, origin.Z);
        c += new Vector2(origin.X, origin.Z);
        return [(new(origin.X, origin.Z), n1), (b, n2), (c, n3)];
    }

    internal float Distance(Vector3 origin, float rotation, float x, float z)
    {
        var planes = Planes(origin, rotation);
        var d1 = planes[0].Normal.X * (x - planes[0].Origin.X) + planes[0].Normal.Y * (z - planes[0].Origin.Y);
        var d2 = planes[1].Normal.X * (x - planes[1].Origin.X) + planes[1].Normal.Y * (z - planes[1].Origin.Y);
        var d3 = planes[2].Normal.X * (x - planes[2].Origin.X) + planes[2].Normal.Y * (z - planes[2].Origin.Y);
        var max = d1 > d2 ? d1 : d2;
        return max > d3 ? max : d3;
    }
}
