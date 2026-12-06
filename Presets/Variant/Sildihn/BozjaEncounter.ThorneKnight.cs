using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsThorneKnight => Definition.Key == "V15ThorneKnight";
    internal int ThorneSpringCasts { get; private set; }
    internal string? ThorneInputError { get; private set; }

    private void ClearThorneKnight()
    {
        ThorneSpringCasts = 0;
        ThorneInputError = null;
    }

    private void ThorneMap(byte index, uint state)
    {
        if (!IsThorneKnight || !Active || state != 0x00020001 || Primary == null) return;
        if (index > 3) throw new NullReferenceException("SpringToLife map index has no source position array.");
        Vector2[][] positions =
        [
            [new(263, -235), new(280, -252), new(271.5f, -243.5f)],
            [new(294, -256), new(311, -239), new(302.5f, -247.5f)],
            [new(275.5f, -212), new(284, -203.5f), new(267, -220.5f)],
            [new(315, -225), new(306.5f, -216.5f), new(298, -208)],
        ];
        float[] rotations = [44.998f, -45.003f, 134.999f, -135.005f];
        var rule = Definition.Rules[0];
        foreach (var point in positions[index])
            Casts.Add(new(++serial, rule, Primary,
                DungeonEncounter.QuantizedDungeonPosition(new(point.X, 0, point.Y)),
                rotations[index] * (MathF.PI / 180f), Now.AddSeconds(3.7d)) { Action = 1 });
    }

    private void ThorneEffect(BozjaActor source, uint action, ushort? rotationInt)
    {
        if (!IsThorneKnight || !Active) return;
        if (action == 28966)
        {
            if (rotationInt is not { } raw)
            {
                ThorneInputError = "ActivatePuppetVisual effect lacks packet rotation";
                return;
            }
            ThorneInputError = null;
            Casts.Add(new(++serial, Definition.Rules[0], source,
                DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position),
                raw * (float)(1d / 65535 * 2 * Math.PI) - MathF.PI, Now.AddSeconds(2.9d)));
        }
        else if (action is 28919 or 28920)
        {
            ++ThorneSpringCasts;
            if (action == 28919 && ThorneSpringCasts == 3) RemoveThorneSpring(0);
            if (action == 28920 && ThorneSpringCasts == 6)
            {
                RemoveThorneSpring(1);
                ThorneSpringCasts = 0;
            }
        }
    }

    private void RemoveThorneSpring(uint tag)
    {
        var list = Casts.Where(c => c.Rule.Component == "SpringToLife").ToArray();
        var index = Array.FindIndex(list, c => c.Action == tag);
        if (index < 0) return;
        // The source removes three contiguous entries, even if their tags differ.
        if (index + 3 > list.Length)
            throw new ArgumentException("SpringToLife has fewer than three entries after its first matching tag.");
        for (var i = index; i < index + 3; ++i) Casts.Remove(list[i]);
    }
}
