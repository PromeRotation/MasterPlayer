using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class AlthykHydrorythmos
{
    private float rotation;
    private DateTime activation;
    internal int NumCasts { get; private set; }

    internal void Start(uint action, float spellRotation, DateTime finish)
    {
        if (action != 31296) return;
        rotation = spellRotation;
        activation = finish;
    }

    internal void Effect(uint action, DateTime now)
    {
        if (action is not (31296 or 31297)) return;
        ++NumCasts;
        activation = now.AddSeconds(2.1d);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(Vector3 center)
    {
        if (NumCasts > 0)
        {
            var (sin, cos) = Math.SinCos(rotation);
            var distance = 2.5f + ((NumCasts + 1) >> 1) * 5f;
            var offset = new Vector3((float)cos * distance, 0, -(float)sin * distance);
            yield return new(new RectangleTemplate(5, 50), center + offset, rotation, activation);
            yield return new(new RectangleTemplate(5, 50), center - offset, rotation, activation);
        }
        else if (activation != default)
            yield return new(new RectangleTemplate(10, 50), center, rotation, activation);
    }
}
