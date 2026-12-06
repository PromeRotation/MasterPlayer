using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal static class BozjaExaflarePublication
{
    internal static void Publish(IReadOnlyList<BozjaExaflare> lines, DateTime now, List<BozjaAoe> output, ref long serial)
    {
        foreach (var line in lines)
        {
            var point = line.Cast.Origin;
            var time = line.Cast.Activation > now ? line.Cast.Activation : now;
            for (var j = 1; j < Math.Min(line.Left, line.MaxShown); ++j)
            {
                point += line.Advance;
                time = time.AddSeconds(line.Interval);
                output.Add(new(line.Cast with
                {
                    Generation = ++serial, Origin = DungeonEncounter.QuantizedDungeonPosition(point), Activation = time,
                }, false, true));
            }
        }
        foreach (var line in lines)
            output.Add(new(line.Cast with
            {
                Origin = DungeonEncounter.QuantizedDungeonPosition(line.Cast.Origin),
            }, true, true));
    }
}
