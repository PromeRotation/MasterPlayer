using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalHeat
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }
    private static readonly CircleTemplate outShape = new(8);
    private static readonly DonutTemplate inShape = new(8, 30);

    private static GeometryTemplate? Shape(uint action) => action switch
    {
        29607 => inShape,
        29609 => outShape,
        _ => null,
    };

    internal void Start(uint action, Vector3 location, float rotation, DateTime activation)
    {
        if (Shape(action) is { } shape)
            Aoes.Add(new(shape, location with { Y = 0 }, rotation, activation));
    }

    internal void Finish(uint action)
    {
        if (Shape(action) != null) Aoes.Clear();
    }

    internal void Effect(uint action)
    {
        if (Shape(action) != null) ++NumCasts;
    }

    internal void Clear()
    {
        Aoes.Clear();
        NumCasts = 0;
    }
}
