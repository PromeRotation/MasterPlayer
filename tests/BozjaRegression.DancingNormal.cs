using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDancingNormal(Action<string, Action> run)
    {
        run("DancingNormal source standard parameter cold casts grouped finish icon and raidwide", DancingStandard);
        run("DancingNormal source Spotlight exact position reverse active icon old dead party and empty", DancingSpots);
        run("DancingNormal source FunkyFloor maps alternating five then six unknown append and failures", DancingFloor);
        run("DancingNormal source LetsDance model states first clock hidden FIFO exact offsets", DancingSteps);
        run("DancingNormal source RideTheWaves map aliases safe clock two waves count ten sixteen", DancingWaves);
        run("DancingNormal source TwoFourSnapTwist sixteen starts four Finish locks FIFO offset", DancingTwists);
    }

    private static CastrumFixture DancingFixture(bool combat = true)
        => new(combat, alliance: DancingNormalCatalog.Definition) { ContentFinderOverride = 1019 };

    private static void DancingMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

    private static void DancingTimeline(CastrumFixture f, double at, ulong actor, ushort id)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actor, id), native: () => f.Region.PlayActionTimeline(actor, id));

    private static void DancingIcon(CastrumFixture f, double at, uint icon, ulong actor = 100, ulong target = 100)
        => f.Frame(at, packet: new MechanicEventIcon(icon, target, actor), native: () => f.Region.Icon(actor, icon, target));

    private static void DancingStandard()
    {
        foreach (var action in new uint[] { 42697, 42698, 42784, 42783, 42751, 42696, 42745, 42777, 42778, 42755 })
        {
            using var f = DancingFixture(false);
            f.Change(20, a => a with { Cast = f.Spell(action, total: 5, point: f.Center + Vector3.UnitX * 3) });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            f.Change(20, a => a with { Position = f.Center - Vector3.UnitZ * 8, Rotation = -1 }); f.Frame(2);
            f.Change(20, a => a with { Cast = null }); f.Frame(3);
        }
        using var bait = DancingFixture();
        bait.Frame(0);
        DancingIcon(bait, 1, 471, 100, 101);
        DancingIcon(bait, 2, 471, 102, 0xFFFFFFFF);
        Check(bait.Native.SeekerBaits[0].Target.Actor.Id == 101 && bait.Native.SeekerBaits[1].Target.Actor.Id == 102,
            "Dancing DeepCut target resolution and fallback");
        bait.Effect(3, 42695);
        bait.Change(102, a => a with { Dead = true }); bait.Frame(4);
        Check(bait.Native.SeekerBaits.Count == 0, "Dancing DeepCut FIFO and death");
    }

    private static void DancingSpots()
    {
        foreach (var point in new Vector3[] { new(112.5f, 0, 87.5f), new(87.5f, 0, 112.5f),
            new(95, 0, 87.5f), new(95, 0, 112.5f), new(95.00001f, 0, 112.5f) })
        {
            using var f = DancingFixture();
            f.Actors.Add(Cll1Fixture.Actor(30, 0x47B8, point));
            f.Frame(0);
            DancingTimeline(f, 1, 30, 0x11DC);
            DancingIcon(f, 2, 601);
            if (point == new Vector3(112.5f, 0, 87.5f))
            {
                var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "Spotlight");
                DancingConvertedGeometry(f, zone);
                var geometry = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
                var spot = zone.Join![0];
                Check(!geometry.IntersectsSegment(spot - Vector3.UnitX, spot + Vector3.UnitX), "Dancing spotlight interior segment safe");
                Check(geometry.IntersectsSegment(spot, f.Center), "Dancing spotlight outgoing segment blocked");
            }
            f.Change(100, a => a with { Position = new(87.48f, 0, 112.474f) }); f.Frame(3);
            f.Actors.Add(Cll1Fixture.Actor(112, 0, f.Center) with { Kind = 1, SubKind = 4, Dead = true,
                Statuses = [new(4460, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Party.Add(new(12, "", 112)); f.Frame(4);
            DancingTimeline(f, 5, 30, 0x2FCF);
            DancingIcon(f, 6, 601);
            f.Change(112, a => a with { Statuses = [] }); f.Frame(7);
            DancingTimeline(f, 8, 30, 0x2FD0);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "Spotlight"), "Dancing spot clear without status");
            DancingIcon(f, 9, 601);
            f.Frame(10);
        }
    }

    private static void DancingConvertedGeometry(CastrumFixture f, BozjaZone zone)
    {
        var geometry = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
        Check(geometry.GetContours().Count >= 2, "Dancing complement preserves safe hole contours");
        for (var x = 80f; x <= 120; x += .37f)
            for (var z = 80f; z <= 120; z += .41f)
                Check(geometry.Contains(new(x, 0, z), 0) == (zone.Distance(x, z) <= 0),
                    "Dancing converted geometry matches SDF across square and corners");
        Check(geometry.Contains(new(80, 0, 80)), "Dancing square corner remains dangerous");
    }

    private static void DancingFloor()
    {
        using var f = DancingFixture(); f.Frame(0);
        DancingMap(f, 1, 3, 0x20001);
        DancingMap(f, 1.1, 3, 0x200010);
        for (var i = 1; i <= 5; ++i) f.Effect(1 + i, 42742);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "FunkyFloor"), "Dancing first floor ends at five effects");
        DancingMap(f, 7, 3, 0x200010);
        for (var i = 1; i <= 6; ++i) f.Effect(7 + i, 42742);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "FunkyFloor"), "Dancing subsequent floor ends at six effects");
        DancingMap(f, 14, 3, 0x1234);
        DancingMap(f, 15, 3, 0x200010);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "FunkyFloor") == 96,
            "Dancing unknown map appends hidden 64 before valid map, false set publishes full tail");
        f.Effect(16, 42742);
        using var missing = DancingFixture(); missing.Frame(0);
        var component = missing.Source!.Components.Single(c => c.GetType().Name == "FunkyFloor");
        var sourceFailed = false;
        var nativeFailed = false;
        try { component.OnEventCast(missing.Session.World.Actors.Find(20)!, new ActorCastEvent(new ActionID(ActionType.Spell, 42742), 0, 0, 0, default, 0, 0, default)); }
        catch (IndexOutOfRangeException) { sourceFailed = true; }
        try { missing.Region.Effect(20, 42742); }
        catch (IndexOutOfRangeException) { nativeFailed = true; }
        Check(sourceFailed && nativeFailed, "Dancing missing floor map preserves source failure rather than guessed pattern");
        DancingMap(missing, 1, 3, 0x20001);
        missing.Effect(2, 42742);
    }

    private static void DancingSteps()
    {
        using var f = DancingFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x47B7, f.Center) with { ModelState = 5 });
        f.Frame(0);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "LetsDance"), "Dancing cold model state is not replayed on activation");
        for (var i = 0; i < 6; ++i)
        {
            f.Change(30, a => a with { ModelState = (byte)(i % 2 == 0 ? 7 : 5) });
            f.Frame(1 + i * .2);
        }
        var clocks = f.Native.Visible().Where(a => a.Cast.Rule.Component == "LetsDance").Select(a => a.Cast.Activation).ToArray();
        Check(clocks.Length == 2 && clocks[1] == clocks[0].AddSeconds(2), "Dancing first clock plus count*2");
        f.Tick(40);
        for (var i = 0; i < 6; ++i) f.Effect(41 + i, 39900);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "LetsDance"), "Dancing hidden steps promoted and consumed");
    }

    private static void DancingWaves()
    {
        uint[] maps = [0x04000400, 0x00020002, 0x08000800, 0x10001000, 0x00100010,
            0x20002000, 0x00200020, 0x00400040, 0x40004000, 0x80008000];
        foreach (var state in maps)
        {
            using var single = DancingFixture(); single.Frame(0);
            DancingMap(single, 1, 4, state);
            DancingMap(single, 1.1, 4, 0x80004);
            var zone = single.Native.Navigation(single.NativeViewer).Single(z => z.Key == "dancing/wave/safe");
            DancingConvertedGeometry(single, zone);
            var safe = single.Native.DancingWaveSafe!;
            var geometry = single.Native.ConvertNavigation(zone, single.Center, single.Native.SampleRadius).Single();
            var middle = safe.Origin + new Vector3(0, 0, 2.5f);
            Check(!geometry.IntersectsSegment(middle - Vector3.UnitX, middle + Vector3.UnitX), "Dancing wave safe interior segment");
            Check(geometry.IntersectsSegment(middle, middle + Vector3.UnitX * 5), "Dancing wave leaving safe segment blocked");
            var source = new BozjaZone("source", "RideTheWaves", default,
                new MerchantSwordInvertedTemplate(safe.Shape, safe.Origin, 0), default, 0);
            for (var x = middle.X - 3; x <= middle.X + 3; x += .125f)
                for (var z = 79f; z <= 86; z += .125f)
                    Check((zone.Distance(x, z) <= 0) == (source.Distance(x, z) <= 0),
                        "Dancing centered rectangle matches source ray including edge");
            single.Effect(2, 42744);
        }
        using var f = DancingFixture(); f.Frame(0);
        DancingMap(f, 1, 4, 0x04000400);
        DancingMap(f, 1.1, 4, 0x80004);
        for (var i = 1; i <= 16; ++i)
        {
            if (i == 5)
            {
                DancingMap(f, 5.1, 4, 0x80008000);
                DancingMap(f, 5.2, 4, 0x80004);
            }
            f.Effect(1 + i, 42744);
        }
        Check(f.Native.DancingWaveSafe == null && !f.Native.Visible().Any(a => a.Cast.Rule.Component == "RideTheWaves"),
            "Dancing waves count10/16 removes seven each and clears safe");
    }

    private static void DancingTwists()
    {
        foreach (var action in DancingNormalCatalog.TwistStarts)
        {
            using var f = DancingFixture(false);
            f.Change(20, a => a with { Cast = f.Spell(action, total: 5, point: f.Center + new Vector3(3, 0, -7)) });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 9, Rotation = -2 }); f.Frame(2);
            f.Change(20, a => a with { Cast = null }); f.Frame(3);
            foreach (var finish in new uint[] { 42722, 42705, 42706, 42724, 42725 })
            {
                var at = 4 + Array.IndexOf(new uint[] { 42722, 42705, 42706, 42724, 42725 }, finish) * 2;
                f.Change(20, a => a with { Cast = f.Spell(finish, at, 1) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + 1);
            }
        }
    }
}
