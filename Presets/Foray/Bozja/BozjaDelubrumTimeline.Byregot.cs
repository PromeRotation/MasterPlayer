using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private Action ByregotReset(params string[] components) => () =>
    {
        foreach (var component in components) encounter.ResetByregot(component);
    };

    private void ByregotOrdeal(uint id, float delay)
        => RawCast(id, delay, 5, [29046], "Raidwide", ScriptTimelineHint.Raidwide);

    private void ByregotWard(uint id, float delay)
    {
        RawCast(id, delay, 5, [29045], "");
        Add(id + 2, .1f, "Tankbuster", () => encounter.ByregotCount("ByregotWard") != 0, true,
            exit: ByregotReset("ByregotWard"), hints: ScriptTimelineHint.Tankbuster);
    }

    private void ByregotStrike(uint id, float delay, bool any = false)
    {
        if (any)
        {
            Add(id, delay, "", () => encounter.Primary?.Actor.Cast?.ActionId is 29274 or 29031,
                hints: ScriptTimelineHint.BossCastStart);
            Add(id + 1, 6, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        }
        else RawCast(id, delay, 6, [29274], "");
        Add(id + 2, 1, any ? "Knockback + maybe cones" : "Knockback",
            () => encounter.ByregotCount("ByregotStrikeKnockback") != 0, true,
            exit: any ? ByregotReset("ByregotStrikeKnockback", "ByregotStrikeCone") : ByregotReset("ByregotStrikeKnockback"));
    }

    private void ByregotCones(uint id, float delay)
    {
        RawCast(id, delay, 3, [29433], "");
        RawCast(id + 0x10, 2.6f, 6, [29031], "");
        Add(id + 0x20, .9f, "Cones", () => encounter.ByregotCones.NumCasts != 0, true);
        Add(id + 0x21, .1f, "Knockback", () => encounter.ByregotCount("ByregotStrikeKnockback") != 0, true,
            exit: ByregotReset("ByregotStrikeCone", "ByregotStrikeKnockback"));
    }

    private void ByregotReproduce(uint id, float delay)
    {
        RawCast(id, delay, 3, [29035], "");
        Add(id + 0x10, 5, "", () => encounter.ByregotReproduce.Lines.Count != 0, true);
        Add(id + 0x20, 7, "Exaflares start", () => encounter.ByregotReproduce.NumCasts > 0, true);
        Add(id + 0x30, 6.6f, "Exaflares resolve", () => encounter.ByregotReproduce.Lines.Count == 0, true,
            exit: ByregotReset("Reproduce"));
    }

    private void ByregotMove(uint id, float delay)
    {
        Add(id, delay, "", () => encounter.ByregotCells!.MovementPending, true);
        Add(id + 0x10, 16, "Move tiles", () => !encounter.ByregotCells!.MovementPending, true);
    }

    private void ByregotLevinforge(uint id, float delay)
    {
        Add(id, delay, "", () => encounter.ByregotCasters("HammersLevinforge") != 0, true,
            exit: ByregotReset("HammersLevinforge"));
        Add(id + 0x10, 2.2f, "", () => encounter.ByregotCells!.MovementPending, true);
        Add(id + 0x20, 16, "Move tiles", () => !encounter.ByregotCells!.MovementPending, true);
        Add(id + 0x21, .3f, "Narrow line", () => encounter.ByregotCount("HammersLevinforge") != 0, true,
            exit: ByregotReset("HammersLevinforge"));
    }

    private void ByregotHammers(uint id, float delay, bool second)
    {
        Add(id, delay, "", () => encounter.ByregotCells!.Active, true);
        Add(id + 1, 9, "Destroy side tiles", () => encounter.ByregotCells!.NumCasts != 0, true);
        if (second) ByregotLevinforge(id + 0x100, 14.6f);
        else ByregotMove(id + 0x100, 14.6f);
        ByregotLevinforge(id + 0x200, second ? 8.6f : 8.8f);
        Add(id + 0x300, 2.4f, "", () => encounter.ByregotCells!.MovementPending, true);
        Add(id + 0x310, 7.1f, "", () => encounter.ByregotSpire!.Casters.Count != 0, true);
        Add(id + 0x320, 8.9f, "Move tiles", () => !encounter.ByregotCells!.MovementPending, true);
        Add(id + 0x321, 2.1f, "Wide line", () => encounter.ByregotSpire!.NumCasts != 0, true);
        Add(id + 0x400, 10.8f, "Hammers resolve", () => !encounter.ByregotCells!.Active, true,
            exit: ByregotReset("HammersCells", "HammersSpire"));
    }

    private void BuildByregot()
    {
        ByregotOrdeal(0, 6.2f);
        ByregotStrike(0x10000, 5.8f);
        ByregotWard(0x20000, 8.2f);
        ByregotCones(0x30000, 5.1f);
        ByregotHammers(0x100000, 6.2f, false);
        ByregotStrike(0x110000, 14.8f, true);
        ByregotOrdeal(0x120000, 2.1f);
        ByregotReproduce(0x130000, 6.1f);
        ByregotWard(0x140000, 2.6f);
        ByregotHammers(0x200000, 2.1f, true);
        ByregotStrike(0x210000, 16.1f, true);
        ByregotOrdeal(0x220000, 2.1f);
        ByregotWard(0x230000, 7.2f);
        ByregotReproduce(0x240000, 5.1f);
        Add(0xFF0000, 10, "???", () => false);
    }
}
