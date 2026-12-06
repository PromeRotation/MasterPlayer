using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;

internal static partial class BozjaRegression
{
    private static void RunForkedMagicExtreme(Action<string, Action> run)
    {
        run("ForkedMagicExtreme source eighteen action parameters hot cold clocks and primary finish", ForkedMagicStandard);
        run("ForkedMagicExtreme source sword six poses replacement unknown pose and strict expiry", ForkedMagicSwords);
        run("ForkedMagicExtreme source DarkSurge Start clock four ordered Risky no promotion and any Finish", ForkedMagicTreads);
    }

    private static CastrumFixture ForkedMagicFixture(int index, bool combat = true)
        => new(combat, alliance: ForkedMagicExtremeCatalog.Definitions[index]) { ContentFinderOverride = 1114 };

    private static void ForkedMagicStandard()
    {
        Initialize();
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1114)?.TerritoryType.RowId == 1346,
            "ForkedMagicExtreme client CFC1114 T1346");
        foreach (var index in new[] { 0, 1, 2 })
            foreach (var cold in new[] { false, true })
            {
                using var f = ForkedMagicFixture(index, !cold);
                var actions = f.Native.Definition.Rules[0].Actions;
                f.Change(20, a => a with { Cast = f.Spell(actions[0], total: 5) });
                f.Frame(0);
                if (cold)
                {
                    f.Change(1, a => a with { InCombat = true }); f.Frame(.7);
                }
                Check(f.Native.Active, "ForkedMagicExtreme source WIP module active");
                var at = 1d;
                foreach (var action in actions)
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, at, point: f.Center + Vector3.UnitZ * 7) });
                    f.Frame(at);
                    f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 4, Rotation = 1.4f }); f.Frame(at + .1);
                    f.Effect(at + 5.2, action);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + 5.3);
                    at += 7;
                }
                f.Change(1, a => a with { Hp = 0 }); f.Frame(at);
                Check(f.Native.Completed && f.Source == null, "ForkedMagicExtreme ordinary HP0 completion");
            }
    }

    private static void ForkedMagicSwords()
    {
        using var f = ForkedMagicFixture(0);
        var oids = new uint[] { 0x4D7F, 0x4D82, 0x4D83, 0x4D84, 0x4D86, 0x4D7F };
        var poses = new byte[] { 0, 4, 5, 6, 7, 31 };
        for (var i = 0; i < poses.Length; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), oids[i], f.Center + new Vector3(.123f * i, 0, .247f))
                with { ModelState = poses[i] });
        f.Frame(0);
        void Timeline(double at, ulong id, ushort timeline = 9710)
            => f.Frame(at, packet: new MechanicEventPlayActionTimeline(id, timeline),
                native: () => f.Region.PlayActionTimeline(id, timeline));
        for (var i = 0; i < poses.Length; ++i) Timeline(1, (ulong)(30 + i));
        Check(f.Native.Visible(f.NativeViewer).Count() == 6, "ForkedMagicExtreme all six sword poses and five OIDs");
        f.Change(30, a => a with { ModelState = 99 }); f.Frame(2);
        Timeline(2, 30);
        Check(f.Native.Visible(f.NativeViewer).First().Cast.Activation == START.AddSeconds(10),
            "ForkedMagicExtreme unknown pose keeps old activation");
        f.Change(31, a => a with { ModelState = 6, Position = f.Center + new Vector3(.1357f, 0, .2468f) }); f.Frame(3);
        Timeline(3, 31);
        var last = f.Native.Visible(f.NativeViewer).Last().Cast;
        Check(last.Origin == f.Native.Actors[31].Actor.Position && last.Activation == START.AddSeconds(12),
            "ForkedMagicExtreme known pose removes old item and appends raw new origin");
        f.Change(32, a => a with { Dead = true }); f.Frame(4);
        f.Actors.RemoveAll(a => a.Id == 33); f.Frame(5);
        Check(f.Native.Visible(f.NativeViewer).Count() == 6, "ForkedMagicExtreme sword hints survive death and destruction");
        Timeline(6, 34, 1); Timeline(6, 20);
        f.Frame(11);
        Check(f.Native.Visible(f.NativeViewer).Count() == 6, "ForkedMagicExtreme equality at activation plus one retains hints");
        f.Frame(11.001);
        Check(f.Native.Visible(f.NativeViewer).Single().Cast.Activation == START.AddSeconds(12),
            "ForkedMagicExtreme strict expiry removes only old hints");
        f.Frame(13.001);
        Check(!f.Native.Visible(f.NativeViewer).Any(), "ForkedMagicExtreme replacement own expiry");
    }

    private static void ForkedMagicTreads()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ForkedMagicFixture(1, !cold);
            f.Change(20, a => a with { Cast = f.Spell(47500, point: f.Center + Vector3.UnitZ * 3, total: 20) });
            f.Frame(0);
            var start = cold ? 2d : 0d;
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(start); }
            var treads = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "DarkSurgeTreads").ToArray();
            Check(treads.Length == 4 && treads.Select(a => a.Risky).SequenceEqual(new[] { true, true, false, false })
                && treads[0].Cast.Activation == START.AddSeconds(start + 4)
                && treads[2].Cast.Activation == START.AddSeconds(start + 6),
                "ForkedMagicExtreme Start/cold clock and permanently ordered risk");
            f.Frame(25);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DarkSurgeTreads") == 4
                && f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "DarkSurgeTreads") == 2,
                "ForkedMagicExtreme treads no TTL or late promotion to navigation");
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center) with { Cast = f.Spell(47500, 26, point: f.Center) }); f.Frame(26);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "DarkSurgeTreads") == 4,
                "ForkedMagicExtreme new caster Start replaces whole four list");
            f.Change(20, a => a with { Cast = null }); f.Frame(27);
            Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "DarkSurgeTreads"),
                "ForkedMagicExtreme unrelated older caster Finish clears newer treads");
        }
    }
}
