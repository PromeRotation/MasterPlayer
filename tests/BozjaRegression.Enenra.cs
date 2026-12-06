using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEnenra(Action<string, Action> run)
    {
        run("Enenra source ten components ordinary hot cold arena contraction", EnenraStandard);
        run("Enenra source animation three smoke orientations FIFO Finish no TTL", EnenraSmoke);
        run("Enenra source StringRock overlapping sequences stage mismatch and cached clock", EnenraString);
        run("Enenra source PipeCleaner cold tether retained clock untether and Snuff damage type", EnenraBaits);
        run("Enenra source ClearingSmoke conditional central four radius navigation", EnenraKnockback);
    }

    private static CastrumFixture EnenraFixture(bool combat = true)
        => new(combat, alliance: EnenraCatalog.Definition) { ContentFinderOverride = 945 };

    private static void EnenraStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = EnenraFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(32834) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source!.Components.Select(c => c.GetType().Name)
                .SequenceEqual(EnenraCatalog.Definition.Rules.Select(r => r.Component)), "Enenra ten source components");
            Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(945)?.TerritoryType.RowId == 1137,
                "Enenra CFC territory");
            f.Change(20, a => a with { Cast = null }); f.Frame(1);
            Check(f.Native.Visible(f.NativeViewer).Single().Cast.Rule.Component == "ArenaChange", "Enenra arena warning survives Finish");
            f.Frame(2, packet: new MechanicEventMapEffect(0x28, 0x00020001),
                native: () => f.Native.MapEffect(0x28, 0x00020001));
            Check(f.Native.SampleRadius == 20 && !f.Native.Visible(f.NativeViewer).Any(), "Enenra exact shrink and warning clear");
            var at = 3d;
            foreach (var action in new uint[] { 32855, 32848, 32851, 32834, 32854 })
            {
                Check(new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "Enenra action extra " + action);
                f.Change(20, a => a with { Cast = f.Spell(action, at, target: 101) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
                at += 1;
            }
            Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "ArenaChange"), "Enenra no second shrink warning");
        }
    }

    private static void EnenraSmoke()
    {
        using var f = EnenraFixture();
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), (uint)(0x1EB88F + i),
                f.Center + new Vector3(.6f + i, 0, -.3f)) with { Rotation = .7f + i, Kind = 7, SubKind = 0 });
        f.Frame(0);
        for (var i = 0; i < 3; ++i)
        {
            var id = (ulong)(30 + i);
            f.Frame(1 + i, packet: new MechanicEventEObjAnimation(id, 1, 2),
                native: () => f.Native.EAnim(id, 0x00010002));
        }
        Check(f.Native.Visible(f.NativeViewer).Count() == 3, "Enenra three source smoke OIDs enqueue");
        var before = f.Native.Visible(f.NativeViewer).ToArray();
        f.Frame(50);
        Check(f.Native.Visible(f.NativeViewer).SequenceEqual(before), "Enenra smoke no TTL or clock refresh");
        f.Change(20, a => a with { Cast = f.Spell(32856, 51) }); f.Frame(51);
        f.Change(20, a => a with { Cast = null }); f.Frame(52);
        Check(f.Native.Visible(f.NativeViewer).Select(a => a.Cast.Generation)
            .SequenceEqual(before.Skip(1).Select(a => a.Cast.Generation)), "Enenra any caster Finish consumes FIFO head only");
    }

    private static void EnenraString()
    {
        using var f = EnenraFixture();
        f.Change(20, a => a with { Cast = f.Spell(32840) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(32840) });
        f.Frame(0);
        f.Change(20, a => a with { Cast = null }); f.Frame(1);
        Check(f.Native.EnenraSequences.Select(s => s.Stage).SequenceEqual(new[] { 1, 0 }), "Enenra first matching overlapping sequence only");
        var before = f.Native.Visible(f.NativeViewer).ToArray();
        f.Frame(50);
        Check(f.Native.Visible(f.NativeViewer).SequenceEqual(before), "Enenra concentric view cache ignores pure time");
        var at = 51d;
        foreach (var action in new uint[] { 32841, 32842, 32843 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
            at += 1;
        }
        Check(f.Native.EnenraSequences.Count == 1 && f.Native.EnenraSequences[0].Stage == 0, "Enenra four stages remove only advanced sequence");
        var count = f.Native.EnenraStringCasts;
        f.Change(20, a => a with { Cast = f.Spell(32843, 55, point: f.Center + Vector3.UnitX * 5) }); f.Frame(55);
        f.Change(20, a => a with { Cast = null }); f.Frame(56);
        Check(f.Native.EnenraStringCasts == count + 1 && f.Native.EnenraSequences.Count == 1, "Enenra unmatched recognized Finish still increments count");
    }

    private static void EnenraBaits()
    {
        using var f = EnenraFixture(false);
        f.Change(101, a => a with { Tethers = [new ReplayTether(17, 1)] }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        var source = f.Source!.Components.OfType<BaitAwayTethers>().Single();
        Check(source.CurrentBaits.Count == 1 && f.Native.SeekerBaits.Count == 1
            && source.CurrentBaits[0].Activation == f.Native.SeekerBaits[0].Activation, "Enenra cold tether original shared activation");
        f.Change(101, a => a with { Tethers = [] }); f.Frame(2);
        Check(f.Native.SeekerBaits.Count == 0, "Enenra snapshot untether removes matching pair");
        f.Change(102, a => a with { Tethers = [new ReplayTether(17, 1)] }); f.Frame(3);
        Check(f.Native.SeekerBaits.Single().Activation == START.AddSeconds(1), "Enenra next tether retains first component activation after empty interval");
        f.Change(20, a => a with { Cast = f.Spell(32854, 4, target: 101) }); f.Frame(4);
        var ai = new AIHints();
        foreach (var c in f.Source.Components) c.AddAIHints(0, f.Viewer, default, ai);
        Check(ai.PredictedDamage.Select(d => (d.Players.Raw, d.Activation, d.Type.ToString()))
            .SequenceEqual(f.Native.Damage(f.NativeViewer).Select(d => (d.Mask, d.Activation, d.Type))),
            "Enenra PipeCleaner and Snuff explicit Tankbuster prediction types");
        Check(f.Native.EnenraPriorityPlayers(f.NativeViewer).Select(p => p.Slot).SequenceEqual(new[] { 1, 2 }),
            "Enenra both original bait targets receive Interesting player markers");
    }

    private static void EnenraKnockback()
    {
        using var f = EnenraFixture();
        for (var id = 100UL; id < 108; ++id)
            f.Change(id, a => a with { HitboxRadius = .5f });
        f.Change(20, a => a with { Cast = f.Spell(32850) }); f.Frame(0);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "ClearingSmoke"), "Enenra no central rule without Smoldering");
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitX * 10) with { Cast = f.Spell(32848) });
        f.Frame(1);
        var central = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "ClearingSmoke");
        Check(central.Distance(900, -900) > 0 && central.Distance(905, -900) < 0,
            "Enenra central four radius inverted circle source distance");
        f.Change(21, a => a with { Cast = null }); f.Frame(2);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "ClearingSmoke"), "Enenra Smoldering Finish removes only conditional navigation");
    }
}
