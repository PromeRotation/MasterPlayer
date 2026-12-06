using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ThaliakKosmos
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal int NumCasts { get; private set; }

    internal void Map(byte index, uint state, bool tutorialDone, DateTime now)
    {
        if (state != 0x00020001) return;
        var offset = tutorialDone
            ? index switch { 0x13 => 12, 0x12 => 18, 0x11 => 24, _ => -1 }
            : index switch { 0x12 => 0, 0x14 => 4, 0x15 => 8, _ => -1 };
        if (offset < 0) return;
        var count = tutorialDone ? 6 : 4;
        for (var i = offset; i < offset + count; ++i)
        {
            var entry = ThaliakPatterns.Combos[i];
            Aoes.Add(new(entry.Shape, DungeonEncounter.QuantizedDungeonPosition(entry.Position), entry.Rotation, now.AddSeconds(7.9d)));
        }
    }

    internal void Effect(uint action)
    {
        if (action != 35022) return;
        // Unlike Hieroglyphika, this counts even when the raw list is empty.
        Aoes.Clear();
        ++NumCasts;
    }
}
