using System.Numerics;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunZeless(Action<string, Action> run)
    {
        run("Zeless standard grouped casts arena map and cold status replay", ZelessOrdinary);
        run("Zeless fonts portal order multiple updates cached original actors and Finish count", ZelessFonts);
        run("Zeless fireballs portal order rotation animation and delayed mechanics", ZelessBalls);
        run("Zeless status knockback pull strict immunity clock and pyre loss", ZelessStatuses);
        run("Zeless bait original target dynamic cone Effect Finish death and numeric identity", ZelessBaits);
        run("Zeless actual rectangular knockback geometry point segment and contours", ZelessGeometry);
        run("Zeless cold status strict immunity min distance and negative portal angles", ZelessBoundaries);
    }

    private static CastrumFixture ZelessFixture(bool combat = true)
        => new(combat, alliance: SildihnZelessCatalog.Definition) { ContentFinderOverride = 868 };

    private static ReplayActorState ZelessActor(ulong id, uint oid, Vector3 position, float rotation = 0)
        => Cll1Fixture.Actor(id, oid, position) with { Rotation = rotation };

    private static void ZelessOrdinary()
    {
        using var f = ZelessFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(29851) });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        var at = 1d;
        foreach (var action in new uint[] { 29856, 29851, 29853, 29870 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at++);
            f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        }
        f.Frame(at++, packet: new MechanicEventMapEffect(0x14, 0x80004), native: () => f.Region.MapEffect(0x14, 0x80004));
        f.Change(20, a => a with { Cast = f.Spell(29870, at) }); f.Frame(at++);
        f.Change(20, a => a with { Cast = null }); f.Frame(at++);
        f.Change(20, a => a with { Cast = f.Spell(1, at) }); f.Frame(at++);
        f.Change(20, a => a with { Cast = null }); f.Frame(at++);
    }

    private static void ZelessFonts()
    {
        using var f = ZelessFixture(); f.Frame(0);
        var c = f.Center;
        f.Actors.Add(ZelessActor(30, 0x39B1, c)); f.Frame(1);
        f.Actors.Add(ZelessActor(31, 0x39B1, c)); f.Frame(2);
        f.Actors.Add(ZelessActor(40, 0x1EB761, c)); f.Frame(3);
        f.Change(30, a => a with { Cast = f.Spell(29861, 4) }); f.Frame(4);
        f.Change(30, a => a with { Cast = null }); f.Frame(5);
        f.Change(31, a => a with { Cast = f.Spell(29861, 6) }); f.Frame(6);
        f.Change(31, a => a with { Cast = null }); f.Frame(7);
        f.Actors.RemoveAll(a => a.Id is 30 or 31 or 40); f.Frame(8);
        f.Actors.Add(ZelessActor(41, 0x1EB761, c)); f.Frame(9);
        f.Actors.Add(ZelessActor(32, 0x39B1, c)); f.Frame(10);
        f.Change(41, a => a with { Position = c + Vector3.UnitZ * 10 }); f.Frame(11);
        f.Actors.Add(ZelessActor(33, 0x39B1, c - Vector3.UnitZ * 10)); f.Frame(12);
        f.Actors.Add(ZelessActor(50, 0x39AF, c + Vector3.UnitX * 20)); f.Frame(13);
        f.Actors.Add(ZelessActor(42, 0x1EB761, c + Vector3.UnitZ * 20)); f.Frame(14);
        f.Change(50, a => a with { Cast = f.Spell(29839, 15) }); f.Frame(15);
        f.Change(50, a => a with { Cast = null }); f.Frame(16);
        f.Actors.RemoveAll(a => a.Id == 50); f.Frame(17);
        f.Actors.Add(ZelessActor(43, 0x1EB761, c + Vector3.UnitZ * 20)); f.Frame(18);
        f.Tick(30);
    }

    private static void ZelessBalls()
    {
        using var f = ZelessFixture(); f.Frame(0);
        var c = f.Center;
        f.Actors.Add(ZelessActor(30, 0x39AF, c - Vector3.UnitX * 5)); f.Frame(1);
        f.Actors.Add(ZelessActor(40, 0x1EB761, c - Vector3.UnitX * 5, MathF.PI / 2)); f.Frame(2);
        f.Frame(3, packet: new MechanicEventEObjAnimation(40, 0x40, 0x80), native: () => f.Region.EAnim(40, 0x400080));
        f.Frame(4, packet: new MechanicEventEObjAnimation(40, 0x100, 0x200), native: () => f.Region.EAnim(40, 0x1000200));
        f.Change(20, a => a with { Cast = f.Spell(29858, 5) }); f.Frame(5);
        f.Change(20, a => a with { Cast = f.Spell(29863, 6) }); f.Frame(6);
        f.Actors.Add(ZelessActor(41, 0x1EB761, c + Vector3.UnitX * 5)); f.Frame(7);
        f.Actors.Add(ZelessActor(31, 0x39AF, c + Vector3.UnitX * 5)); f.Frame(8);
        f.Actors.Add(ZelessActor(42, 0x1EB761, c + Vector3.UnitX * 30, MathF.PI / 2)); f.Frame(9);
        f.Change(42, a => a with { Position = c - Vector3.UnitX * 5 }); f.Frame(10);
        f.Actors.Add(ZelessActor(32, 0x39AF, c - Vector3.UnitX * 5)); f.Frame(11);
        for (var i = 0; i < 4; ++i)
        {
            f.Change(30, a => a with { Cast = f.Spell(29839, 12 + 2 * i) }); f.Frame(12 + 2 * i);
            f.Change(30, a => a with { Cast = null }); f.Frame(13 + 2 * i);
        }
        f.Tick(30);
    }

    private static void ZelessStatuses()
    {
        using var f = ZelessFixture();
        var c = f.Center;
        f.Actors.Add(ZelessActor(30, 0x39AD, c));
        f.Actors.Add(ZelessActor(31, 0x39AB, c + Vector3.UnitX * 5));
        f.Frame(0);
        f.Change(30, a => a with { Statuses = [new(2397, 0x1CA, 1, START.AddSeconds(100))] }); f.Frame(1);
        f.Change(31, a => a with { Statuses = [new(2397, 0x1CB, 1, START.AddSeconds(100))] }); f.Frame(2);
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(20))] }); f.Frame(3);
        f.Change(30, a => a with { Statuses = [new(2397, 0x1C1, 1, START.AddSeconds(100))] }); f.Frame(4);
        f.Change(31, a => a with { Statuses = [new(2397, 0x1F3, 1, START.AddSeconds(100))] }); f.Frame(5);
        f.Change(31, a => a with { Statuses = [] }); f.Frame(6);
        f.Change(100, a => a with { Statuses = [] }); f.Frame(7);
        f.Effect(8, 29859, 30); f.Effect(9, 29864, 31);
        f.Change(20, a => a with { Cast = f.Spell(29866, 10) }); f.Frame(10);
        f.Change(20, a => a with { Cast = null }); f.Frame(11);
    }

    private static void ZelessBaits()
    {
        using var f = ZelessFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(29868, 1) }); f.Frame(1);
        f.Change(100, a => a with { Position = f.Center - Vector3.UnitZ * 10 }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.ZelessBaitViews(f.NativeViewer).Count() == 1, "Zeless bait Finish keeps event-ended bait");
        f.Effect(4, 29868, 1);
        Check(f.Native.ZelessBaitViews(f.NativeViewer).Count() == 1, "Zeless unrelated caster does not remove bait");
        f.Effect(5, 29868, 20);
        f.Change(20, a => a with { Cast = f.Spell(29868, 6, target: 101) }); f.Frame(6);
        f.Change(101, a => a with { Dead = true }); f.Frame(7);
        Check(!f.Native.ZelessBaitViews(f.NativeViewer).Any(), "Zeless dead target removes event-ended bait");
    }

    private static void ZelessGeometry()
    {
        using var f = ZelessFixture(); f.Frame(0);
        f.Actors.Add(ZelessActor(30, 0x39AD, f.Center) with
            { Statuses = [new(2397, 0x1CA, 1, START.AddSeconds(100))] });
        f.Frame(1);
        var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "InfernGale");
        var geometry = f.Native.ConvertNavigation(zone, f.Center, 29.5f).Single();
        for (var x = f.Center.X - 24; x < f.Center.X + 24; x += .413f)
            for (var z = f.Center.Z - 29; z < f.Center.Z + 29; z += .617f)
                Check(geometry.Contains(new(x, 0, z), 0) == (zone.Distance(x, z) <= 0), "Zeless rectangular knockback actual host predicate");
        Check(geometry.IntersectsSegment(f.Center - Vector3.UnitX * 20, f.Center + Vector3.UnitX * 20, 0),
            "Zeless knockback forbidden crossing segment");
        Check(geometry.GetContours().Count != 0, "Zeless rectangular knockback forbidden contours retained");
        Markers();
        f.Frame(2, packet: new MechanicEventMapEffect(0x14, 0x80004), native: () => f.Region.MapEffect(0x14, 0x80004));
        Markers();
        void Markers()
        {
            foreach (var offset in new[] { Vector3.Zero, Vector3.UnitX * 10, -Vector3.UnitZ * 10 })
                foreach (var delta in new[] { Vector3.UnitX * 30, -Vector3.UnitZ * 40, new Vector3(30, 0, 40), Vector3.Zero })
                {
                    var from = f.Center + offset;
                    var to = from + delta;
                    var sourceFrom = new BossMod.WPos(from.X, from.Z);
                    var sourceTo = new BossMod.WPos(to.X, to.Z);
                    Vector3? expected = null;
                    if (f.Source!.Arena.InBounds(sourceTo)) expected = to;
                    else
                    {
                        var direction = sourceTo - sourceFrom;
                        var length = direction.Length();
                        if (length != 0)
                        {
                            direction /= length;
                            var hit = f.Source.Arena.IntersectRayBounds(sourceFrom, direction);
                            if (hit <= length) expected = (sourceFrom + hit * direction).ToVec3();
                        }
                    }
                    var actual = f.Native.ZelessProjectedMarker(from, to);
                    Check(expected.HasValue == actual.HasValue && (!expected.HasValue || Vector3.Distance(expected.Value, actual!.Value) < .0001f),
                        "Zeless actual rectangle source projected marker intersection");
                }
        }
    }

    private static void ZelessBoundaries()
    {
        using var f = ZelessFixture(false);
        f.Actors.Add(ZelessActor(30, 0x39AD, f.Center) with
            { Statuses = [new(2397, 0x1CA, 1, START.AddSeconds(100))] });
        f.Actors.Add(ZelessActor(31, 0x39AB, f.Center + Vector3.UnitX * 5) with
            { Statuses = [new(2397, 0x1CB, 1, START.AddSeconds(100))] });
        f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(20))] });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "InfernGale")
            && f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "InfernWellPull"),
            "Zeless cold immunity shields Gale but never source Pull override");
        var well = f.Native.ActiveRules.Single(r => r.Component == "InfernWellPull");
        var wellOrigin = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "InfernWellPull").Origin;
        foreach (var distance in new[] { 0f, .5f, 1f, 1.01f, 20f })
        {
            f.Change(100, a => a with { Position = wellOrigin + Vector3.UnitX * distance }); f.Frame(2 + distance);
            Check(f.Native.ZelessMovements(f.NativeViewer, well).Any() == (distance > 1),
                $"Zeless pull minimum distance distance={distance} viewer={f.NativeViewer.Actor.Position} well={f.Native.Navigation(f.NativeViewer).FirstOrDefault(z => z.Component == "InfernWellPull")?.Origin}");
        }
        f.Actors.Add(ZelessActor(40, 0x39AF, f.Center - Vector3.UnitX * 5)); f.Frame(30);
        f.Actors.Add(ZelessActor(50, 0x1EB761, f.Center - Vector3.UnitX * 5, -MathF.PI)); f.Frame(31);
        f.Frame(32, packet: new MechanicEventEObjAnimation(50, 0x100, 0x200), native: () => f.Region.EAnim(50, 0x1000200));
    }
}
