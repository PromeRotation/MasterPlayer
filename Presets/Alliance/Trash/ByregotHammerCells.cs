using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ByregotHammerCells(ByregotArena arena)
{
    internal bool Active { get; private set; }
    internal bool MovementPending { get; private set; }
    internal int[] LineOffset { get; } = new int[5];
    internal int[] LineMovement { get; } = new int[5];
    internal int NumCasts { get; private set; }
    private DateTime activation;
    private static readonly RectangleTemplate shape = new(10, 10);

    internal IEnumerable<SuperiorFlightAoe> Visible()
    {
        if (!MovementPending) yield break;
        for (var z = -2; z <= 2; ++z)
            for (var x = -2; x <= 2; ++x)
            {
                var center = CellCenter(x, z);
                if (arena.Geometry.Contains(center, 0) && Math.Abs(x - LineOffset[z + 2] - LineMovement[z + 2]) > 1)
                    yield return new(shape, center, 0, activation);
            }
    }

    internal void Start(uint action)
    {
        if (action == 29044) Active = true;
    }

    internal void Finish(uint action)
    {
        if (action == 29044) arena.EnterHammers();
    }

    internal void Effect(uint action)
    {
        if (action == 29044) ++NumCasts;
    }

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index is >= 7 and <= 11)
        {
            var (offset, movement) = state switch
            {
                0x00020001u => (0, 1),
                0x08000400u => (-1, 1),
                0x00800040u => (0, -1),
                0x80004000u => (1, -1),
                _ => default,
            };
            if (movement == 0) return;
            var i = index - 7;
            LineOffset[i] = offset;
            LineMovement[i] = movement;
            MovementPending = true;
            activation = now.AddSeconds(16d);
        }
        else if (index == 0x1A)
        {
            MovementPending = false;
            for (var i = 0; i < 5; ++i)
            {
                LineOffset[i] += LineMovement[i];
                LineMovement[i] = 0;
            }
            arena.ShiftRows(LineOffset);
        }
        else if (index == 0x4F && state == 0x00080004)
        {
            Active = false;
            Array.Clear(LineOffset);
            Array.Clear(LineMovement);
            // This callback does not reset MovementPending or the event clock.
        }
    }

    internal void Clear()
    {
        Active = MovementPending = false;
        Array.Clear(LineOffset);
        Array.Clear(LineMovement);
        NumCasts = 0;
        activation = default;
    }

    internal static Vector3 CellCenter(int x, int z) => ByregotArena.OriginalCenter + 10f * new Vector3(x, 0, z);
}
