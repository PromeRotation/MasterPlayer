using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunAd01MerchantsTale(Action<string, Action> run)
    {
        run("Ad01Pari source standard flights wheel chains spark curse and voidzones", Ad01PariTest);
        run("Ad01Darya source standard tides echoes treasure hydro shackles wave spout march", Ad01DaryaTest);
        run("Ad01Sword source standard debuffs portent will confluence nearfar silent arena chains", Ad01SwordTest);
    }

    private static CastrumFixture Ad01Fixture(BozjaDefinition def, bool combat = true)
        => new(combat, alliance: def) { ContentFinderOverride = 1084 };

    private static void Ad01PariTest()
    {
        // Standard rules + cold start + FalseFlame pointless
        foreach (var rule in Ad01PariCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = Ad01Fixture(Ad01PariCatalog.Definition, !cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(4, 0, -3), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-3, 0, 5), Rotation = 1.2f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = Ad01Fixture(Ad01PariCatalog.Definition);
        for (var i = 0; i < 4; ++i)
            f2.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x4A75, f2.Center + new Vector3((i - 1.5f) * 8, 0, (i % 2 == 0 ? 10 : -10))));
        f2.Actors.Add(Cll1Fixture.Actor(40, 0x4A6E, f2.Center + new Vector3(-5, 0, 5)));
        f2.Actors.Add(Cll1Fixture.Actor(41, 0x1EBF20, f2.Center + new Vector3(6, 0, 6)) with { Kind = 7, EventState = 0 });
        f2.Frame(0);

        // FalseFlameDisplay priority
        Check(f2.Native.Ad01PariTargetPriority(f2.Actors.Single(a => a.Id == 40)) == -1, "Ad01Pari FalseFlame pointless");

        // FireFlight: LeftFireflight + 3x Untether + Donut + CarpetRide Finish + SunCirclet Finish
        f2.Change(1, a => a with { Cast = f2.Spell(45427, 1) }); f2.Frame(1);
        f2.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)] }); f2.Frame(1.2);
        f2.Change(30, a => a with { Tethers = [] }); f2.Frame(1.4);
        f2.Change(31, a => a with { Tethers = [new ReplayTether(355, 32)] }); f2.Frame(1.6);
        f2.Change(31, a => a with { Tethers = [] }); f2.Frame(1.8);
        f2.Change(32, a => a with { Tethers = [new ReplayTether(355, 33)] }); f2.Frame(2.0);
        f2.Change(32, a => a with { Tethers = [] }); f2.Frame(2.2);
        Check(f2.Native.Visible(f2.NativeViewer).Count(a => a.Cast.Rule.Component == "FireFlight") == 4, "Ad01Pari FireFlight 3 cones + 1 donut");
        f2.Change(20, a => a with { Cast = f2.Spell(45430, 3) }); f2.Frame(3);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(3.1);
        f2.Change(1, a => a with { Cast = f2.Spell(45447, 4) }); f2.Frame(4);
        f2.Change(1, a => a with { Cast = null }); f2.Frame(4.1);
        Check(!f2.Native.Visible(f2.NativeViewer).Any(a => a.Cast.Rule.Component == "FireFlight"), "Ad01Pari SunCirclet clears FireFlight");

        // DoubleFableFlight
        f2.Change(40, a => a with { Cast = f2.Spell(46947, 5) }); f2.Frame(5);
        f2.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)] }); f2.Frame(5.2);
        f2.Change(30, a => a with { Tethers = [] }); f2.Frame(5.4);
        f2.Change(31, a => a with { Tethers = [new ReplayTether(355, 32)] }); f2.Frame(5.6);
        f2.Change(31, a => a with { Tethers = [] }); f2.Frame(5.8);
        f2.Change(32, a => a with { Tethers = [new ReplayTether(355, 33)] }); f2.Frame(6.0);
        f2.Change(32, a => a with { Tethers = [] }); f2.Frame(6.2);
        Check(f2.Native.Visible(f2.NativeViewer).Count(a => a.Cast.Rule.Component == "DoubleFableFlight") == 2, "Ad01Pari DoubleFableFlight max 2 visible");
        f2.Change(20, a => a with { Cast = f2.Spell(46949, 7) }); f2.Frame(7);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(7.1);
        f2.Change(20, a => a with { Cast = f2.Spell(46950, 7.2) }); f2.Frame(7.2);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(7.3);
        f2.Change(20, a => a with { Cast = f2.Spell(47020, 7.4) }); f2.Frame(7.4);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(7.5);
        f2.Change(40, a => a with { Cast = null }); f2.Frame(7.6);

        // FireFlightFactOrFiction (one decoy + one real matching Primary/landing)
        f2.Change(30, a => a with { Position = f2.Center });
        f2.Change(31, a => a with { Position = f2.Center + new Vector3(12, 0, 0) });
        f2.Change(40, a => a with { Position = f2.Center + new Vector3(-5, 0, -5) });
        f2.Change(1, a => a with { Cast = f2.Spell(47026, 8) }); f2.Frame(8);
        f2.Change(40, a => a with { Tethers = [new ReplayTether(355, 32)] }); f2.Frame(8.2);
        f2.Change(40, a => a with { Tethers = [] }); f2.Frame(8.4);
        Check(!f2.Native.Visible(f2.NativeViewer).Any(a => a.Cast.Rule.Component == "FireFlightFactOrFiction"), "Ad01Pari FactOrFiction ignores decoy untether");
        f2.Change(30, a => a with { Tethers = [new ReplayTether(355, 31)] }); f2.Frame(8.6);
        f2.Change(30, a => a with { Tethers = [] }); f2.Frame(8.8);
        Check(f2.Native.Visible(f2.NativeViewer).Count(a => a.Cast.Rule.Component == "FireFlightFactOrFiction") == 1, "Ad01Pari FactOrFiction tracks real carrier");
        f2.Change(1, a => a with { Cast = f2.Spell(45447, 9) }); f2.Frame(9);
        f2.Change(1, a => a with { Cast = null }); f2.Frame(9.1);

        // WheelOfFireflight
        f2.Change(1, a => a with { Cast = f2.Spell(45462, 10) }); f2.Frame(10);
        f2.Frame(10.1, packet: new MechanicEventIcon(624, 1, 1), native: () => f2.Region.Icon(1, 624, 1));
        f2.Frame(10.2, packet: new MechanicEventIcon(624, 1, 1), native: () => f2.Region.Icon(1, 624, 1));
        f2.Change(1, a => a with { Cast = null }); f2.Frame(10.3);
        f2.Effect(11, 45463);
        f2.Effect(12, 45464);

        // CharmedChains & FellSpark & CurseOfCompanionshipSolitude & FireOfVictory & FireWell & SparkPuddle
        f2.Change(100, a => a with { Tethers = [new ReplayTether(9, 101)] }); f2.Frame(13);
        f2.Change(100, a => a with { Tethers = [] }); f2.Frame(13.5);
        f2.Change(1, a => a with { Tethers = [new ReplayTether(84, 101)] });
        f2.Change(100, a => a with { Statuses = [new ReplayStatus(3619, 0, 1, START.AddSeconds(30)), new ReplayStatus(4616, 0, 1, START.AddSeconds(25))] });
        f2.Change(102, a => a with { Statuses = [new ReplayStatus(4615, 0, 1, START.AddSeconds(25))] });
        f2.Frame(14);
        f2.Change(1, a => a with { Tethers = [] });
        f2.Change(100, a => a with { Statuses = [] });
        f2.Change(102, a => a with { Statuses = [] }); f2.Frame(14.5);

        f2.Change(1, a => a with { Cast = f2.Spell(45518, 15, target: 100) }); f2.Frame(15);
        f2.Change(1, a => a with { Cast = null }); f2.Frame(15.2);
        f2.Frame(16, packet: new MechanicEventIcon(318, 100, 100), native: () => f2.Region.Icon(100, 318, 100));
        f2.Frame(17, packet: new MechanicEventActionEffect(20, 1, 45528, 100, 0, default, 0, 0, 0, []), native: () => f2.Region.Effect(20, 45528, 100));
        f2.Change(41, a => a with { EventState = 7 }); f2.Frame(18);
    }

    private static void Ad01DaryaTest()
    {
        foreach (var rule in Ad01DaryaCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = Ad01Fixture(Ad01DaryaCatalog.Definition, !cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(4, 0, -3), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-3, 0, 5), Rotation = 1.2f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = Ad01Fixture(Ad01DaryaCatalog.Definition);
        f2.Actors.Add(Cll1Fixture.Actor(30, 0x4A95, f2.Center + new Vector3(5, 0, -10)) with { Rotation = 0f });
        f2.Actors.Add(Cll1Fixture.Actor(31, 0x1EBF1B, f2.Center + new Vector3(-6, 0, 0)) with { Kind = 7 });
        f2.Actors.Add(Cll1Fixture.Actor(32, 0x1EBF1C, f2.Center + new Vector3(10, 0, 0)) with { Kind = 7 });
        f2.Actors.Add(Cll1Fixture.Actor(33, 0x1EBF1D, f2.Center + new Vector3(-10, 0, 0)) with { Kind = 7 });
        f2.Actors.Add(Cll1Fixture.Actor(34, 0x1EBF1E, f2.Center + new Vector3(0, 0, 6)) with { Kind = 7 });
        f2.Frame(0);

        // Hydrofall + CeaselessCurrent + NearFarTide
        f2.Change(20, a => a with { Cast = f2.Spell(45810, 1) }); f2.Frame(1);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(1.1);
        f2.Change(20, a => a with { Position = f2.Center + new Vector3(-8, 0, 0), Rotation = 1.57f, Cast = f2.Spell(45824, 2) with { Rotation = 1.57f } }); f2.Frame(2);
        f2.Change(20, a => a with { Cast = null });
        f2.Effect(2.5, 45824);
        f2.Change(20, a => a with { Position = f2.Center });
        f2.Effect(3.5, 45825);
        f2.Change(20, a => a with { Cast = f2.Spell(45829, 4) }); f2.Frame(4);
        f2.Change(20, a => a with { Cast = null });
        f2.Effect(4.2, 45829); f2.Effect(4.4, 45830);

        // EchoedSerenade + SunkenTreasure + Hydrocannon
        f2.Change(1, a => a with { Cast = f2.Spell(45773, 5, total: 8.5f) }); f2.Frame(5);
        f2.Change(1, a => a with { Cast = null });
        f2.Frame(5.2, packet: new MechanicEventVfx(2741, 0, 1), native: () => f2.Region.TargetVfx(1, 2741));
        f2.Change(30, a => a with { Cast = f2.Spell(45805, 6) }); f2.Frame(6);
        f2.Change(30, a => a with { Cast = null }); f2.Frame(6.2);
        f2.Frame(7, packet: new MechanicEventEObjAnimation(32, 0x0010, 0x0020), native: () => f2.Region.EAnim(32, 0x00100020));
        f2.Frame(7.1, packet: new MechanicEventEObjAnimation(33, 0x0010, 0x0020), native: () => f2.Region.EAnim(33, 0x00100020));
        f2.Effect(7.5, 45813); f2.Effect(7.7, 45814);
        f2.Frame(8, packet: new MechanicEventIcon(471, 100, 100), native: () => f2.Region.Icon(100, 471, 100));
        f2.Effect(8.5, 45836);

        // Hydrobullet + HydrobulletSpread + TidalSpout + SeaShackles
        f2.Change(20, a => a with { Cast = f2.Spell(45816, 9, target: 100) });
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center) with { Cast = f2.Spell(45816, 9, target: 101) });
        f2.Frame(9);
        f2.Change(20, a => a with { Cast = null }); f2.Change(21, a => a with { Cast = null }); f2.Frame(9.5);

        f2.Change(20, a => a with { Cast = f2.Spell(45811, 10, target: 101) });
        f2.Change(21, a => a with { Cast = f2.Spell(47089, 10, target: 102) });
        f2.Frame(10);
        f2.Change(20, a => a with { Cast = null }); f2.Change(21, a => a with { Cast = null }); f2.Frame(10.5);

        f2.Change(100, a => a with { Tethers = [new ReplayTether(376, 101)] }); f2.Frame(11);
        f2.Change(100, a => a with { Tethers = [new ReplayTether(377, 101)] }); f2.Frame(11.5);
        f2.Change(100, a => a with { Tethers = [] }); f2.Frame(12);

        // AquaSpear + TidalWave + AlluringOrder
        f2.Change(20, a => a with { Position = f2.Center + new Vector3(0, 0, 6), Cast = f2.Spell(45818, 13) });
        f2.Change(21, a => a with { Position = f2.Center + new Vector3(0, 0, -10), Cast = f2.Spell(45820, 13, point: f2.Center + new Vector3(0, 0, -10)) with { Rotation = 0f } });
        f2.Frame(13);
        f2.Change(34, a => a with { Dead = true });
        f2.Change(20, a => a with { Cast = null }); f2.Change(21, a => a with { Cast = null }); f2.Frame(13.5);
        f2.Actors.RemoveAll(a => a.Id == 34); f2.Frame(14);
        f2.Change(100, a => a with { Statuses = [new ReplayStatus(2163, 0, 1, START.AddSeconds(20)), new ReplayStatus(1257, 0, 1, START.AddSeconds(18))] }); f2.Frame(15);
        f2.Change(100, a => a with { Statuses = [] }); f2.Frame(16);
    }

    private static void Ad01SwordTest()
    {
        foreach (var rule in Ad01SwordCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = Ad01Fixture(Ad01SwordCatalog.Definition, !cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(4, 0, -3), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-3, 0, 5), Rotation = 1.2f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = Ad01Fixture(Ad01SwordCatalog.Definition);
        f2.Actors.Add(Cll1Fixture.Actor(30, 0x1EBF72, f2.Center) with { Kind = 7 });
        f2.Actors.Add(Cll1Fixture.Actor(31, 0x1EBF73, f2.Center + new Vector3(-8, 0, 0)) with { Kind = 7, RenderFlags = 0 });
        f2.Actors.Add(Cll1Fixture.Actor(32, 0x4B19, f2.Center + new Vector3(0, 0, 20)) with { Rotation = 0f, HitboxRadius = 0.5f });
        f2.Actors.Add(Cll1Fixture.Actor(33, 0x4B1E, f2.Center + new Vector3(0, 0, 5)) with { HitboxRadius = 1.0f });
        f2.Actors.Add(Cll1Fixture.Actor(34, 0x4C3D, f2.Center + new Vector3(10, 0, 0)) with { Rotation = 89.999f * (MathF.PI / 180f) });
        f2.Actors.Add(Cll1Fixture.Actor(35, 0x4B18, f2.Center + new Vector3(-10, 0, 0)) with { Rotation = -90.004f * (MathF.PI / 180f) });
        f2.Frame(0);

        // DebuffTracker (< 2s clear vs >= 2s keep) + MaleficPortent + Filtered AOEs
        f2.Change(100, a => a with { Statuses = [new ReplayStatus(4773, 0, 0, START.AddSeconds(20))] }); f2.Frame(1);
        f2.Change(100, a => a with { Statuses = [] }); f2.Frame(2); // >= 2s remaining -> keeps 4773!
        f2.Change(34, a => a with { Cast = f2.Spell(47762, 2.2) with { Rotation = -90.004f * (MathF.PI / 180f) } });
        f2.Change(35, a => a with { Cast = f2.Spell(46683, 2.2) with { Rotation = 89.999f * (MathF.PI / 180f) } });
        f2.Change(20, a => a with { Cast = f2.Spell(46673, 2.2) with { Rotation = -90.004f * (MathF.PI / 180f) } });
        f2.Frame(2.5);
        f2.Change(100, a => a with { Tethers = [new ReplayTether(358, 1)] }); f2.Frame(3);
        f2.Change(100, a => a with { Tethers = [] });
        f2.Change(34, a => a with { Cast = null }); f2.Change(35, a => a with { Cast = null }); f2.Change(20, a => a with { Cast = null });
        f2.Effect(3.5, 46653);

        // UnyieldingWill (sourceSafe with GoalZones + unsafe perpendicular)
        f2.Change(100, a => a with { Statuses = [new ReplayStatus(4777, 0, 0, START.AddSeconds(25))] }); // SE (unsafe: 180 & -90.004; safe: -0.003 & 89.999)
        f2.Change(32, a => a with { Rotation = -0.003f * (MathF.PI / 180f), Tethers = [new ReplayTether(371, 33)] }); // S = safe
        f2.Change(33, a => a with { Tethers = [new ReplayTether(371, 100)] });
        f2.Frame(4);
        var srcAi = new AIHints();
        f2.Source!.Components.Single(c => c.GetType().Name == "UnyieldingWill").AddAIHints(0, f2.Viewer, default, srcAi);
        var natGoals = f2.Native.NavigationForHost(f2.NativeViewer).Where(z => z.Goal).ToArray();
        Check(srcAi.GoalZones.Count == natGoals.Length && natGoals.Length == 1, "Ad01Sword UnyieldingWill GoalZones count");
        f2.Change(32, a => a with { Position = f2.Center + new Vector3(0, 0, -20), Rotation = 180f * (MathF.PI / 180f) });
        f2.Frame(4.5); // source unsafe now!
        f2.Effect(5, 46656);

        // HeavensConfluence + NearFarFromHeaven + EchoingHushPuddle + SilentEight + SteelsbreathReleaseArena + ChainTether
        f2.Change(20, a => a with { Cast = f2.Spell(46662, 6) }); f2.Frame(6);
        f2.Change(20, a => a with { Cast = null });
        f2.Effect(6.2, 46662); f2.Effect(6.4, 46665);
        f2.Frame(7, packet: new MechanicEventIcon(648, 100, 100), native: () => f2.Region.Icon(100, 648, 100));
        f2.Change(1, a => a with { Cast = f2.Spell(47564, 7.2) }); f2.Frame(7.2);
        f2.Change(1, a => a with { Cast = null });
        f2.Effect(7.5, 46660);
        f2.Frame(8, packet: new MechanicEventIcon(499, 100, 100), native: () => f2.Region.Icon(100, 499, 100));
        f2.Effect(8.5, 46678);
        f2.Frame(9, packet: new MechanicEventEObjAnimation(30, 0x0001, 0x0002), native: () => f2.Region.EAnim(30, 0x00010002));
        f2.Frame(9.5, packet: new MechanicEventEObjAnimation(30, 0x0004, 0x0008), native: () => f2.Region.EAnim(30, 0x00040008));
        f2.Change(31, a => a with { RenderFlags = 1 }); f2.Frame(10);
        f2.Change(100, a => a with { Tethers = [new ReplayTether(163, 101)] }); f2.Frame(11);
        f2.Change(100, a => a with { Tethers = [] }); f2.Frame(11.5);
    }
}
