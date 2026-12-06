using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMerchantSword(Action<string, Action> run)
    {
        run("MerchantSword ordinary hot cold and personal unsafe directions", SwordOrdinaryTest);
        run("MerchantSword debuff status slots safe unsafe angles and lose", SwordDebuffTest);
        run("MerchantSword floor snapshot magnet knockback and first caster", SwordFloorTest);
        run("MerchantSword rocks original references lane duplicate and missing status", SwordRocksTest);
        run("MerchantSword confluence FIFO Icon original targets", SwordTidesTest);
        run("MerchantSword Unyielding ordered original chain safe unsafe and Effect", SwordChainTest);
        run("MerchantSword attract repel first custom SDF and sequential movements", SwordKnockbackTest);
        run("MerchantSword overlap clocks distances dead party and drawing channels", SwordOverlapTest);
    }

    private static CastrumFixture SwordFixture(bool combat = true)
        => new(combat, alliance: MerchantSwordCatalog.Definition) { ContentFinderOverride = 1066 };

    private static ReplayStatus SwordStatusValue(uint id, int slot = 0)
        => new(id, 0, 1, START.AddSeconds(90)) { SlotIndex = slot };

    private static void SwordOrdinaryTest()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = SwordFixture(!cold); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null, "Sword source CFC discovery");
            var at = 1d;
            foreach (var action in MerchantSwordCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Tankbuster or BozjaRuleKind.Raidwide).SelectMany(r => r.Actions).Distinct())
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); at++;
            }
            f.Change(100, a => a with { Statuses = [SwordStatusValue(4777)] }); f.Frame(at++);
            foreach (var action in new uint[] { 47571, 47994 })
                foreach (var rotation in new[] { -90.004f, -.003f, 180, 89.999f })
                {
                    f.Change(20, a => a with { Cast = f.Spell(action, at) with { Rotation = rotation * (MathF.PI / 180f) } }); f.Frame(at);
                    f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); at++;
                }
        }
    }

    private static void SwordDebuffTest()
    {
        using var f = SwordFixture(); f.Frame(0);
        var source = f.Source!.Components.Single(c => c.GetType().Name == "DebuffTracker");
        Angle[] Angles(int slot, bool unsafeSide = false)
            => (Angle[])source.GetType().GetMethod(unsafeSide ? "GetUnsafeAngles" : "GetAngles")!.Invoke(source, [slot])!;
        for (uint id = 4773; id <= 4784; ++id)
        {
            f.Change(100, a => a with { Statuses = [SwordStatusValue(id)] }); f.Frame(id - 4772);
            Check(((uint[])source.GetType().GetField("Malefic")!.GetValue(source)!).SequenceEqual(f.Native.SwordDebuffs.Malefic), "Sword exact status slots");
            foreach (var slot in new[] { -1, 0, 1, 7, 8 })
            {
                Check(Angles(slot).Select(a => a.Rad).SequenceEqual(f.Native.SwordDebuffs.Angles(slot)), "Sword safe angles");
                Check(Angles(slot, true).Select(a => a.Rad).SequenceEqual(f.Native.SwordDebuffs.Angles(slot, true)), "Sword unsafe angles");
                foreach (var ns in new[] { false, true })
                    Check(((Angle?)source.GetType().GetMethod("GetUnyieldingAngle")!.Invoke(source, [slot, ns]))?.Rad == f.Native.SwordDebuffs.UnyieldingAngle(slot, ns), "Sword diagonal angle");
            }
        }
        f.Change(100, a => a with { Statuses = [] }); f.Frame(20);
        Check(f.Native.SwordDebuffs.Malefic.All(v => v == 0), "Sword Lose clears slot");
    }

    private static void SwordFloorTest()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = SwordFixture(!cold);
            f.Change(100, a => a with { Statuses = [SwordStatusValue(4822), SwordStatusValue(4837, 1)] });
            f.Change(20, a => a with { Cast = f.Spell(46644, 0) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            f.Change(100, a => a with { Statuses = [SwordStatusValue(4821)] }); f.Frame(1);
            SwordCompareMovements(f);
            f.Change(20, a => a with { Cast = null }); f.Frame(2);
            Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "ConcentravityMagnetFloor"), "Sword floor watched finish");
        }
    }

    private static void SwordRocksTest()
    {
        using var f = SwordFixture(); f.Frame(0);
        PariAdd(f, 30, 0x4B15, f.Center + Vector3.UnitX * 4);
        PariAdd(f, 31, 0x4B15, f.Center + Vector3.UnitZ * 5);
        f.Change(30, a => a with { Statuses = [SwordStatusValue(4966), SwordStatusValue(4967, 1)] });
        f.Change(31, a => a with { Statuses = [SwordStatusValue(4967)] }); f.Frame(1);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(2);
        PariAdd(f, 30, 0x4B15, f.Center + Vector3.UnitX * 12); f.Frame(3);
        f.Change(20, a => a with { Rotation = 89.999f * (MathF.PI / 180), Cast = f.Spell(46615, 4) }); f.Frame(4);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "WillOfTheUnderworldRocks") == 1, "Sword destroyed old rock loses statuses and returns after default AOE");
        f.Change(20, a => a with { Cast = null }); f.Frame(5);
        f.Change(20, a => a with { Cast = f.Spell(46615, 6) }); f.Frame(6);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "WillOfTheUnderworldRocks") == 1, "Sword cleared rock fallback");
    }

    private static void SwordTidesTest()
    {
        using var f = SwordFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(46625, 1) }); f.Frame(1);
        f.Effect(2, 46627); f.Effect(3, 46628);
        f.Frame(4, packet: new MechanicEventIcon(376, 100, 100), native: () => f.Region.Icon(100, 376, 100));
        f.Frame(5, packet: new MechanicEventIcon(376, 101, 101), native: () => f.Region.Icon(101, 376, 101));
        f.Effect(6, 46624);
        f.Change(101, a => a with { Dead = true }); f.Frame(7);
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "HeavensConfluenceIcon"), "Sword icon Effect and death");
    }

    private static void SwordChainTest()
    {
        foreach (var reverse in new[] { false, true })
        {
            using var f = SwordFixture(); f.Frame(0);
            PariAdd(f, 30, 0x4B16, f.Center + new Vector3(0, 0, -20));
            PariAdd(f, 31, 0x4B17, f.Center + new Vector3(0, 0, -10));
            f.Change(30, a => a with { Rotation = MathF.PI }); f.Frame(1);
            void Tether(double at, ulong source, ulong target)
                => f.Frame(at, packet: new MechanicEventTether(source, 371, target), native: () => f.Region.Tether(source, 371, target));
            if (reverse) { Tether(2, 31, 100); Tether(3, 30, 31); }
            else { Tether(2, 30, 31); Tether(3, 31, 100); }
            f.Change(100, a => a with { Statuses = [SwordStatusValue(4777)] }); f.Frame(4);
            f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 8 }); f.Frame(5);
            SwordCompareBaitDrawing(f);
            f.Effect(6, 46631);
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(7);
            f.Effect(8, 46630);
            Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "UnyieldingWill"), "Sword exact first Effect clears chain");
        }
    }

    private static void SwordKnockbackTest()
    {
        foreach (var action in new uint[] { 46635, 46636 })
        {
            using var f = SwordFixture(); f.Frame(0);
            f.Change(20, a => a with { Position = f.Center - Vector3.UnitX * 15, Cast = f.Spell(action, 1) with { TargetId = 100 } }); f.Frame(1);
            SwordCompareMovements(f);
            var sourceKb = f.Source!.Components.Single(c => c.GetType().Name == "ConcentrativityRocks");
            var ai = new AIHints();
            sourceKb.AddAIHints(0, f.Viewer, default, ai);
            var nativeZone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "ConcentrativityRocks");
            foreach (var point in new[] { new WPos(float.NaN, f.Center.Z), new WPos(f.Center.X - 15, f.Center.Z), new WPos(float.PositiveInfinity, f.Center.Z) })
                Check(ai.ForbiddenZones.Single().Item1.Distance(point) == nativeZone.Distance(point.X, point.Z), "Sword raw zero and nonfinite projection");
            f.Change(20, a => a with { Cast = null }); f.Frame(2);
            f.Effect(3, action); SwordCompareMovements(f);
        }
    }

    private static void SwordCompareMovements(CastrumFixture f)
    {
        foreach (var kb in f.Source!.Components.OfType<GenericKnockback>())
        {
            var expected = kb.CalculateMovements(0, f.Viewer);
            var rule = f.Native.ActiveRules.Single(r => r.Component == kb.GetType().Name);
            var actual = f.Native.SwordMovements(f.NativeViewer, rule).ToArray();
            Check(expected.Count == actual.Length, "Sword movement count");
            for (var i = 0; i < actual.Length; ++i)
                Check(expected[i].from.ToVec3() == actual[i].From && expected[i].to.ToVec3() == actual[i].To, "Sword exact sequential KB endpoints");
        }
    }

    private static void SwordOverlapTest()
    {
        using var f = SwordFixture(); f.Frame(0);
        PariAdd(f, 21, 0x233C, f.Center + Vector3.UnitZ * 15); f.Frame(.5);
        f.Change(20, a => a with { Position = f.Center - Vector3.UnitX * 15, Cast = f.Spell(46635, 1) }); f.Frame(1);
        f.Change(21, a => a with { Cast = f.Spell(46636, 2) }); f.Frame(2);
        SwordCompareMovements(f);
        f.Change(20, a => a with { Cast = null }); f.Change(21, a => a with { Cast = null }); f.Frame(3);
        SwordCompareMovements(f);
        f.Effect(4, 46635);
        f.Change(101, a => a with { Dead = true }); f.Frame(5);
        f.Frame(6, packet: new MechanicEventIcon(376, 100, 100), native: () => f.Region.Icon(100, 376, 100));
        f.Frame(7, packet: new MechanicEventTether(20, 371, 100), native: () => f.Region.Tether(20, 371, 100));
        SwordCompareBaitDrawing(f);
        f.Frame(8, packet: new MechanicEventTether(21, 371, 20), native: () => f.Region.Tether(21, 371, 20));
        SwordCompareBaitDrawing(f);
    }

    private static void SwordCompareBaitDrawing(CastrumFixture f)
    {
        foreach (var component in f.Source!.Components.OfType<GenericBaitAway>())
        {
            var sink = new MechanicDrawSink(new());
            using (MechanicDrawSink.Install(sink))
            {
                component.DrawArenaBackground(0, f.Viewer);
                component.DrawArenaForeground(0, f.Viewer);
            }
            var rule = f.Native.ActiveRules.Single(r => r.Component == component.GetType().Name);
            var actual = f.Native.SwordBaitViews(f.NativeViewer, rule).ToArray();
            var expected = sink.Commands.Where(c => c is MechanicDrawZoneRect or MechanicDrawZoneCircle).ToArray();
            Check(expected.Length == actual.Length, $"Sword bait drawing count {rule.Component}: {expected.Length}/{actual.Length}");
            foreach (var outline in new[] { false, true })
            {
                var e = expected.Where(c => c is MechanicDrawZoneRect rect ? rect.Outline == outline : ((MechanicDrawZoneCircle)c).Outline == outline).ToArray();
                var a = actual.Where(c => c.Outline == outline).ToArray();
                Check(e.Length == a.Length, $"Sword independent background/outline {rule.Component}");
                for (var i = 0; i < a.Length; ++i)
                    if (e[i] is MechanicDrawZoneRect rect)
                        Check(rect.Origin.ToVec3() == a[i].Cast.Origin && rect.LenFront == ((MasterPlayer.Spatial.SafeZone.RayRectangleTemplate)a[i].Cast.Shape).Length,
                            "Sword bait drawing original origin and live length");
                    else
                        Check(((MechanicDrawZoneCircle)e[i]).Center.ToVec3() == a[i].Cast.Origin, "Sword bait drawing original target");
            }
        }
    }
}
