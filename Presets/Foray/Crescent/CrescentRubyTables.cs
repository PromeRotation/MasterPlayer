namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentRubyTables
{
    internal static int VecToDir(float x, float z)
        => (int)MathF.Round((MathF.Atan2(x, z) / MathF.PI + 1f) * 2f) & 3;

    internal static int RadToDir(float angle)
    {
        var direction = (angle / MathF.PI + 1f) / 2f * 4;
        direction = direction + .5f - MathF.Floor((direction + .5f) / 4) * 4 - .5f;
        return (int)MathF.Round(direction, MidpointRounding.ToEven);
    }

    internal static int[] Select(int kind, float rotation, IEnumerable<string> tokens)
    {
        var set = tokens.ToHashSet(StringComparer.Ordinal);
        var parity = RadToDir(rotation) % 2;
        var table = kind switch
        {
            0 => tian,
            1 => parity == 0 ? l20p0 : l20p1,
            3 => parity == 0 ? l200p0 : l200p1,
            _ => [],
        };
        return table.Where(zone => zone.Keys.Split(' ').Any(set.Contains))
            .SelectMany(zone => zone.Cells).Distinct().Order().ToArray();
    }

    private static readonly (string Keys, int[] Cells)[] tian =
    [
        ("122 213 222 223", [11, 12, 21, 22]),
        ("130 230 233 243", [13, 14, 23, 24]),
        ("311 321 322 422", [31, 32, 41, 42]),
        ("330 331 341 430", [33, 34, 43, 44]),
    ];
    private static readonly (string Keys, int[] Cells)[] l20p0 =
    [
        ("113 122 220 222 320 322 323", [11, 12, 22, 32]),
        ("130 133 240 340 343", [13, 14, 24, 34]),
        ("211 212 312 421 422", [21, 31, 41, 42]),
        ("230 231 232 330 332 430 441", [23, 33, 43, 44]),
    ];
    private static readonly (string Keys, int[] Cells)[] l20p1 =
    [
        ("123 132 133 212 213", [11, 12, 13, 21]),
        ("140 220 221 223 231 233 243", [14, 22, 23, 24]),
        ("311 321 323 331 332 333 412", [31, 32, 33, 41]),
        ("340 341 420 421 431", [34, 42, 43, 44]),
    ];
    private static readonly (string Keys, int[] Cells)[] l200p0 =
    [
        ("112 213 221 223 231 232 233", [11, 21, 22, 23]),
        ("120 123 133 240 243", [12, 13, 14, 24]),
        ("311 312 421 431 432", [31, 41, 42, 43]),
        ("320 321 323 331 333 341 440", [32, 33, 34, 44]),
    ];
    private static readonly (string Keys, int[] Cells)[] l200p1 =
    [
        ("122 123 212 312 313", [11, 12, 21, 31]),
        ("130 143 230 232 330 332 333", [13, 23, 33, 14]),
        ("220 221 222 320 322 411 422", [22, 32, 41, 42]),
        ("240 241 340 430 431", [24, 34, 43, 44]),
    ];
}
