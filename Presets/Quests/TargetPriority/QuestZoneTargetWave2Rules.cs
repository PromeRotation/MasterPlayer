using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Quests;

internal static class QuestZoneTargetWave2Rules
{
    internal static bool OwnsTerritory(uint territory) => territory is
        228 or 237 or 257 or 266 or 270 or 287 or 301 or 329 or 473 or 489 or 502 or 659 or 862;

    internal static bool PartialOverride(uint territory) => territory is
        228 or 257 or 270 or 329 or 473 or 489;

    internal static int? AssignedPriority(uint territory, ReplayActorState actor)
    {
        var oid = actor.Oid;
        return territory switch
        {
            228 when oid == 0x5AB => 1,
            257 when oid == 0x52C => -4,
            270 => oid switch { 0x3A5 => 1, 0x375 => 2, _ => null },
            301 => oid switch { 0x6C9 => -1, 0x6C4 => 1, _ => 0 },
            329 when oid == 0x5F3 => -1,
            473 when actor.InCombat => oid == 0x10D0 ? 1 : 0,
            502 => oid == 0x1321 ? 0 : 1,
            862 => 0,
            _ => null,
        };
    }
}
