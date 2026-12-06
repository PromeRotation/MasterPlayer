using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.Geometry;

internal static partial class BozjaRegression
{
    private static MasterPlayer.Replay.ReplayActorState TinyActor(ulong id, uint oid, Vector3 position)
        => Cll1Fixture.Actor(id, oid, position) with { ObjectIndex = (ushort)((id % 80) * 2), IsEnemy = true };

    private static void RunCrescentTiny(Action<string, Action> run)
    {
        run("Crescent Tiny source quake dualcast seven previews and meteor tombstones", CrescentTinyOrdinary);
        run("Crescent Tiny source grow direction direct helper hold recovery and holy score", CrescentTinyGrow);
        run("Crescent Tiny source mixed pairs length order activation refinement and retention", CrescentTinyPairs);
        run("Crescent Tiny source comet links death untether and cold input", CrescentTinyComets);
        run("Crescent Tiny source cold dead actors five apprentices and candidate filters", CrescentTinyCold);
        run("Crescent Tiny source projected circles geometry segment and zero direction", CrescentTinyProjection);
        run("Crescent Tiny source hot dead creation tether precedes death", CrescentTinyHotDead);
        run("Crescent Tiny source split same clock packet frames retain published ordering", CrescentTinySplitFrames);
    }

    private static void CrescentTinyGoals(CastrumFixture f, AIHints source)
    {
        var native = f.Native.Navigation(f.NativeViewer).Where(z => z.Goal).ToArray();
        Check(source.GoalZones.Count == native.Length, "Tiny ordered goal count");
        for (var i = 0; i < native.Length; ++i)
        {
            var geometry = native[i].Shape!.Resolve(native[i].Origin, 0, null);
            for (var x = f.Center.X - 21; x < f.Center.X + 21; x += .417f)
                for (var z = f.Center.Z - 21; z < f.Center.Z + 21; z += .439f)
                {
                    var point = new Vector3(x, 0, z);
                    var score = geometry is IGoalPriorityGeometry scored ? scored.PriorityAt(point)
                        : geometry.Contains(point, 0) ? native[i].GoalPriority : 0;
                    Check(source.GoalZones[i](new(x, z)) == score,
                        $"Tiny exact goal {i} point={x:R}/{z:R}: source={source.GoalZones[i](new(x, z)):R} native={score:R}");
                }
        }
    }

    private static void TinyEffect(CastrumFixture f, double at, uint action, ulong actor, uint sequence)
        => f.Frame(at, packet: new MechanicEventActionEffect(actor, 1, action, 0, 0, default, sequence, 0, 0, []),
            native: () => f.Region.Effect(actor, action, globalSequence: sequence));

    private static void CrescentTinyOrdinary()
    {
        using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
        f.Frame(0);
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(TinyActor((ulong)(30 + i), 0x233C, f.Center) with
                { Cast = f.Spell((uint)(48323 + i), .1, 4 + i * 2) });
        f.Frame(.1);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "TinyQuake") == 2
            && f.Native.Visible().Count(a => a.Cast.Rule.Component == "TinyQuake" && a.Risky) == 1,
            "Tiny quake displays two with one risky");
        TinyEffect(f, 4.4, 48323, 30, 11);
        f.Change(30, a => a with { Cast = null }); f.Frame(4.5);
        f.Frame(11);
        for (var i = 0; i < 7; ++i)
            f.Actors.Add(TinyActor((ulong)(40 + i), 0x233C, f.Center) with
                { Cast = f.Spell(i == 3 ? 48318u : 48319u, 12, i < 3 ? 6 : i == 3 ? 8 : 10) });
        f.Frame(12);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "DiminutiveDualcast") == 7,
            "Tiny complete seven-entry dualcast preview");
        f.Change(40, a => a with { Position = f.Center + Vector3.UnitX * 7 }); f.Frame(12.1);
        for (var i = 0; i < 3; ++i) TinyEffect(f, 18.3 + i * .001, 48319, (ulong)(40 + i), (uint)(20 + i));
        TinyEffect(f, 20.3, 48318, 43, 30);
        for (var i = 4; i < 7; ++i) TinyEffect(f, 22.3 + i * .001, 48319, (ulong)(40 + i), (uint)(20 + i));
        f.Change(20, a => a with { Cast = f.Spell(48321, 23, 4, f.Center + Vector3.UnitX * 4) }); f.Frame(23);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 10 }); f.Frame(23.1);
        TinyEffect(f, 27.3, 48321, 20, 50);
        TinyEffect(f, 27.31, 48321, 20, 50);
        f.Change(20, a => a with { Cast = null }); f.Frame(27.4);
        f.Frame(30);
    }

    private static void CrescentTinyGrow()
    {
        foreach (var holy in new[] { false, true })
        foreach (var reverse in new[] { false, true })
        {
            using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(TinyActor((ulong)(1000 + i), 0x4C6E,
                    f.Center + new Vector3(MathF.Sin(i * MathF.PI / 2), 0, MathF.Cos(i * MathF.PI / 2)) * 14));
            f.Actors.Add(TinyActor(2000, holy ? 0x4C71u : 0x4C6Fu, f.Actors.Single(a => a.Id == 1000).Position));
            f.Frame(0);
            f.Change(2000, a => a with { Position = f.Center + new Vector3(.1f, 0, 14) }); f.Frame(.1);
            f.Change(2000, a => a with { Position = f.Center + new Vector3(reverse ? 2 : -2, 0, 14) }); f.Frame(.2);
            f.Frame(11.5);
            f.Frame(11.5001);
            var action = holy ? 48312u : 48311u;
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 10, Cast = f.Spell(action, 12, 2) }); f.Frame(12);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 8 }); f.Frame(12.1);
            TinyEffect(f, 14.3, action, 20, 100);
            f.Actors.RemoveAll(a => a.Id == 2000); f.Frame(14.31);
            f.Frame(15.2);
            f.Frame(15.21);
            f.Change(1, a => a with { Cast = f.Spell(48306, 16, 3) }); f.Frame(16);
            f.Frame(17);
        }
        // Resolving helpers remain authoritative without any reconstruction input.
        using var direct = CrescentCEFixture(CrescentTinyCatalog.Definition);
        direct.Change(20, a => a with { Cast = direct.Spell(48312, 0, 2) });
        direct.Frame(0);
        direct.Frame(.1);
        direct.Change(20, a => a with { Cast = null }); direct.Frame(.2);
        direct.Frame(10);
    }

    private static void CrescentTinyPairs()
    {
        using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
        var lengths = new[] { 20f, 4f, 12f, 8f };
        for (var i = 0; i < 4; ++i)
        {
            var point = f.Center + new Vector3(i * 3 - 5, 0, i * 2 - 6);
            var oid = i % 2 == 0 ? 0x4C70u : 0x4C72u;
            f.Actors.Add(TinyActor((ulong)(1000 + i * 2), oid, point - Vector3.UnitX * lengths[i] / 2)
                with { Tethers = [new(415, (ulong)(1001 + i * 2))] });
            f.Actors.Add(TinyActor((ulong)(1001 + i * 2), oid, point + Vector3.UnitX * lengths[i] / 2));
        }
        f.Frame(0);
        var entries = f.Native.CrescentTinyPairs.Upcoming(f.Native.Now, 4).ToArray();
        Check(entries.Select(e => e.Distance).SequenceEqual(new float[] { 4, 8, 12, 20 }), "Tiny pair length orders mixed sequence");
        f.Frame(6);
        f.Frame(6.01);
        var first = entries[0];
        f.Change(20, a => a with { Position = first.Origin, Cast = f.Spell(48312, 7, 2) }); f.Frame(7);
        TinyEffect(f, 9.3, 48312, 20, 1);
        TinyEffect(f, 9.31, 48312, 20, 1);
        f.Change(20, a => a with { Cast = null }); f.Frame(9.4);
        f.Frame(12.6);
        f.Frame(13.6);
        var flare = entries.First(e => !e.Holy);
        f.Change(20, a => a with { Position = flare.Origin, Cast = f.Spell(48311, 14, 2) }); f.Frame(14);
        TinyEffect(f, 16.3, 48311, 20, 2);
        f.Actors.RemoveAll(a => a.Id == flare.Key.First); f.Frame(16.31);
        f.Frame(17.2); f.Frame(17.21);
        f.Frame(30);
        f.Change(1, a => a with { Cast = f.Spell(50762, 31, 3) }); f.Frame(31);
    }

    private static void CrescentTinyComets()
    {
        using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
        f.Actors.Add(TinyActor(1000, 0x4C74, f.Center + Vector3.UnitX * 3));
        f.Actors.Add(TinyActor(1001, 0x4C74, f.Center - Vector3.UnitX * 3));
        f.Actors.Add(TinyActor(2000, 0x4C6E, f.Center) with { Tethers = [new(422, 1000)] });
        f.Frame(0);
        Check(f.Native.CrescentTinyForcedTarget(f.NativeViewer) == 1000, "Tiny cold comet forced target");
        f.Frame(.1, packet: new MechanicEventTether(1, 422, 1001), native: () => f.Region.Tether(1, 422, 1001));
        f.Frame(.2, packet: new MechanicEventTether(1, 422, 1001), native: () => f.Region.Tether(1, 422, 1001));
        f.Change(2000, a => a with { Tethers = [] }); f.Frame(.3);
        f.Change(1001, a => a with { Dead = true }); f.Frame(.4);
        f.Actors.RemoveAll(a => a.Id == 1001); f.Frame(.5);
        f.Frame(10);
    }

    private static void CrescentTinyCold()
    {
        foreach (var combat in new[] { false, true })
        {
            using var f = CrescentCEFixture(CrescentTinyCatalog.Definition, combat);
            for (var i = 0; i < 5; ++i)
                f.Actors.Add(TinyActor((ulong)(1000 + i), 0x4C6E,
                    f.Center + new Vector3(MathF.Sin(i * 1.2f), 0, MathF.Cos(i * 1.2f)) * 14));
            f.Actors.Add(TinyActor(1100, 0x4C6E, f.Center) with { Dead = true });
            f.Actors.Add(TinyActor(1200, 0x4C71, f.Center) with { Dead = true });
            f.Actors.Add(TinyActor(1201, 0x4C6F, f.Center) with { Dead = true });
            f.Actors.Add(TinyActor(1300, 0x4C74, f.Center) with { Dead = true, Tethers = [new(422, 1000)] });
            f.Frame(0);
            if (!combat) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Native.CrescentTinyComets.Maximum == 0, "Tiny cold dead comet removed before tether replay");
            f.Frame(.9); f.Frame(1); f.Frame(1.1);
            f.Actors.Add(TinyActor(1400, 0x4C71, f.Actors.Single(a => a.Id == 1000).Position));
            f.Frame(2);
            f.Change(1400, a => a with { Position = f.Center + new Vector3(-3, 0, 14) }); f.Frame(2.1);
            f.Frame(13.6);
            f.Actors.Add(TinyActor(1500, 0x4C74, f.Center));
            f.Frame(14);
            f.Frame(14.1, packet: new MechanicEventTether(1, 422, 1500), native: () => f.Region.Tether(1, 422, 1500));
            var source = f.Source!.Components.Single(c => c.GetType().Name == "Comet");
            void Targets()
            {
                var ai = new AIHints();
                foreach (var actor in f.Session.World.Actors)
                    if (actor.IsTargetable && !actor.IsAlly && !actor.IsDead && actor.CharacterSpawnIndex >= 0)
                        ai.PotentialTargets.Add(new(actor, 0, false));
                source.AddAIHints(0, f.Viewer, default, ai);
                Check((ai.ForcedTarget?.InstanceID ?? 0) == f.Native.CrescentTinyForcedTarget(f.NativeViewer),
                    "Tiny forced target exact source PotentialTargets filters");
            }
            Targets();
            f.Change(1500, a => a with { IsEnemy = false }); f.Frame(14.3); Targets();
            f.Actors.Add(TinyActor(1501, 0x4C74, f.Center) with { ObjectIndex = 201 });
            f.Frame(14.4);
            f.Frame(14.5, packet: new MechanicEventTether(1000, 422, 1501), native: () => f.Region.Tether(1000, 422, 1501));
            Targets();
        }
    }

    private static void CrescentTinyProjection()
    {
        var center = new Vector3(0, 0, 0);
        var origin = new Vector3(10, 0, 0);
        var flare = new Vector3(-15, 0, 0);
        var template = new CrescentKnockbackTemplate(center, origin, 15, 100, [], [flare]);
        var geometry = template.Resolve(default, 0, null);
        var source = new SDKnockbackInCircleAwayFromOriginPlusAOECircles(new(0, 0), new(10, 0), 15, 100,
            [new(-15, 0)], 18, 1);
        for (var x = -25f; x < 25; x += .417f)
            for (var z = -25f; z < 25; z += .439f)
                if (x * x + z * z <= 32 * 32)
                {
                    Check(source.Distance(new(x, z)) == template.SourceDistance(x, z), "Tiny projected circle raw predicate");
                    Check(source.Contains(new(x, z)) == geometry.Contains(new(x, 0, z), 0), "Tiny projected circle production membership");
                }
        Check(!geometry.Contains(new(0, 0, -20), 0) && !geometry.Contains(new(0, 0, 20), 0)
            && geometry.IntersectsSegment(new(0, 0, -20), new(0, 0, 20), 0),
            "Tiny projection segment catches interior danger between safe endpoints");
        Check(source.Contains(new(10, 0)) == geometry.Contains(origin, 0), "Tiny zero-direction projection");
    }

    private static void CrescentTinyHotDead()
    {
        using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
        f.Actors.Add(TinyActor(1500, 0x4C74, f.Center));
        f.Frame(0);
        f.Actors.Add(TinyActor(1600, 0x4C6E, f.Center) with { Dead = true, Tethers = [new(422, 1500)] });
        f.Frame(.1);
        Check(f.Native.CrescentTinyComets.Maximum == 0, "Tiny hot dead caster tether is removed by later death callback");
    }

    private static void CrescentTinySplitFrames()
    {
        using var f = CrescentCEFixture(CrescentTinyCatalog.Definition);
        for (var i = 0; i < 4; ++i)
        {
            var oid = i % 2 == 0 ? 0x4C70u : 0x4C72u;
            f.Actors.Add(TinyActor((ulong)(40 + i * 2), oid, f.Center - Vector3.UnitX * (4 - i)));
            f.Actors.Add(TinyActor((ulong)(41 + i * 2), oid, f.Center + Vector3.UnitX * (4 - i)));
        }
        f.Frame(0);
        for (var i = 0; i < 4; ++i)
        {
            var from = (ulong)(40 + i * 2);
            var to = from + 1;
            f.Frame(.1, packet: new MechanicEventTether(from, 415, to), native: () => f.Region.Tether(from, 415, to));
        }
        Check(f.Native.CrescentTinyPairs.Upcoming(f.Native.Now, 4).Select(e => e.Distance).SequenceEqual(new float[] { 8, 6, 4, 2 }),
            "Tiny source publishes one pending pair per update even with equal event clocks");
    }
}
