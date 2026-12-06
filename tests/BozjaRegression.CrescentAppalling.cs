using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCrescentAppalling(Action<string, Action> run)
    {
        run("Crescent Appalling source ordinary follow effect finish and hammer future AI", CrescentAppallingOrdinary);
        run("Crescent Appalling source forward reverse EAnim chain swap four effects and guide", CrescentAppallingChains);
        run("Crescent Appalling source roulette baseline direction gates five sequences and strict expiry", CrescentAppallingRoulette);
        run("Crescent Appalling source cold per component cast and existing tether replay", CrescentAppallingCold);
    }

    private static void CrescentAppallingCold()
    {
        foreach (var swapped in new[] { false, true })
        {
            using var f = CrescentCEFixture(CrescentAppallingCatalog.Definition);
            f.Change(1, a => a with { Cast = f.Spell(0xC26E, 0, 5) });
            for (var i = 0; i < 4; ++i)
            {
                var point = f.Center + new Vector3(MathF.Sin(i * MathF.PI / 2), 0, MathF.Cos(i * MathF.PI / 2)) * 20;
                f.Actors.Add(Cll1Fixture.Actor((ulong)(1000 + i * 10), 0x4D90, point) with
                {
                    Tethers = [new((ushort)(swapped && i == 3 ? 0xCF : 0xE), swapped && i == 3 ? 1000UL : 1UL)],
                });
            }
            f.Frame(0);
            Check(f.Native.CrescentChain.Entry(0) == null && f.Native.CrescentChain.SwapDone == swapped,
                "Appalling cold swap preserves schedule state before shape confirmation");
            f.Actors.Add(Cll1Fixture.Actor(996, 0x1EC02A, f.Center) with { Kind = 7 });
            f.Frame(.1, packet: new MechanicEventEObjAnimation(996, 0, 0x20),
                native: () => f.Region.EAnim(996, 0x20));
            Check(f.Native.CrescentChain.Entry(0) is { Kind: 0xC273 },
                "Appalling cold existing order accepts later real shape confirmation");
        }
    }

    private static void CrescentAppallingGoals(CastrumFixture f, AIHints source)
    {
        var native = f.Native.Navigation(f.NativeViewer).Where(z => z.Goal).ToArray();
        Check(source.GoalZones.Count == native.Length, "Appalling source guide/prep goal count");
        for (var i = 0; i < native.Length; ++i)
        {
            var geometry = native[i].Shape!.Resolve(native[i].Origin, native[i].Rotation, null);
            for (var x = f.Center.X - 21; x < f.Center.X + 21; x += .417f)
                for (var z = f.Center.Z - 21; z < f.Center.Z + 21; z += .439f)
                    Check(source.GoalZones[i](new(x, z)) == (geometry.Contains(new(x, 0, z), 0) ? native[i].GoalPriority : 0),
                        "Appalling exact source goal score and native circle");
        }
    }

    private static void AppallingEffect(CastrumFixture f, double at, uint action, ulong actor, uint sequence, ushort rotation = 0)
        => f.Frame(at, packet: new MechanicEventActionEffect(actor, 1, action, 0, 0, default, sequence, 0, rotation, []),
            native: () => f.Region.Effect(actor, action, globalSequence: sequence, rotationInt: rotation));

    private static void CrescentAppallingOrdinary()
    {
        using var f = CrescentCEFixture(CrescentAppallingCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in new uint[] { 0xC271, 0xC273, 0xC53B, 0xC53D, 0xC280, 0xC282, 0xC285, 0xC286 })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, 3, f.Center + Vector3.UnitX * 8) });
            f.Frame(time);
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 10, Rotation = 1.37f });
            f.Frame(time += .1d);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            AppallingEffect(f, time += .1d, action, 20, (uint)(time * 100));
        }
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center) with
                { Cast = f.Spell(0xC282, time, 5 + i, f.Center + Vector3.UnitX * (i * 5)) });
        f.Frame(time);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "AppallingAOEs" && a.Risky) == 2,
            "Appalling hammer current and next display risk");
        Check(f.Native.Navigation(f.NativeViewer).Count(z => z.Component == "AppallingAOEs" && !z.Goal) == 3,
            "Appalling hammer all future batches feed navigation");
        f.Change(30, a => a with { Dead = true }); f.Frame(time += .1d);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "AppallingAOEs") == 3, "Appalling death alone retains pending");
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(time += .1d);
        f.Frame(time + 10);
    }

    private static void CrescentAppallingChains()
    {
        foreach (var reverse in new[] { false, true })
        {
            using var f = CrescentCEFixture(CrescentAppallingCatalog.Definition);
            for (var i = 0; i < 4; ++i)
            {
                var angle = i * MathF.PI / 2;
                var point = f.Center + new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 20;
                f.Actors.Add(Cll1Fixture.Actor((ulong)(1000 + i * 10), 0x4D90, point));
                f.Actors.Add(Cll1Fixture.Actor((ulong)(996 + i * 10), 0x1EC02A, point) with { Kind = 7 });
            }
            f.Frame(0);
            f.Change(1, a => a with { Cast = f.Spell(reverse ? 0xC26Eu : 0xC26Du, .1, 5) }); f.Frame(.1);
            for (var i = 0; i < 4; ++i)
            {
                var keeper = (ulong)(1000 + i * 10);
                var guide = keeper - 4;
                f.Frame(.2 + i * .1, packet: new MechanicEventTether(keeper, 0xE, 1),
                    native: () => f.Region.Tether(keeper, 0xE, 1));
                ushort state = i % 2 == 0 ? (ushort)0x20 : (ushort)2;
                f.Frame(.25 + i * .1, packet: new MechanicEventEObjAnimation(guide, 0, state),
                    native: () => f.Region.EAnim(guide, state));
            }
            if (reverse)
            {
                Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "AppallingAOEs"), "Appalling reverse keeps chain preview hidden before swap");
                f.Frame(.7, packet: new MechanicEventTether(1000, 0xCF, 1020),
                    native: () => f.Region.Tether(1000, 0xCF, 1020));
            }
            f.Frame(.8);
            Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "AppallingAOEs") == 2,
                "Appalling only next two confirmed instructions visible");
            for (var i = 0; i < 4; ++i)
            {
                var at = 10 + i * 4.5d;
                var id = (ulong)(40 + i);
                var action = i % 2 == 0 ? 0xC273u : 0xC271u;
                f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center + Vector3.UnitX * 20) with
                    { Cast = f.Spell(action, at, 1) });
                f.Frame(at);
                if (i == 0 && f.Native.CrescentChainGuide.Target(f.Native.CrescentChain, f.Center) is { } oldSpot)
                {
                    f.Change(100, a => a with { Position = oldSpot, Cast = f.Spell(100, at + 1.3d, 5) });
                    f.Frame(at + 1.3d);
                }
                AppallingEffect(f, at + 1.4d, action, id, (uint)(50 + i));
                if (i == 0)
                {
                    Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Key == "crescent/chain/kick"),
                        "Appalling source old guide spot immediately becomes kick danger while casting");
                    f.Change(100, a => a with { Cast = null });
                    f.Frame(at + 1.41d);
                    Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Key == "crescent/chain/kick"),
                        "Appalling broken cast ends kicker before half-second fallback");
                }
                AppallingEffect(f, at + 1.5d, action, id, (uint)(50 + i));
            }
            Check(f.Native.CrescentChainGuide.Resolved == 4, "Appalling duplicate effect never advances guide twice");
            f.Frame(30);
        }
    }

    private static void CrescentAppallingRoulette()
    {
        using var f = CrescentCEFixture(CrescentAppallingCatalog.Definition);
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(38 + i), 0x233C, f.Center) with { Rotation = i * .2f });
        f.Actors.Add(Cll1Fixture.Actor(90, 0x1EC02B, f.Center) with { Kind = 7, Rotation = .7f });
        f.Actors.Add(Cll1Fixture.Actor(91, 0x1EC02C, f.Center) with { Kind = 7, Rotation = .3f });
        f.Frame(0);
        f.Change(1, a => a with { Cast = f.Spell(0xC27B, .1, 5) }); f.Frame(.1);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "DeathRouletteGrid") == 1,
            "Appalling roulette center alone until all orientations fresh");
        for (var i = 0; i < 3; ++i) f.Change((ulong)(38 + i), a => a with { Rotation = a.Rotation + .5f });
        f.Frame(.2);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "DeathRouletteGrid") == 1,
            "Appalling three changed helpers cannot infer fourth");
        f.Change(41, a => a with { Rotation = a.Rotation + .5f }); f.Frame(.3);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "DeathRouletteGrid") == 5,
            "Appalling four fresh helpers publish full grid");
        f.Frame(.4, packet: new MechanicEventEObjAnimation(90, 0, 0x20), native: () => f.Region.EAnim(90, 0x20));
        f.Frame(.5, packet: new MechanicEventEObjAnimation(91, 0, 0x10), native: () => f.Region.EAnim(91, 0x10));
        for (var i = 0; i < 5; ++i)
        {
            AppallingEffect(f, 1 + i * .1d, (uint)(0xC27C + Math.Min(i, 2)), (ulong)(38 + Math.Min(i, 3)), (uint)(100 + i));
            AppallingEffect(f, 1.01 + i * .1d, (uint)(0xC27C + Math.Min(i, 2)), (ulong)(38 + Math.Min(i, 3)), (uint)(100 + i));
        }
        Check(!f.Native.CrescentRoulette.Armed, "Appalling fifth unique cell clears whole grid atomically");
        AppallingEffect(f, 2, 0xC27B, 1, 200);
        f.Frame(17.38); f.Frame(17.3801);
        Check(!f.Native.CrescentRoulette.Armed, "Appalling effect-only arm strict activation plus1 expiry");
    }
}
