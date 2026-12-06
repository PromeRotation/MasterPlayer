namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildCriterionRokkonFirst()
    {
        var offset = encounter.CriterionRokkonSavage ? 18u : 0u;
        if (encounter.CriterionRokkonPhase == 0)
        {
            RokkonCast(0, 5.3f, 4, 34390 + offset, false, "Out");
            RokkonCast(0x10000, 6.1f, 4, 34387 + offset, false, "Charge");
            RokkonCast(0x11000, 2.1f, 4, 34388 + offset, false, "Raidwide");
            RokkonCast(0x20000, 7.6f, 4, 34389 + offset, false, "In");
            RokkonCast(0x30000, 6.5f, 4, 34387 + offset, false, "Charge");
            RokkonCast(0x31000, 2.1f, 4, 34388 + offset, false, "Raidwide");
            Add(0xFF0000, 10, "???", () => false);
            return;
        }
        var delays = new[] { 5.7f, 2.1f, 12f, 5.8f, 2.1f, 10.4f, 6f, 4.1f };
        for (var i = 0; i < delays.Length; ++i)
        {
            var kind = i % 3;
            var action = kind == 0 ? 34394u : kind == 1 ? 34392u : 34393u;
            // Preserve source Crosswind's Raiko accessor, even in the Fuko phase.
            RokkonCast(0x1000000u + (uint)i * 0x10000, delays[i], kind == 1 ? 5 : 4,
                action + offset, kind != 2, kind == 0 ? "Out" : kind == 1 ? "Stack" : "Knockback");
        }
        Add(0x1FF0000, 10, "???", () => false);
    }

    private void RokkonCast(uint id, float delay, float duration, uint action, bool fuko, string name)
    {
        BozjaActor? Actor() => fuko ? encounter.CriterionRokkonFuko : encounter.CriterionRokkonRaiko;
        Add(id, delay, "", () =>
        {
            if (Actor()?.RawCast is not { } cast) return false;
            if (cast.ActionId != action) Diagnostics.Add($"State {id:X}: unexpected cast start: got {cast.ActionId}");
            return true;
        });
        Add(id + 1, duration, name, () => Actor()?.RawCast == null);
    }
}
