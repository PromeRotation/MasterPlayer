namespace MasterPlayer.Mechanics.Shared;

/// <summary>Role actions that dungeon mechanics may request for a given class/job.</summary>
internal static class JobUtilityActions
{
    internal static uint KnockbackAction(uint job) => job switch
    {
        6 or 7 or 24 or 25 or 26 or 27 or 28 or 33 or 35 or 36 or 40 or 42 => 7559,
        1 or 2 or 3 or 4 or 5 or 19 or 20 or 21 or 22 or 23 or 29 or 30 or 31 or 32 or 34 or 37 or 38 or 39 or 41 => 7548,
        _ => 0,
    };

    internal static uint InterruptAction(uint job) => job switch
    {
        1 or 3 or 19 or 21 or 32 or 37 => 7538,
        5 or 23 or 31 or 38 => 7551,
        _ => 0,
    };

    internal static uint StunAction(uint job) => job switch
    {
        1 or 3 or 19 or 21 or 32 or 37 => 7540,
        2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41 => 7863,
        _ => 0,
    };
}
