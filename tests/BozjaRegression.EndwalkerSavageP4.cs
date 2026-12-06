using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP4(Action<string, Action> run)
    {
        run("EndwalkerSavageP4 Lumina CFC BNpcName Action CastTime and Square Arena Bounds parity", EndwalkerSavageP4Client);
        run("EndwalkerSavageP4 P8S1 Hephaistos full mechanics both forks Sunforge Flares Vents Centaur1/2 Snake1/2 BlazingFootfalls parity", P8S1HephaistosFullTest);
        run("EndwalkerSavageP4 P8S2 Hephaistos full mechanics AshingBlaze NaturalAlignment1/2 EndOfDays HighConcept1/2 LimitlessDesolation EgoDeath Dominion parity", P8S2HephaistosFullTest);
    }

    private static void EndwalkerSavageP4Client()
    {
        Initialize();

        var cfc884 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(884);
        Check(cfc884.HasValue && cfc884.Value.TerritoryType.RowId == 1088, "Lumina CFC 884 -> T1088 (P8S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(11399) is { } n8 && !string.IsNullOrEmpty(n8.Singular.ToString()), "Lumina BNpcName 11399 Hephaistos");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [30992u] = 10,
            [30993u] = 10,
            [31032u] = 6,
            [31236u] = 8,
            [31237u] = 8,
            [31148u] = 43,
        };

        foreach (var def in new[] { EndwalkerSavageCatalog.P8S1Hephaistos, EndwalkerSavageCatalog.P8S2Hephaistos })
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        foreach (var (aid, extra) in expectedExtra)
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue && row!.Value.ExtraCastTime100ms == extra, $"Lumina ExtraCastTime {aid} == {extra}");
            Check(MathF.Abs(EndwalkerSavageCatalog.ExtraCastTime(aid) * 10f - extra) < 0.01f, $"Catalog ExtraCastTime {aid} == {extra * 0.1f}");
        }

        foreach (var def in new[] { EndwalkerSavageCatalog.P8S1Hephaistos, EndwalkerSavageCatalog.P8S2Hephaistos })
        {
            using var fx = EwSav2Fixture(def);
            fx.Frame(0);
            for (var x = 75f; x <= 125f; x += 2.3f)
                for (var z = 75f; z <= 125f; z += 2.3f)
                    Check(fx.Source!.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void P8S1HephaistosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);

        // Fork 1: CentaurFirst -> Centaur1 -> Intermission -> Snake1 -> FourfoldFires -> Flameviper -> Centaur2 -> Snake2 -> Enrage
        {
            double t = 0;
            using var f = EwSav2Fixture(EndwalkerSavageCatalog.P8S1Hephaistos);
            f.Change(1, a => a with { TargetId = 100 });
            f.Frame(t);

            void BossCast(uint aid, float dur, ulong target = 100, Vector3? pt = null)
            {
                t += 1.0;
                f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target, point: pt) });
                f.Frame(t);
                t += dur + 0.1;
                f.Change(1, a => a with { Cast = null });
                f.Frame(t);
            }

            // GenesisOfFlame
            BossCast(31044u, 5f);

            // VolcanicTorches + Sunforge + ConceptualOctaflare
            BossCast(30996u, 3f);
            BossCast(30967u, 3f);
            t += 1.0;
            f.Change(20, a => a with { Position = new(95f, 0f, 95f), Cast = f.Spell(31015u, t, 10f) });
            f.Change(1, a => a with { Cast = f.Spell(30992u, t, 8f) });
            f.Frame(t, compare: true);
            t += 5.5;
            f.Change(20, a => a with { Cast = null });
            f.Frame(t);
            f.EffectAt(t += 0.1, 31015u, 20, 100, new(95f, 0f, 95f)); // enters SunforgeCenterHint / SidesHint
            f.Frame(t, compare: true);
            t += 2.4;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t, compare: true); // enters SunforgeCenter + Conceptual.Show()
            f.Change(20, a => a with { Position = c, Cast = f.Spell(30994u, t += 0.2, 2f) });
            f.Frame(t, compare: true);
            t += 2.1;
            f.Change(20, a => a with { Cast = null });
            f.EffectAt(t += 0.2, 31000u, 20, 100, c); // EmergentOctaflare clears Conceptual

            // Flameviper tankbuster + co-tank taunt check
            BossCast(31045u, 5f, target: 100);
            f.Frame(t += 0.2, compare: true);
            f.EffectAt(t += 0.2, 31046u, 20, 100, c);

            // Fork -> Centaur (31051)
            BossCast(31051u, 3f);
            f.Frame(t += 0.2, compare: true); // Footprint knockback active
            f.EffectAt(t += 0.2, 28937u, 20, 100, c);

            // Centaur1: RearingRampage + Uplifts + StompDead
            BossCast(31027u, 5f);
            f.EffectAt(t += 0.5, 31028u, 20, 100, c);
            f.EffectAt(t += 0.5, 31028u, 20, 100, c);
            f.EffectAt(t += 0.5, 31061u, 20, 100, c);
            for (var i = 0; i < 8; ++i)
            {
                f.EffectAt(t += 0.2, 31029u, 20, (ulong)(100 + i), c);
                f.Frame(t, compare: i is 3 or 7);
            }
            BossCast(31030u, 5f);
            for (var i = 0; i < 4; ++i)
            {
                f.EffectAt(t += 0.5, 31031u, 20, 100, c);
                f.Frame(t, compare: true);
            }

            // Intermission: ManifoldFlames + NestOfFlamevipersBaited + NestOfFlamevipersEveryone + Tetraflare + Torches + GenesisOfFlame
            BossCast(31004u, 3f);
            BossCast(31055u, 3f);
            t += 1.0;
            f.Change(20, a => a with { Position = c, Cast = f.Spell(31058u, t, 8f) });
            f.Change(1, a => a with { Cast = f.Spell(31009u, t, 5f) });
            f.Frame(t, compare: true);
            t += 5.1;
            f.Change(1, a => a with { Cast = null });
            f.Change(20, a => a with { Cast = null });
            f.Frame(t);
            for (var i = 0; i < 4; ++i)
                f.EffectAt(t += 0.1, 29390u, 20, (ulong)(100 + i), c);
            f.Frame(t += 0.1, compare: true);
            f.EffectAt(t += 0.5, 31008u, 20, 100, c);

            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(31006u, t, 5f) });
            f.Frame(t, compare: true);
            t += 5.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
            f.EffectAt(t += 0.2, 31001u, 20, 100, c);
            f.EffectAt(t += 0.2, 31008u, 20, 100, c);

            t += 1.0;
            f.Change(20, a => a with { Position = c, Cast = f.Spell(31015u, t, 10f) });
            f.Frame(t, compare: true);
            t += 10.1;
            f.Change(20, a => a with { Cast = null });
            f.Frame(t);
            BossCast(31044u, 5f);

            // Snake1: SnakingKick + Gorgomanteia + IntoTheShadows + 2 waves Petrifaction + Ektothermos
            BossCast(31052u, 3f);
            f.Frame(t += 0.2, compare: true);
            f.EffectAt(t += 0.2, 31017u, 1, 100, c);
            BossCast(31002u, 3f);
            for (var i = 0; i < 8; ++i)
                f.Change((ulong)(100 + i), a => a with
                {
                    Statuses =
                    [
                        new(i < 4 ? 3004u : 3005u, 0, 1, f.Native.Now.AddSeconds(25)),
                        new((i & 1) == 0 ? 3351u : 3326u, 0, 1, f.Native.Now.AddSeconds(25)),
                    ]
                });
            BossCast(31018u, 3f);
            f.Actors.Add(Cll1Fixture.Actor(40, 0x3ACCu, new(100f, 0f, 85f)));
            f.Actors.Add(Cll1Fixture.Actor(41, 0x3ACCu, new(85f, 0f, 100f)));
            f.Actors.Add(Cll1Fixture.Actor(42, 0x3ACCu, new(100f, 0f, 115f)));
            f.Actors.Add(Cll1Fixture.Actor(43, 0x3ACCu, new(115f, 0f, 100f)));
            t += 1.0;
            f.Change(40, a => a with { Cast = f.Spell(31019u, t, 8f) });
            f.Change(41, a => a with { Cast = f.Spell(31019u, t, 8f) });
            f.Frame(t, compare: true); // Snake1 Gaze ForbiddenDirections check!
            t += 8.1;
            f.Change(40, a => a with { Cast = null });
            f.Change(41, a => a with { Cast = null });
            f.Frame(t);
            f.EffectAt(t += 0.2, 26404u, 20, 100, c);
            f.EffectAt(t += 0.2, 26404u, 20, 100, c);
            f.EffectAt(t += 0.2, 31021u, 20, 100, c);
            f.EffectAt(t += 0.2, 31023u, 20, 100, c);
            t += 1.0;
            f.Change(42, a => a with { Cast = f.Spell(31019u, t, 8f) });
            f.Change(43, a => a with { Cast = f.Spell(31019u, t, 8f) });
            f.Frame(t, compare: true);
            t += 8.1;
            f.Change(42, a => a with { Cast = null });
            f.Change(43, a => a with { Cast = null });
            f.Frame(t);
            f.EffectAt(t += 0.2, 26404u, 20, 100, c);
            f.EffectAt(t += 0.2, 26404u, 20, 100, c);
            f.EffectAt(t += 0.2, 31021u, 20, 100, c);
            f.EffectAt(t += 0.2, 31021u, 20, 100, c);
            f.EffectAt(t += 0.2, 31023u, 20, 100, c);
            f.EffectAt(t += 0.2, 31023u, 20, 100, c);
            foreach (var gId in new ulong[] { 40, 41, 42, 43 })
                f.Actors.RemoveAll(a => a.Id == gId);
            for (var i = 0; i < 8; ++i)
                f.Change((ulong)(100 + i), a => a with { Statuses = [] });
            BossCast(31210u, 5f);

            // FourfoldFires + ChtonicVent (moves diag & near) + Octaflare + Sunforge
            BossCast(30997u, 3f);
            BossCast(30962u, 3f);
            f.EffectAt(t += 0.5, 31060u, 20, 100, c);
            BossCast(30960u, 3f);
            f.Actors.Add(Cll1Fixture.Actor(45, 0x3AD0u, new(90f, 0f, 90f)));
            f.Change(20, a => a with { Position = new(90f, 0f, 90f), Cast = f.Spell(31013u, t += 0.2, 5f) });
            f.Frame(t, compare: true);
            t += 5.1;
            f.Change(20, a => a with { Cast = null });
            f.EffectAt(t += 0.2, 31013u, 20, 100, new(90f, 0f, 90f));
            f.Change(45, a => a with { Rotation = 0f });
            f.EffectAt(t += 0.2, 31012u, 45, 100, new(90f, 0f, 90f));
            f.Frame(t, compare: true);
            BossCast(31005u, 5f);
            f.EffectAt(t += 0.2, 31014u, 45, 100, new(90f, 0f, 120f));
            f.EffectAt(t += 0.2, 31054u, 20, 100, c);
            f.EffectAt(t += 0.2, 31000u, 20, 100, c);
            f.Change(1, a => a with { Cast = f.Spell(30993u, t += 0.5, 8f) });
            f.Frame(t);
            f.EffectAt(t += 0.2, 31011u, 45, 100, c);
            f.EffectAt(t += 0.2, 31054u, 20, 100, c);
            f.EffectAt(t += 0.2, 31014u, 45, 100, c);
            t += 7.5;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
            f.EffectAt(t += 0.2, 31001u, 20, 100, c);

            // Flameviper -> Centaur2 (QuadrupedalCrush, ConceptualDiflare, BlazingFootfalls)
            BossCast(31045u, 5f, target: 100);
            f.EffectAt(t += 0.2, 31046u, 20, 100, c);
            BossCast(31051u, 3f);
            f.EffectAt(t += 0.2, 28937u, 20, 100, c);
            BossCast(31237u, 5f, pt: new(115f, 0f, 100f));
            f.Frame(t += 0.2, compare: true);
            f.EffectAt(t += 0.2, 28933u, 20, 100, new(115f, 0f, 100f));
            BossCast(30999u, 3f);
            f.Frame(t += 0.2, compare: true); // CentaurDiflare stacks on healers
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(31032u, t, 12f), Targetable = true });
            f.Actors.Add(Cll1Fixture.Actor(46, 0x233Cu, c) with { Cast = f.Spell(31037u, t + 0.1, 2f, point: new(115f, 0f, 100f)) });
            f.Actors.Add(Cll1Fixture.Actor(47, 0x233Cu, c) with { Cast = f.Spell(31036u, t + 0.2, 2f, point: new(100f, 0f, 85f)) });
            f.Frame(t += 0.3, compare: true);
            t += 12.0;
            f.Change(1, a => a with { Cast = null, Targetable = false });
            f.Change(46, a => a with { Cast = null });
            f.Change(47, a => a with { Cast = null });
            f.Frame(t);
            f.Change(20, a => a with { Cast = f.Spell(31038u, t += 0.2, 0.6f) }); f.Frame(t); t += 0.7; f.Change(20, a => a with { Cast = null }); f.Frame(t, compare: true);
            f.EffectAt(t += 0.2, 31003u, 20, 100, c);
            f.Change(20, a => a with { Cast = f.Spell(28935u, t += 0.2, 0.8f) }); f.Frame(t); t += 0.9; f.Change(20, a => a with { Cast = null }); f.Frame(t, compare: true);
            f.Change(20, a => a with { Cast = f.Spell(31038u, t += 0.2, 0.6f) }); f.Frame(t); t += 0.7; f.Change(20, a => a with { Cast = null }); f.Frame(t, compare: true);
            f.Change(20, a => a with { Cast = f.Spell(28934u, t += 0.2, 0.8f) }); f.Frame(t); t += 0.9; f.Change(20, a => a with { Cast = null }); f.Frame(t, compare: true);
            t += 1.0;
            f.Change(20, a => a with { Cast = f.Spell(31015u, t, 10f) }); f.Frame(t);
            t += 10.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
            f.Change(1, a => a with { Targetable = true }); f.Frame(t += 0.2);

            // Flameviper -> Snake2 (IllusoryHephaistosSnakes Gorgospit + Petrifaction + Crown/Breath)
            BossCast(31045u, 5f, target: 100);
            f.EffectAt(t += 0.2, 31046u, 20, 100, c);
            BossCast(31052u, 3f);
            f.EffectAt(t += 0.2, 31017u, 1, 100, c);
            BossCast(31002u, 3f);
            for (var i = 0; i < 8; ++i)
                f.Change((ulong)(100 + i), a => a with
                {
                    Statuses =
                    [
                        new(3351u, 0, 1, f.Native.Now.AddSeconds(i < 4 ? 12 : 32)),
                        new(i < 4 ? 3352u : 3327u, 0, 1, f.Native.Now.AddSeconds(40)),
                    ]
                });
            BossCast(31018u, 3f);
            f.Actors.Add(Cll1Fixture.Actor(50, 0x3ACEu, new(85f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f });
            f.Actors.Add(Cll1Fixture.Actor(51, 0x3ACCu, new(100f, 0f, 85f)));
            f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(50, 0x11D2), native: () => f.Region.PlayActionTimeline(50, 0x11D2));
            t += 0.5;
            f.Change(51, a => a with { Cast = f.Spell(31019u, t, 8f) });
            f.Frame(t, compare: true);
            t += 8.1; f.Change(51, a => a with { Cast = null }); f.Frame(t);
            f.EffectAt(t += 0.2, 26404u, 20, 100, c); // Snakes appear -> Gorgospit active
            f.EffectAt(t += 0.2, 31021u, 20, 100, c);
            BossCast(31025u, 3f);
            f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(50, 0x11D2), native: () => f.Region.PlayActionTimeline(50, 0x11D2));
            f.Frame(t += 0.2, compare: true); // Gorgospit timeline preview check
            f.Change(50, a => a with { Cast = f.Spell(31026u, t += 0.2, 6f, point: new(85f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f } });
            f.Frame(t, compare: true);
            t += 6.1; f.Change(50, a => a with { Cast = null }); f.Frame(t);
            for (var k = 0; k < 4; ++k) f.EffectAt(t += 0.1, 31021u, 20, 100, c);
            f.EffectAt(t += 0.2, 31022u, 20, 100, c);
            f.EffectAt(t += 0.2, 31024u, 20, 100, c);

            // GenesisOfFlame -> Enrage -> Primary Destroyed cleanup (P8S1 SimplePhase exits on PrimaryActor.IsDestroyed)
            BossCast(31044u, 5f);
            f.Change(1, a => a with { Targetable = false });
            f.Frame(t += 0.5);
            BossCast(31050u, 5f);
            f.Actors.RemoveAll(a => a.Id == 1);
            f.Frame(t += 0.5);
            Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
                "P8S1 cleanup on Primary.Destroyed");
        }

        // Fork 2 smoke: verify SnakeFirst fork entry on 31052 after opening
        {
            double t = 0;
            using var f = EwSav2Fixture(EndwalkerSavageCatalog.P8S1Hephaistos);
            f.Change(1, a => a with { TargetId = 100 });
            f.Frame(t);
            void BossCast(uint aid, float dur)
            {
                t += 1.0;
                f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: 100) });
                f.Frame(t);
                t += dur + 0.1;
                f.Change(1, a => a with { Cast = null });
                f.Frame(t);
            }
            BossCast(31044u, 5f);
            BossCast(30997u, 3f);
            BossCast(30967u, 3f);
            BossCast(30993u, 8f);
            f.EffectAt(t += 0.2, 31001u, 20, 100, c);
            BossCast(31045u, 5f);
            f.EffectAt(t += 0.2, 31046u, 20, 100, c);
            BossCast(31052u, 3f);
            f.Frame(t += 0.2, compare: true);
            Check(f.Native.ActiveRules.Any(r => r.Component == "SnakingKick"), "P8S1 ForkSnake activates SnakingKick");
        }
    }

    private static void P8S2HephaistosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P8S2Hephaistos);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Aioniopyr -> TyrantsUnholyDarkness
        BossCast(31199u, 5f);
        BossCast(31197u, 5f);
        f.Frame(t += 0.2, compare: true); // TyrantsUnholyDarkness active around tanks
        f.EffectAt(t += 0.2, 31198u, 20, 100, c);

        // NaturalAlignment1: 2552 extra=0x209 -> 0x1E0 stack->spread -> TyrantsFlare -> AshingBlazeL -> 0x1DC fire->ice -> EndOfDays
        BossCast(31163u, 5f);
        f.Change(106, a => a with { Statuses = [new(2552u, 0x209, 1, f.Native.Now.AddSeconds(30))] });
        f.Change(107, a => a with { Statuses = [new(2552u, 0x209, 1, f.Native.Now.AddSeconds(30))] });
        f.Frame(t += 0.2);
        BossCast(31164u, 3f);
        f.Change(106, a => a with { Statuses = [new(2552u, 0x1E0, 1, f.Native.Now.AddSeconds(15))] });
        f.Frame(t += 0.2, compare: true);
        BossCast(31369u, 3f);
        f.Change(20, a => a with { Position = new(90f, 0f, 90f), Cast = f.Spell(31370u, t += 0.1, 3f, point: new(90f, 0f, 90f)) });
        f.Frame(t, compare: true);
        t += 3.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 31167u, 20, 100, c);
        f.Frame(t += 0.1, compare: true); // spread phase
        t += 0.5;
        f.Change(1, a => a with { Cast = f.Spell(31191u, t, 6f) });
        f.Frame(t, compare: true); // AshingBlazeL!
        t += 6.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 31168u, 20, 100, c); // CurMechanicProgress == 2 (AshingBlaze exit + NaturalAlignment wait)
        f.Actors.Add(Cll1Fixture.Actor(60, 0x3AE7u, new(80f, 0f, 85f)) with { Rotation = MathF.PI * 0.5f });
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(60, 0x11D3), native: () => f.Region.PlayActionTimeline(60, 0x11D3));
        f.Change(107, a => a with { Statuses = [new(2552u, 0x1DC, 1, f.Native.Now.AddSeconds(15))] });
        f.Frame(t += 0.2, compare: true);
        f.Change(60, a => a with { Cast = f.Spell(31371u, t += 0.5, 6f) });
        f.Frame(t, compare: true);
        t += 6.1; f.Change(60, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 31165u, 20, 100, c);
        f.EffectAt(t += 0.2, 31371u, 60, 100, c);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.2, 31166u, 20, 100, c);
        BossCast(31199u, 5f);

        // TyrantsUnholyDarkness
        BossCast(31197u, 5f);
        f.EffectAt(t += 0.2, 31198u, 20, 100, c);

        // HighConcept1: 3330..3332 (short <=15, long >15), 3346/3347 stacks, MapEffect towers, AshingBlazeL/R, Deconceptualize
        BossCast(31148u, 5f);
        f.Change(1, a => a with { Targetable = false });
        f.Change(100, a => a with { Statuses = [new(3330u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(101, a => a with { Statuses = [new(3331u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(102, a => a with { Statuses = [new(3332u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(103, a => a with { Statuses = [new(3330u, 0, 1, f.Native.Now.AddSeconds(25))] });
        f.Change(104, a => a with { Statuses = [new(3331u, 0, 1, f.Native.Now.AddSeconds(25))] });
        f.Change(105, a => a with { Statuses = [new(3332u, 0, 1, f.Native.Now.AddSeconds(25))] });
        f.Change(106, a => a with { Statuses = [new(3346u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(107, a => a with { Statuses = [new(3347u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Frame(t += 0.5, compare: true);
        BossCast(31158u, 3f);
        f.EffectAt(t += 0.2, 31149u, 20, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x1E, 0x00020001u), native: () => f.Region.MapEffect(0x1E, 0x00020001u));
        BossCast(31192u, 6f);
        f.EffectAt(t += 0.2, 31159u, 20, 100, c);
        BossCast(31158u, 3f);
        f.EffectAt(t += 0.2, 31152u, 20, 100, c);
        f.EffectAt(t += 0.2, 31150u, 20, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x24, 0x00020001u), native: () => f.Region.MapEffect(0x24, 0x00020001u));
        BossCast(31191u, 6f);
        f.EffectAt(t += 0.2, 31159u, 20, 100, c);
        f.Frame(t += 0.2, compare: true);
        f.Change(1, a => a with { Targetable = true });
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });
        BossCast(31374u, 3f);
        BossCast(31199u, 5f);

        // LimitlessDesolation: 8 TyrantsFire spreads -> 8 MapEffect towers (NO PredictedDamage!) -> TyrantsFlareLimitless -> 8 Bursts
        BossCast(30189u, 5f);
        f.Frame(t += 0.2, compare: true); // verify 0 PredictedDamage on LimitlessDesolation
        for (var i = 0; i < 8; ++i)
        {
            f.EffectAt(t += 0.2, 30192u, 20, (ulong)(100 + i), c);
            if (i < 6)
            {
                byte[] indices = [0x4C, 0x4D, 0x50, 0x4E, 0x4F, 0x51];
                var idx = indices[i];
                f.Frame(t += 0.2, packet: new MechanicEventMapEffect(idx, 0x00020001u), native: () => f.Region.MapEffect(idx, 0x00020001u));
            }
            if (i == 6)
            {
                f.Change(20, a => a with { Position = new(95f, 0f, 95f), Cast = f.Spell(31368u, t += 0.2, 3f, point: new(95f, 0f, 95f)) });
                f.Frame(t, compare: true);
                t += 3.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
            }
        }
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x0A, 0x00020001u), native: () => f.Region.MapEffect(0x0A, 0x00020001u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x0B, 0x00020001u), native: () => f.Region.MapEffect(0x0B, 0x00020001u));
        f.Frame(t += 0.2, compare: true);
        for (var i = 0; i < 8; ++i) f.EffectAt(t += 0.2, 31189u, 20, (ulong)(100 + i), c);
        BossCast(31199u, 5f);

        // TyrantsUnholyDarkness -> NaturalAlignment2 (InverseMagicks 3349) -> EndOfDays x2 -> AshingBlaze
        BossCast(31197u, 5f);
        f.EffectAt(t += 0.2, 31198u, 20, 100, c);
        BossCast(31163u, 5f);
        f.Change(106, a => a with { Statuses = [new(2552u, 0x209, 1, f.Native.Now.AddSeconds(30))] });
        BossCast(31170u, 3f);
        f.Change(106, a => a with { Statuses = [new(3349u, 0, 1, f.Native.Now.AddSeconds(25)), new(2552u, 0x209, 1, f.Native.Now.AddSeconds(25))] });
        BossCast(31164u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(60, 0x11D3), native: () => f.Region.PlayActionTimeline(60, 0x11D3));
        f.Change(106, a => a with { Statuses = [new(3349u, 0, 1, f.Native.Now.AddSeconds(25)), new(2552u, 0x1E0, 1, f.Native.Now.AddSeconds(15))] });
        f.Frame(t += 0.2, compare: true); // Inverted! First part is Spread!
        f.EffectAt(t += 0.2, 31168u, 20, 100, c);
        f.EffectAt(t += 0.2, 31167u, 20, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(60, 0x11D3), native: () => f.Region.PlayActionTimeline(60, 0x11D3));
        f.Change(106, a => a with { Statuses = [new(3349u, 0, 1, f.Native.Now.AddSeconds(25)), new(2552u, 0x1DC, 1, f.Native.Now.AddSeconds(15))] });
        f.Frame(t += 0.2, compare: true); // Inverted! First part is Ice (31166)!
        f.EffectAt(t += 0.2, 31166u, 20, 100, c);
        f.EffectAt(t += 0.2, 31165u, 20, 100, c);
        f.Change(106, a => a with { Statuses = [] });
        BossCast(31191u, 6f);
        BossCast(31199u, 5f);

        // TyrantsUnholyDarkness -> HighConcept2 + EndOfDaysTethered -> EgoDeath -> Aionagonia -> Dominion x2 -> Enrage -> Death
        BossCast(31197u, 5f);
        f.EffectAt(t += 0.2, 31198u, 20, 100, c);
        BossCast(31148u, 5f);
        f.Change(1, a => a with { Targetable = false });
        f.Change(100, a => a with { Statuses = [new(3330u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(101, a => a with { Statuses = [new(3331u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(102, a => a with { Statuses = [new(3332u, 0, 1, f.Native.Now.AddSeconds(8))] });
        f.Change(103, a => a with { Statuses = [new(3330u, 0, 1, f.Native.Now.AddSeconds(25)), new(3345u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(104, a => a with { Statuses = [new(3331u, 0, 1, f.Native.Now.AddSeconds(25)), new(3346u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(105, a => a with { Statuses = [new(3332u, 0, 1, f.Native.Now.AddSeconds(25))] });
        f.Change(106, a => a with { Statuses = [new(3345u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(107, a => a with { Statuses = [new(3346u, 0, 1, f.Native.Now.AddSeconds(12))] });
        BossCast(31158u, 3f);
        f.EffectAt(t += 0.2, 31149u, 20, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x28, 0x00020001u), native: () => f.Region.MapEffect(0x28, 0x00020001u));
        BossCast(31191u, 6f);
        f.EffectAt(t += 0.2, 31159u, 20, 100, c);
        BossCast(31158u, 3f);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x3AE6u, new(80f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f });
        f.Frame(t += 0.2, packet: new MechanicEventTether(70, 10u, 100), native: () => f.Region.Tether(70, 10u, 100));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0x34, 0x00020001u), native: () => f.Region.MapEffect(0x34, 0x00020001u));
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.2, 31161u, 70, 100, c);
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Statuses = [] });
        f.Change(1, a => a with { Targetable = true });
        f.Frame(t += 0.5);

        // EgoDeath
        BossCast(31162u, 10f);
        f.Change(100, a => a with { Statuses = [new(2999u, 0, 1, f.Native.Now.AddSeconds(15))] });
        f.Frame(t += 0.2, compare: true);
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(t += 0.5);

        // Aionagonia -> Dominion x2
        BossCast(31266u, 8f);
        for (var round = 0; round < 2; ++round)
        {
            BossCast(31193u, 7f);
            f.Frame(t += 0.2, compare: true);
            for (var i = 0; i < 4; ++i)
                f.EffectAt(t += 0.1, 31195u, 20, (ulong)(100 + i), c);
            t += 0.5;
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(80 + round * 10 + i), 0x233Cu, new(90f + i * 5f, 0f, 100f))
                    with { Cast = f.Spell(31196u, t, 7f) });
            f.Frame(t, compare: true);
            t += 7.1;
            for (var i = 0; i < 4; ++i)
                f.Change((ulong)(80 + round * 10 + i), a => a with { Cast = null });
            f.Frame(t);
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(31266u, t, 8f) });
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(85 + round * 10 + i), 0x233Cu, new(90f + i * 5f, 0f, 110f))
                    with { Cast = f.Spell(31196u, t, 7f) });
            f.Frame(t, compare: true);
            t += 7.1;
            for (var i = 0; i < 4; ++i)
                f.Change((ulong)(85 + round * 10 + i), a => a with { Cast = null });
            f.Frame(t);
            t += 1.0;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Boss death cleanup
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P8S2 cleanup on boss death");
    }
}
