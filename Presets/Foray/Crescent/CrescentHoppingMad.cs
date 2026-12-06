using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHoppingMad
{
    private static readonly CircleTemplate small = new(8), medium = new(16), big = new(24);
    private static readonly DonutTemplate smallDonut = new(8, 60), mediumDonut = new(16, 60), bigDonut = new(24, 60);
    internal List<SuperiorFlightAoe> Pending { get; } = [];

    internal IEnumerable<SuperiorFlightAoe> Visible(bool outburstCasters)
    {
        if (Pending.Count == 0) return [];
        Pending[0].Risky = true;
        if (outburstCasters) return Pending.Take(1);
        if (Pending.Count > 1) Pending[0].Danger = true;
        return Pending;
    }

    internal void Start(uint action, Vector3 location, DateTime now, float remaining)
    {
        var shape = action switch
        {
            37323 or 37041 => small,
            30872 => big,
            30873 => medium,
            _ => null,
        };
        if (shape == null) return;
        void Add(GeometryTemplate value, double delay = 0)
            => Pending.Add(new(value, location with { Y = 0 }, 0, now.AddSeconds(remaining + delay), false));
        Add(shape);
        if (action == 37323) { Add(smallDonut, 2.1f); return; }
        if (ReferenceEquals(shape, big)) Add(bigDonut, 2.1d);
        if (Pending.Count == 4)
        {
            var values = Pending.ToArray();
            BozjaEncounter.SortActivations(values, 0, values.Length - 1, a => a.Activation);
            Pending.Clear();
            Pending.AddRange(values);
        }
    }

    internal void Effect(uint action)
    {
        if (Pending.Count != 0 && action is 37323 or 30872 or 30873 or 37041 or 37807 or 37805 or 37806)
            Pending.RemoveAt(0);
        CircleTemplate? circle = action switch { 37805 => medium, 37806 => small, _ => null };
        if (circle == null) return;
        var aoe = Pending.FirstOrDefault(a => ReferenceEquals(a.Shape, circle));
        if (aoe != null)
            Pending.Insert(1, new(action == 37805 ? mediumDonut : smallDonut, aoe.Origin, 0,
                aoe.Activation.AddSeconds(2.1d), false));
    }
}
