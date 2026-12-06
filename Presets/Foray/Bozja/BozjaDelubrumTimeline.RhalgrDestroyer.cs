using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action DestroyerReset(string component) => () => encounter.ResetDestroyer(component);
    private void DestroyerCondition(uint id, float duration, string name, string component, int count = 1, ScriptTimelineHint hints = 0)
        => Add(id, duration, name, () => encounter.DestroyerCount(component) >= count, true, exit: DestroyerReset(component), hints: hints);
    private void DestroyerReign(uint id, float delay)
        => RawCast(id, delay, 5, [28837], "Raidwide", ScriptTimelineHint.Raidwide);
    private void DestroyerBolt(uint id, float delay, bool meteor = false)
    {
        RawCast(id, delay, 4, [28836], "");
        Add(id + 0x10, 1, "Tankbusters", () => encounter.DestroyerCount("DestructiveBolt") != 0, true,
            exit: () =>
            {
                encounter.ResetDestroyer("DestructiveBolt");
                if (meteor) encounter.ResetDestroyer("StrikingMeteor");
            }, hints: ScriptTimelineHint.Tankbuster);
    }
    private void DestroyerHand(uint id, float delay)
    {
        RawCast(id, delay, 4, [28839], "");
        RawCast(id + 0x10, 6.1f, 9, [28840, 28841], "");
        DestroyerCondition(id + 0x20, .4f, "Side cleave", "HandOfTheDestroyer");
    }
    private void DestroyerWorld(uint id, float delay)
    {
        RawCast(id, delay, 3, [28838], "");
        Add(id + 0x10, 2.1f, "", () => encounter.DestroyerCasters("BrokenWorld") != 0, true);
        DestroyerCondition(id + 0x20, 10.6f, "Proximity", "BrokenWorld");
    }
    private void DestroyerShards(uint id, float delay, bool first = false)
    {
        RawCast(id, delay, 4, [28839], "");
        RawCast(id + 0x10, first ? 7.5f : 6.1f, 3, [28838], "");
        RawCast(id + 0x20, 2.1f, 9, [28844], "");
        DestroyerCondition(id + 0x30, 5.7f, "AOEs", "BrokenShards", 9);
    }
    private void DestroyerWorldStorm(uint id, float delay)
    {
        RawCast(id, delay, 4, [28839], "");
        RawCast(id + 0x10, 6.2f, 3, [28838], "");
        RawCast(id + 0x20, 2.1f, 9, [28840, 28841], "");
        DestroyerCondition(id + 0x30, .4f, "Side cleave", "HandOfTheDestroyer");
        DestroyerCondition(id + 0x40, 1.2f, "Proximity", "BrokenWorld");
        DestroyerCondition(id + 0x50, 7.5f, "Spreads", "LightningStorm");
    }
    private void DestroyerBeacon(uint id, float delay)
    {
        RawCast(id, delay, 9.3f, [28842], "");
        DestroyerCondition(id + 0x10, .7f, "Knockback", "RhalgrBeaconKnockback");
        DestroyerCondition(id + 0x11, .3f, "AOE", "RhalgrBeaconAOE");
    }
    private void DestroyerHellBeacon(uint id, float delay)
    {
        RawCast(id, delay, 3, [28845], "");
        RawCast(id + 0x10, 2.1f, 9.3f, [28842], "");
        DestroyerCondition(id + 0x20, .7f, "Knockback", "RhalgrBeaconKnockback");
        DestroyerCondition(id + 0x21, .3f, "AOE", "RhalgrBeaconAOE");
        Add(id + 0x30, 2.7f, "Lightning orbs", () => encounter.DestroyerCount("RhalgrBeaconShock") != 0, true);
    }
    private void DestroyerBronze(uint id, float delay)
    {
        RawCast(id, delay, 6.5f, [28843], "");
        Add(id + 0x10, .5f, "Cones 1", () => encounter.DestroyerCount("BronzeLightning") != 0, true);
        DestroyerCondition(id + 0x20, 2, "Cones 2", "BronzeLightning", 5);
        DestroyerBolt(id + 0x100, 1.6f, true);
    }
    private void BuildRhalgrDestroyer()
    {
        DestroyerReign(0, 7.2f);
        DestroyerHand(0x10000, 7.2f);
        DestroyerWorld(0x20000, 12.5f);
        DestroyerBeacon(0x30000, 1.6f);
        DestroyerHand(0x40000, 11.2f);
        DestroyerBolt(0x50000, 11.5f);
        DestroyerShards(0x60000, 6.2f, true);
        DestroyerShards(0x70000, 12.4f);
        DestroyerBronze(0x100000, 9.8f);
        DestroyerWorldStorm(0x110000, 1.1f);
        DestroyerHellBeacon(0x120000, 5.9f);
        DestroyerShards(0x130000, 8.5f);
        DestroyerReign(0x140000, 4.4f);
        DestroyerBronze(0x200000, 11.5f);
        DestroyerWorldStorm(0x210000, 1.1f);
        DestroyerHellBeacon(0x220000, 5.9f);
        DestroyerShards(0x230000, 8.5f);
        DestroyerReign(0x240000, 4.4f);
        Add(0xFF0000, 10, "???", () => false);
    }
}
