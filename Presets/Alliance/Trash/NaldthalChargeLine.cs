using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record NaldthalChargeLine(Vector3 Origin, Vector3 Direction, float HalfWidth, float Length = 40)
{
    internal bool Contains(Vector3 point)
    {
        var delta = point - Origin;
        var along = delta.X * Direction.X + delta.Z * Direction.Z;
        var side = delta.X * Direction.Z - delta.Z * Direction.X;
        return along >= 0 && along <= Length && Math.Abs(side) <= HalfWidth;
    }

    internal float InvertedDistance(Vector3 point)
    {
        var delta = point - Origin;
        var along = delta.X * Direction.X + delta.Z * Direction.Z;
        var side = delta.X * Direction.Z - delta.Z * Direction.X;
        var front = along - Length;
        var back = -along;
        var left = side - HalfWidth;
        var right = -side - HalfWidth;
        var parallel = front > back ? front : back;
        var orthogonal = left > right ? left : right;
        return parallel > orthogonal ? -parallel : -orthogonal;
    }

    internal Vector3[] Contour(float height)
    {
        // Invert the original axes without a second normalization. Raw source
        // dot predicates and host rectangle normalization differ at the edge.
        var norm = (double)Direction.X * Direction.X + (double)Direction.Z * Direction.Z;
        if (!(norm > 0)) return [Origin with { Y = height }, Origin with { Y = height },
            Origin with { Y = height }, Origin with { Y = height }];
        return [Point(0, -HalfWidth), Point(Length, -HalfWidth), Point(Length, HalfWidth), Point(0, HalfWidth)];

        Vector3 Point(float along, float side) => new(
            (float)(Origin.X + (along * (double)Direction.X + side * (double)Direction.Z) / norm), height,
            (float)(Origin.Z + (along * (double)Direction.Z - side * (double)Direction.X) / norm));
    }
}
