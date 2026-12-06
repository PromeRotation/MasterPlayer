using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

// These are three independent source queues. Only their matching real Effects
// consume them; a watched cast ending or a prediction expiring does not.
internal sealed class SuperiorFlightAoes
{
    internal List<SuperiorFlightAoe> Crosses { get; } = [];
    internal List<SuperiorFlightAoe> Turns { get; } = [];
    internal List<SuperiorFlightAoe> Swipes { get; } = [];

    internal void Start(uint action, Vector3 location, float rotation, DateTime now, float npcRemaining)
    {
        if (action == 20416)
        {
            var at = now.AddSeconds(npcRemaining + 2.1d);
            // Source Angle arrays include their measured offsets.
            Crosses.Add(new(new DungeonCrossTemplate(20, 2.5f), location, 44.998f * MathConstants.DegToRad, at));
            Crosses.Add(new(new DungeonCrossTemplate(20, 2.5f), location, -.003f * MathConstants.DegToRad, at));
        }
        var turn = action switch
        {
            20393 or 21777 or 21779 => -1,
            20394 or 21778 or 21780 => 1,
            _ => 0,
        };
        if (turn != 0)
            Turns.Add(new(RayRectangleTemplate.Symmetric(260, 30), location,
                rotation + turn * (90f * MathConstants.DegToRad), now.AddSeconds(npcRemaining + 1.4d)));
        var swipe = action switch
        {
            20396 or 21775 => -1,
            20397 or 21774 => 1,
            _ => 0,
        };
        if (swipe != 0)
            Swipes.Add(new(RayRectangleTemplate.Symmetric(220, 30), location,
                rotation + swipe * (90f * MathConstants.DegToRad), now.AddSeconds(npcRemaining + .5d), risky: false));
    }

    internal IEnumerable<SuperiorFlightAoe> VisibleSwipes()
    {
        if (Swipes.Count == 0) yield break;
        var first = Swipes[0];
        first.Risky = true;
        if (Swipes.Count > 1) first.Danger = true;
        for (var i = 0; i < Math.Min(2, Swipes.Count); ++i) yield return Swipes[i];
    }

    internal void Effect(uint action)
    {
        if (action == 20417 && Crosses.Count != 0) Crosses.RemoveAt(0);
        if (action is 20589 or 20590) Turns.Clear();
        if (action is 20591 or 20592 && Swipes.Count != 0) Swipes.RemoveAt(0);
    }

    internal void Clear()
    {
        Crosses.Clear();
        Turns.Clear();
        Swipes.Clear();
    }
}
