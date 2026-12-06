using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Shared;

/// <summary>Outer rectangle minus inner rectangle, both centered on the arena; contours are shared per border kind.</summary>
internal sealed class RectBorderBounds
{
    internal RectBorderBounds(float outerX, float outerZ, float innerX, float innerZ)
    {
        OuterX = outerX;
        OuterZ = outerZ;
        InnerX = innerX;
        InnerZ = innerZ;
        Contours =
        [
            [new(outerX, outerZ), new(-outerX, outerZ), new(-outerX, -outerZ), new(outerX, -outerZ)],
            [new(-innerX, -innerZ), new(-innerX, innerZ), new(innerX, innerZ), new(innerX, -innerZ)],
        ];
        Triangles = DungeonPolygonFill.Create(Contours);
    }

    internal float OuterX { get; }
    internal float OuterZ { get; }
    internal float InnerX { get; }
    internal float InnerZ { get; }
    internal Vector2[][] Contours { get; }
    internal Vector2[][] Triangles { get; }
}
