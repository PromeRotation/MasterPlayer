using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Spatial.SafeZoneReborn.Solver;

internal static partial class BozjaRegression
{
    private static void RunCrescentMage(Action<string, Action> run)
    {
        run("Crescent Mage source all validated actions and stable damage warnings", CrescentMageOrdinary);
        run("Crescent Mage source growth cold slots final hold loss and permanent sequences", CrescentMageGrowth);
        run("Crescent Mage source primary route clock windows real hit sequence and goals", CrescentMageRoute);
        run("Crescent Mage continuous goal raster exact source score fixed priorities and margin", CrescentMageGoalRaster);
    }

    private static void CrescentMageCompareGoals(CastrumFixture f, AIHints source)
    {
        var native = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Goal).ToArray();
        Check(source.GoalZones.Count == native.Length, "Mage route native continuous goal count");
        if (native.Length == 0) return;
        var geometry = (IGoalPriorityGeometry)f.Native.ConvertNavigation(native[0], f.Center, 25).Single();
        for (var x = f.Center.X - 26; x < f.Center.X + 26; x += .371f)
            for (var z = f.Center.Z - 26; z < f.Center.Z + 26; z += .393f)
                Check(source.GoalZones[0](new(x, z)) == geometry.PriorityAt(new(x, 0, z)),
                    "Mage source continuous proximity score survives production conversion");
    }

    private static void CrescentMageGoalRaster()
    {
        var center = CrescentMageCatalog.Definition.Center;
        var geometry = new CrescentProximityGeometry(center, 20, 5);
        var goal = new GoalAreaSnapshot(default, geometry, [GoalWindow.Persistent(START, 5, PositionPreference.Nearest)]);
        var fixedGoal = new GoalAreaSnapshot(default, new CircleGeometry(center, 8),
            [GoalWindow.Persistent(START, 2) with { OverrideDangerMargin = false }]);
        var danger = new DangerAreaSnapshot(default, new CircleGeometry(center, 2),
            [new(START, null, default)]);
        SafeZoneSnapshot Snapshot(params GoalAreaSnapshot[] goals)
            => new(1, START, new CircleGeometry(center, 25), [], [danger], goals);
        var options = new SolveOptions { GridResolution = .5f, HardSafetyMargin = 2, ArenaSafetyMargin = 0 };
        var player = center + Vector3.UnitX * 8;
        var empty = RasterizedMap.Build(Snapshot(), player, options, START);
        var scored = RasterizedMap.Build(Snapshot(goal), player, options, START);
        var ordinary = RasterizedMap.Build(Snapshot(fixedGoal), player, options, START);
        var combined = RasterizedMap.Build(Snapshot(goal, fixedGoal), player, options, START);
        var source = AIHints.GoalProximity(new WPos(center.X, center.Z), 20, 5);
        var subunit = 0;
        var margin = 0;
        var maximum = 0f;
        for (var row = 0; row < scored.Rows; ++row)
            for (var col = 0; col < scored.Columns; ++col)
            {
                var score = scored.PixelPriorityAt(col, row);
                var point = scored.CellCenter(col, row);
                if (score > 0)
                {
                    Check(score == source(new(point.X, point.Z)), "Scored goal preserves exact source float at cell center");
                    if (score < 1) ++subunit;
                    maximum = MathF.Max(maximum, score);
                }
                Check(combined.PixelPriorityAt(col, row) == MathF.Max(score, ordinary.PixelPriorityAt(col, row)),
                    "Scored and ordinary goals retain max-priority arbitration");
                Check(empty.PixelMaxGAt(col, row) == scored.PixelMaxGAt(col, row),
                    "Continuous weak goal cannot remove danger core or expanded margin");
                if (!empty.IsDangerCoreAt(col, row) && empty.PixelMaxGAt(col, row) is >= 0 and < float.MaxValue)
                    ++margin;
            }
        Check(subunit > 0 && margin > 0 && scored.MaxGoalPriority == maximum,
            "Continuous contract exercises fractional priority, danger margin and true maximum");
    }

    private static void CrescentMageOrdinary()
    {
        using var f = CrescentCEFixture(CrescentMageCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentMageCatalog.Definition.Rules.Single(r => r.Component == "MorphingMageAOEs").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2, point: f.Center + Vector3.UnitZ * 7) });
            f.Frame(time);
            DisplacementEffect(f, time += 2.3d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        foreach (var action in new uint[] { 0xBCCF, 0xBCD1 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
    }

    private static void CrescentMageGrowth()
    {
        using var f = CrescentCEFixture(CrescentMageCatalog.Definition, false);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 7.8f,
            Statuses = [new(1909, 1, 20, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center - Vector3.UnitX * 7.8f));
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        Check(f.Native.CrescentMadeMagic.Visible.Count() == 1, "Mage cold slot59 status recovers growing circle");
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 7.8f }); f.Frame(.2);
        Check(f.Native.CrescentMadeMagic.Visible.Single().Origin == f.Center + Vector3.UnitX * 7.8f,
            "Mage unchanged growth preserves locked ring position");
        f.Change(20, a => a with { Statuses = [new(1909, 7, 20, START.AddSeconds(100)) { SlotIndex = 59 }] }); f.Frame(.3);
        f.Change(30, a => a with { Statuses = [new(1909, 3, 30, START.AddSeconds(100))] }); f.Frame(.4);
        f.Frame(.5, packet: new MechanicEventActionEffect(20, 1, 0xBCEC, 0, 0, default, 900, 0, 0, []),
            native: () => f.Region.Effect(20, 0xBCEC, globalSequence: 900));
        var activation = f.Native.CrescentMadeMagic.Visible.First().Activation;
        f.Frame(.6, packet: new MechanicEventActionEffect(20, 1, 0xBCEC, 0, 0, default, 900, 0, 0, []),
            native: () => f.Region.Effect(20, 0xBCEC, globalSequence: 900));
        Check(f.Native.CrescentMadeMagic.Visible.First().Activation == activation, "Mage permanent pulse sequence is not refreshed");
        f.Frame(2.3);
        Check(f.Native.CrescentMadeMagic.Visible.Count() == 2, "Mage exact maximum hold retains all helpers");
        f.Frame(2.3001);
        Check(!f.Native.CrescentMadeMagic.Visible.Any(), "Mage first maximum completion clears entire wave");
        f.Frame(3);
        Check(!f.Native.CrescentMadeMagic.Visible.Any(), "Mage persistent status does not rebuild finished wave");
        f.Change(30, a => a with { Statuses = [] }); f.Frame(3.1);
        Check(f.Native.CrescentMadeMagic.Visible.Count() == 1, "Mage any growth loss reopens cold recovery of surviving status");
        f.Change(20, a => a with { Dead = true }); f.Frame(3.2);
        Check(!f.Native.CrescentMadeMagic.Visible.Any(), "Mage actor death removes ring");
        f.Change(20, a => a with { Dead = false }); f.Frame(3.3);
        Check(f.Native.CrescentMadeMagic.Visible.Count() == 1, "Mage revived live status recovers ring");
    }

    private static void CrescentMageRoute()
    {
        using var f = CrescentCEFixture(CrescentMageCatalog.Definition);
        f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(0xBCD7, .1, total: 2,
            point: f.Center + new Vector3(17, 0, 8)) with { EffectSeen = true } });
        f.Frame(.1);
        Check(f.Native.CrescentHellward.Active(f.Native.Now), "Mage route accepts already-event-seen movement cast");
        f.Frame(2.59);
        Check(!f.Native.CrescentHellward.Visible(f.Native.Now).Any(), "Mage lanes hidden before two second lead");
        f.Frame(2.6);
        f.Frame(4.6);
        f.Frame(5.1);
        f.Frame(5.1001);
        f.Frame(6.8);
        f.Frame(9);
        f.Frame(10);
        Check(!f.Native.CrescentHellward.Active(f.Native.Now), "Mage strict phase expiry releases center goal");
        f.Change(1, a => a with { Cast = null }); f.Frame(10.1);
        f.Change(1, a => a with { Cast = f.Spell(0xBCD7, 10.2, total: 2,
            point: f.Center + new Vector3(-11, 0, 16)) }); f.Frame(10.2);
        foreach (var at in new[] { 11d, 11.1d, 11.2d, 11.3d })
            f.Frame(at, packet: new MechanicEventActionEffect(1, 1, 0xBCD8, 0, 0, default,
                at == 11.1 ? 700u : (uint)(at * 1000), 0, 0, []),
                native: () => f.Region.Effect(1, 0xBCD8, globalSequence: at == 11.1 ? 700u : (uint)(at * 1000)));
        f.Frame(12.2);
        f.Frame(12.2001);
        var source = f.Source!.Components.Single(c => c.GetType().Name == "HellwardBound");
        var primary = f.Native.Primary!;
        var cast = new ActorCastInfo { Action = new(ActionType.Spell, 0x4BCD7),
            Location = f.Center + new Vector3(13, 0, -18), TotalTime = 2, EventHappened = true };
        source.OnCastStarted(f.Session.World.Actors.Find(1)!, cast);
        primary.Cast = f.Spell(0x4BCD7, 12.2001, total: 2, point: cast.Location) with { EffectSeen = true };
        primary.Elapsed = 0;
        f.Native.Start(primary);
        f.Frame(15);
        Check(f.Native.CrescentHellward.Visible(f.Native.Now).Any(), "Mage high-byte movement callback opens the same route");
    }
}
