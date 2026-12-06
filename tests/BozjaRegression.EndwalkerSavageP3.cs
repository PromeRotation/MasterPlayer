using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP3(Action<string, Action> run)
    {
        run("EndwalkerSavageP3 Lumina CFC BNpcName Action CastTime and Arena Bounds Clipper parity", EndwalkerSavageP3Client);
        run("EndwalkerSavageP3 P6S Hegemone full mechanics Synergy Polyominoid Exocleaver PathogenicCells Agonies Choros Transmission Cachexia Ptera parity", P6SHegemoneFullTest);
        run("EndwalkerSavageP3 P7S Agdistis full mechanics Border Aero Blades Holy Bough WindsHoly Knockback ForbiddenFruit1-10 parity", P7SAgdistisFullTest);
    }

    private static void EndwalkerSavageP3Client()
    {
        Initialize();

        var cfc881 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(881);
        Check(cfc881.HasValue && cfc881.Value.TerritoryType.RowId == 1084, "Lumina CFC 881 -> T1084 (P6S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(11381) is { } n6 && !string.IsNullOrEmpty(n6.Singular.ToString()), "Lumina BNpcName 11381 Hegemone");

        var cfc877 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(877);
        Check(cfc877.HasValue && cfc877.Value.TerritoryType.RowId == 1086, "Lumina CFC 877 -> T1086 (P7S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(11374) is { } n7 && !string.IsNullOrEmpty(n7.Singular.ToString()), "Lumina BNpcName 11374 Agdistis");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [30855u] = 7,
            [30851u] = 5,
            [30849u] = 5,
            [30744u] = 5,
            [30753u] = 12,
            [30758u] = 8,
        };

        foreach (var def in new[] { EndwalkerSavageCatalog.P6SHegemone, EndwalkerSavageCatalog.P7SAgdistis })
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

        // P6S square arena parity
        using (var f6 = EwSav2Fixture(EndwalkerSavageCatalog.P6SHegemone))
        {
            f6.Frame(0);
            for (var x = 75f; x <= 125f; x += 2.3f)
                for (var z = 75f; z <= 125f; z += 2.3f)
                    Check(f6.Source!.Arena.InBounds(new(x, z)) == f6.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"P6S InBounds mismatch at ({x:F1},{z:F1})");
        }

        // P7S initial 128-gon + small platforms + N/EW/Center bridges + restore Clipper bounds parity
        void CheckBoundsParity(CastrumFixture fx, string label)
        {
            Check(MathF.Abs(fx.Source!.Arena.Center.X - fx.Native.Center.X) < 0.01f
                && MathF.Abs(fx.Source.Arena.Center.Z - fx.Native.Center.Z) < 0.01f,
                $"P7S {label} Center mismatch: source={fx.Source.Arena.Center} native={fx.Native.Center}");
            for (var x = 72f; x <= 128f; x += 2.1f)
                for (var z = 72f; z <= 128f; z += 2.1f)
                    Check(fx.Source.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"P7S {label} InBounds mismatch at ({x:F1},{z:F1})");
        }

        using var f7 = EwSav2Fixture(EndwalkerSavageCatalog.P7SAgdistis);
        f7.Frame(0);
        CheckBoundsParity(f7, "initial 128-gon");
        f7.Frame(1.0, packet: new MechanicEventMapEffect(0, 0x00800040u), native: () => f7.Region.MapEffect(0, 0x00800040u));
        CheckBoundsParity(f7, "small platforms no bridges");
        f7.Frame(2.0, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f7.Region.MapEffect(1, 0x00020001u));
        CheckBoundsParity(f7, "small + N bridge");
        f7.Frame(3.0, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f7.Region.MapEffect(2, 0x00020001u));
        CheckBoundsParity(f7, "small + N+EW bridges");
        f7.Frame(4.0, packet: new MechanicEventMapEffect(6, 0x00020001u), native: () => f7.Region.MapEffect(6, 0x00020001u));
        CheckBoundsParity(f7, "small + all bridges");
        f7.Frame(5.0, packet: new MechanicEventMapEffect(1, 0x00800004u), native: () => f7.Region.MapEffect(1, 0x00800004u));
        CheckBoundsParity(f7, "small - N bridge");
        f7.Frame(6.0, packet: new MechanicEventMapEffect(0, 0x08000004u), native: () => f7.Region.MapEffect(0, 0x08000004u));
        CheckBoundsParity(f7, "restored 128-gon");
    }

    private static void P6SHegemoneFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P6SHegemone);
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

        // HemitheosDark -> Synergy (Normal MT/OT, Shirk/Taunt)
        BossCast(30816u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30855u, t, 6.3f) });
        f.Change(20, a => a with { Cast = f.Spell(30856u, t, 7f, target: 100) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, c) with { Cast = f.Spell(30857u, t, 7f, target: 101) });
        f.Frame(t, compare: true);
        t += 6.5;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.6;
        f.Change(20, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.2, 30856u, 1, 100, c, 100);
        f.EffectAt(t += 0.1, 30857u, 1, 101, c, 101);

        // Polyominoid + UnholyDarkness + Exocleaver
        BossCast(30822u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3AD9u, new(85f, 0f, 85f)));  // sq 0
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3AD9u, new(115f, 0f, 115f))); // sq 15
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u)); // + at 0
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(5, 0x00400020u), native: () => f.Region.MapEffect(5, 0x00400020u)); // x at 5
        f.Frame(t += 0.2, compare: true);
        BossCast(30865u, 4f);
        f.Change(20, a => a with { Cast = f.Spell(30866u, t += 0.2, 6f, target: 102) });
        f.Frame(t, compare: true);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30825u, t, 4f) });
        for (var i = 0; i < 4; ++i)
        {
            var rot = i * MathF.PI * 0.5f;
            f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x233Cu, c) with { Rotation = rot, Cast = f.Spell(30826u, t, 4f) with { Rotation = rot } });
        }
        f.Frame(t, compare: true);
        t += 4.1;
        f.Change(1, a => a with { Cast = null });
        for (var i = 0; i < 4; ++i)
            f.Change((ulong)(40 + i), a => a with { Cast = null });
        f.Frame(t, compare: true);
        f.EffectAt(t += 0.2, 30823u, 1, 20, c);
        t += 1.5;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.1, 30866u, 8, 102, c, 102);
        f.EffectAt(t += 0.3, 30827u, 1, 40, c);

        // PathogenicCells (limit cut 1..8)
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30820u, t, 8f) });
        f.Frame(t, packet: new MechanicEventIcon(79u, 100, 100), native: () => f.Region.Icon(100, 79u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(80u, 101, 101), native: () => f.Region.Icon(101, 80u, 101));
        f.Frame(t += 0.1, compare: true);
        t += 8.0;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        for (var i = 0; i < 8; ++i)
            f.EffectAt(t += 1.0, 30821u, 1, 40, c);

        // ExchangeOfAgonies + ChorosIxou
        BossCast(30797u, 3f);
        BossCast(30828u, 4f);
        f.Change(20, a => a with { Cast = f.Spell(30829u, t += 0.5, 7f, target: 102) }); // stack
        f.Change(21, a => a with { Cast = f.Spell(30832u, t, 7f, target: 104) });       // spread
        f.Frame(t, compare: true);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30849u, t, 4.5f) });
        f.Change(40, a => a with { Rotation = 0f, Cast = f.Spell(30853u, t, 5f) with { Rotation = 0f } });
        f.Change(41, a => a with { Rotation = MathF.PI, Cast = f.Spell(30853u, t, 5f) with { Rotation = MathF.PI } });
        f.Frame(t, compare: true);
        t += 4.6;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t, compare: true);
        t += 0.6;
        f.Change(40, a => a with { Cast = null });
        f.Change(41, a => a with { Cast = null });
        f.Frame(t, compare: true);
        f.Change(20, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.Frame(t, compare: true);
        t += 2.5;
        f.Change(40, a => a with { Rotation = MathF.PI * 0.5f, Cast = f.Spell(31212u, t, 0.5f) });
        f.Frame(t);
        t += 0.6;
        f.Change(40, a => a with { Cast = null });
        f.Frame(t, compare: true);

        // Synergy (Chelic) -> HemitheosDark -> Transmission + ChorosIxou
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30858u, t, 7f, target: 100) });
        f.Frame(t, compare: true);
        t += 7.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.1, 30858u, 1, 100, c, 100);
        BossCast(30816u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30817u, t, 5f) });
        f.Frame(t, packet: new MechanicEventTether(100, 208u, 1), native: () => f.Region.Tether(100, 208u, 1)); // snake
        f.Frame(t += 0.1, packet: new MechanicEventTether(102, 209u, 1), native: () => f.Region.Tether(102, 209u, 1)); // wing
        f.Change(100, a => a with { Statuses = [new(3400u, 0, 1, f.Native.Now.AddSeconds(1.5))] });
        f.Change(102, a => a with { Statuses = [new(3315u, 0, 1, f.Native.Now.AddSeconds(1.5))] });
        f.Frame(t += 0.2, compare: true);
        t += 4.8;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 3.0;
        f.Change(100, a => a with { Statuses = [new(3316u, 0, 1, f.Native.Now.AddSeconds(3))] });
        f.Change(102, a => a with { Statuses = [new(3362u, 0, 1, f.Native.Now.AddSeconds(3))] });
        BossCast(30851u, 4.5f);
        f.Change(40, a => a with { Rotation = MathF.PI * 0.5f, Cast = f.Spell(30854u, t, 0.5f) });
        f.Frame(t);
        t += 0.6;
        f.Change(40, a => a with { Cast = null });
        f.Frame(t);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(102, a => a with { Statuses = [] });
        f.Frame(t += 0.5, compare: true);
        f.Change(40, a => a with { Rotation = 0f, Cast = f.Spell(31211u, t, 0.5f) });
        f.Frame(t);
        t += 0.6;
        f.Change(40, a => a with { Cast = null });
        f.Frame(t);

        // PolyominoidSigma (with tether 207 swap) + DarkDome
        BossCast(30797u, 3f);
        BossCast(30824u, 4f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u)); // sq 0 = +
        f.Frame(t += 0.2, packet: new MechanicEventTether(30, 207u, 31), native: () => f.Region.Tether(30, 207u, 31)); // swap 0 <-> 15
        f.Frame(t += 0.2, compare: true);
        BossCast(30859u, 4f);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(30860u, t += 0.5, 4f, point: c) });
        f.Frame(t, compare: true);
        f.EffectAt(t += 3.0, 30823u, 1, 20, c);
        t += 1.1;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);

        // Agonies+Exo -> Synergy -> HemitheosDark -> Poly+Unholy -> DarkAshes+Choros
        BossCast(30797u, 3f); BossCast(30828u, 4f);
        f.Change(20, a => a with { Cast = f.Spell(30830u, t += 0.3, 7f, target: 102) });
        f.Frame(t);
        BossCast(30825u, 4f);
        f.Change(20, a => a with { Cast = null }); f.Frame(t += 0.2);
        f.EffectAt(t += 0.2, 30827u, 1, 40, c);
        BossCast(30855u, 6.3f); f.EffectAt(t += 0.5, 30856u, 1, 100, c);
        BossCast(30816u, 5f);
        BossCast(30797u, 3f); BossCast(30824u, 4f); BossCast(30865u, 4f);
        f.Change(20, a => a with { Cast = f.Spell(30866u, t += 0.5, 6f, target: 100) }); f.Frame(t);
        t += 6.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 30866u, 8, 100, c);
        t += 1.0; f.Change(1, a => a with { Cast = f.Spell(30861u, t, 4f) });
        f.Change(20, a => a with { Cast = f.Spell(30862u, t, 8f, target: 100) });
        f.Frame(t, compare: true);
        t += 4.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        BossCast(30849u, 4.5f);
        t += 0.6;
        f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 30862u, 1, 100, c);
        t += 2.5;
        f.Change(40, a => a with { Cast = f.Spell(31212u, t, 0.5f) }); f.Frame(t);
        t += 0.6; f.Change(40, a => a with { Cast = null }); f.Frame(t);

        // Cachexia 1: AetheronecrosisPredation + PteraIxou
        BossCast(30838u, 3f);
        f.Change(100, a => a with { Statuses = [new(3319u, 0, 1, f.Native.Now.AddSeconds(20)), new(3321u, 0, 1, f.Native.Now.AddSeconds(19))] });
        f.Change(104, a => a with { Statuses = [new(3320u, 0, 1, f.Native.Now.AddSeconds(20)), new(3321u, 0, 1, f.Native.Now.AddSeconds(9))] });
        f.Frame(t += 0.5, compare: true);
        for (var i = 0; i < 7; ++i)
            f.EffectAt(t += 1.0, 30839u, 1, 100, c);
        BossCast(30840u, 6f);
        for (var i = 0; i < 4; ++i)
            f.EffectAt(t += 1.0, 30842u, 1, 100, c);
        f.Frame(t += 0.2, compare: true);
        BossCast(30844u, 6f);
        f.Frame(t, compare: true);
        f.EffectAt(t += 0.5, 30845u, 8, 100, c);

        // Boss death cleanup
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P6S cleanup on boss death");
    }

    private static void P7SAgdistisFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P7SAgdistis);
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

        // Border initial check (should already be active from phase start)
        Check(f.Native.EwSavCount("Border") == 0, "P7S Border active from pull");
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x00020001u), native: () => f.Region.MapEffect(0, 0x00020001u));
        f.Frame(t += 0.2, compare: true);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x00800040u), native: () => f.Region.MapEffect(0, 0x00800040u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(6, 0x00020001u), native: () => f.Region.MapEffect(6, 0x00020001u));

        // SparkOfLife -> DispersedCondensedAero (Dispersed)
        BossCast(30777u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30773u, t, 7f) });
        f.Frame(t, compare: true);
        t += 7.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t, compare: true);
        f.EffectAt(t += 0.5, 30775u, 2, 100, c);

        // BladesOfAttis + ImmortalsObol
        BossCast(30766u, 3f);
        f.Change(20, a => a with { Position = new(90f, 0f, 85f), Rotation = 0f, Cast = f.Spell(30767u, t += 0.5, 7.5f) with { Rotation = 0f } });
        f.Frame(t, compare: true);
        BossCast(30732u, 5.5f);
        t += 0.5;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.1, 30767u, 1, 20, new(90f, 0f, 85f));
        f.Change(20, a => a with { Position = new(90f, 0f, 92f) });
        f.EffectAt(t += 2.0, 30768u, 1, 20, new(90f, 0f, 92f));

        // ForbiddenFruit1 (with PlayActionTimeline 0x11D1 + HemitheosHoly + BoughOfAttisBack)
        BossCast(30736u, 4f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30737u, t, 3f) });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3A2Eu, new(100f, 0f, 116.5f))); // bull fruit
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3A2Fu, new(85.71058f, 0f, 91.75f))); // bird fruit
        f.Frame(t, compare: true);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(30, 0x11D1), native: () => f.Region.PlayActionTimeline(30, 0x11D1));
        f.Frame(t += 0.1, packet: new MechanicEventPlayActionTimeline(31, 0x11D1), native: () => f.Region.PlayActionTimeline(31, 0x11D1));
        f.Frame(t += 0.1, compare: true);
        t += 2.7;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        BossCast(30778u, 3f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30758u, t, 6.2f) });
        f.Change(30, a => a with { Cast = f.Spell(30738u, t, 3f, point: new(100f, 0f, 116.5f)) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(100f, 0f, 116.5f)) with { Cast = f.Spell(30759u, t, 7f) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, c) with { Cast = f.Spell(30779u, t, 6f, target: 102) });
        f.Frame(t, compare: true);
        t += 6.1;
        f.Change(22, a => a with { Cast = null });
        f.Change(30, a => a with { Cast = null });
        f.Frame(t, compare: true);
        f.EffectAt(t += 0.1, 30738u, 1, 100, c);
        t += 0.2;
        f.Change(1, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.1, 30759u, 1, 100, c);

        // DispersedCondensedAero (Condensed) + SparkOfLife
        BossCast(30774u, 7f);
        f.EffectAt(t += 0.2, 30776u, 2, 100, c);
        BossCast(30777u, 5f);

        // InviolateBonds (WindsHoly 2 waves) + BoughOfAttisFront/Side
        BossCast(30746u, 4f);
        f.Change(100, a => a with { Statuses = [new(3308u, 0, 1, f.Native.Now.AddSeconds(8)), new(3398u, 0, 1, f.Native.Now.AddSeconds(16))] });
        f.Change(102, a => a with { Statuses = [new(3309u, 0, 1, f.Native.Now.AddSeconds(8)), new(3397u, 0, 1, f.Native.Now.AddSeconds(16))] });
        f.Frame(t += 0.2, compare: true);
        BossCast(30753u, 5.8f);
        f.EffectAt(t += 0.2, 30748u, 4, 100, c); // wave 1 -> wave 2
        f.EffectAt(t += 0.2, 30754u, 1, 100, c);
        f.Frame(t += 0.1, compare: true);
        BossCast(30755u, 4f);
        f.EffectAt(t += 0.2, 30757u, 1, 100, c);
        f.EffectAt(t += 0.2, 30748u, 4, 100, c); // wave 2 resolved

        // RootsOfAttis + CondensedAero + ForbiddenFruit2 (Knockback1 + HolySpread)
        BossCast(30734u, 3f);
        BossCast(30774u, 7f); f.EffectAt(t += 0.2, 30776u, 2, 100, c);
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        BossCast(31221u, 3f);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(31243u, t += 0.5, 6f, point: c) });
        f.Change(22, a => a with { Cast = f.Spell(30770u, t, 5f, target: 100) });
        f.Frame(t, compare: true);
        f.Change(20, a => a with { Cast = null }); f.Frame(t += 1.0);
        f.EffectAt(t += 0.1, 31243u, 8, 100, c);
        f.Change(22, a => a with { Cast = null }); f.Frame(t += 0.5);
        f.EffectAt(t += 0.2, 30741u, 1, 100, c);

        // RootsOfAttis + FF3 + Bough + Aero + FF4 (Bull + Minotaur tethers & center bait)
        BossCast(30734u, 3f);
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        BossCast(30778u, 3f); f.Change(22, a => a with { Cast = f.Spell(30779u, t += 0.2, 6f, target: 100) }); f.Frame(t);
        f.Change(22, a => a with { Cast = null }); f.Frame(t += 0.5); f.EffectAt(t += 0.2, 30738u, 1, 100, c);
        BossCast(30753u, 5.8f); f.EffectAt(t += 0.2, 30754u, 1, 100, c);
        BossCast(30756u, 4f); f.EffectAt(t += 0.2, 30757u, 1, 100, c);
        BossCast(30773u, 7f); f.EffectAt(t += 0.2, 30775u, 2, 100, c);

        // FF4
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(30, 0x11D1), native: () => f.Region.PlayActionTimeline(30, 0x11D1));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x3AD9u, new(85.71058f, 0f, 91.75f))); // bull tether source
        f.Actors.Add(Cll1Fixture.Actor(41, 0x3A33u, new(114.28942f, 0f, 91.75f))); // minotaur
        f.Frame(t += 0.2, packet: new MechanicEventTether(40, 6u, 100), native: () => f.Region.Tether(40, 6u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventTether(41, 57u, 102), native: () => f.Region.Tether(41, 57u, 102));
        f.Frame(t += 0.1, compare: true);
        t += 0.5;
        f.Change(41, a => a with { Cast = f.Spell(30745u, t, 3f) with { Rotation = 0f } });
        f.Frame(t, compare: true);
        t += 3.1;
        f.Change(41, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.1, 30745u, 1, 102, c);

        // BladesOfAttis + Multicast (Knockback2 + Holy) -> Aero (deactivates BladesOfAttis) -> FF5 (Towers)
        BossCast(30766u, 3f);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(30767u, t += 0.2, 7.5f) with { Rotation = MathF.PI * 0.5f } });
        BossCast(31221u, 3f);
        f.Change(21, a => a with { Position = c, Cast = f.Spell(30772u, t += 0.2, 6f, point: c) });
        f.Change(22, a => a with { Cast = f.Spell(30779u, t, 6f, target: 100) });
        f.Frame(t, compare: true);
        f.Change(21, a => a with { Cast = null }); f.Frame(t += 0.2); f.EffectAt(t += 0.1, 30772u, 8, 100, c);
        f.Change(22, a => a with { Cast = null }); f.Frame(t += 0.5);
        f.Change(20, a => a with { Cast = null });
        BossCast(30773u, 7f); f.EffectAt(t += 0.2, 30775u, 2, 100, c);

        // FF5
        f.Actors.Add(Cll1Fixture.Actor(50, 0x1EB793u, new(85.71058f, 0f, 91.75f))); // Tower
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventTether(40, 6u, 100), native: () => f.Region.Tether(40, 6u, 100));
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 30764u, 1, 102, c);

        // SparkOfLife -> ImmortalsObol (0x08000004 restore large arena) -> FF6 -> FF7 -> Harvests 8/9/10
        BossCast(30777u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x02000100u), native: () => f.Region.MapEffect(0, 0x02000100u));
        f.Frame(t += 0.1, compare: true);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x08000004u), native: () => f.Region.MapEffect(0, 0x08000004u));
        BossCast(30732u, 5.5f);

        // FF6 (InviolatePurgation 4 waves + Tornado + GlareMine)
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        BossCast(30750u, 4f);
        f.Change(100, a => a with { Statuses = [new(3310u, 0, 1, f.Native.Now.AddSeconds(8)), new(3394u, 0, 1, f.Native.Now.AddSeconds(16))] });
        f.Frame(t += 0.2);
        f.Change(1, a => a with { Cast = f.Spell(30946u, t += 0.2, 26f) }); f.Frame(t);
        f.EffectAt(t += 0.5, 30748u, 4, 100, c);
        f.EffectAt(t += 0.5, 30738u, 1, 100, c);
        f.EffectAt(t += 0.5, 30748u, 4, 100, c);
        t += 1.0; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        BossCast(30946u, 26f);
        for (var i = 0; i < 4; ++i)
            f.EffectAt(t += 0.3, 30752u, 1, 100, c);

        // FF7 + RootsOfAttis + Glare
        BossCast(30736u, 4f); BossCast(30737u, 3f);
        BossCast(30734u, 3f); BossCast(30760u, 5f);
        f.EffectAt(t += 0.5, 30741u, 1, 100, c);

        // FaminesHarvest (FF8)
        BossCast(31311u, 4f); BossCast(30737u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(31, 0x11D1), native: () => f.Region.PlayActionTimeline(31, 0x11D1));
        f.Frame(t += 0.1, packet: new MechanicEventTether(41, 17u, 100), native: () => f.Region.Tether(41, 17u, 100));
        f.Frame(t += 0.1, compare: true);
        t += 0.5; f.Change(41, a => a with { Cast = f.Spell(30745u, t, 3f) }); f.Frame(t);
        t += 3.1; f.Change(41, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 30741u, 1, 100, c);

        // DeathsHarvest (FF9)
        BossCast(31312u, 4f); BossCast(30737u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(31, 0x11D1), native: () => f.Region.PlayActionTimeline(31, 0x11D1));
        f.Frame(t += 0.1, packet: new MechanicEventTether(40, 6u, 100), native: () => f.Region.Tether(40, 6u, 100));
        f.EffectAt(t += 0.2, 30741u, 1, 100, c);

        // WarsHarvest (FF10 - background tether draws only + platform masks)
        BossCast(31313u, 4f); BossCast(30737u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(30, 0x11D1), native: () => f.Region.PlayActionTimeline(30, 0x11D1));
        f.Frame(t += 0.1, packet: new MechanicEventTether(40, 6u, 100), native: () => f.Region.Tether(40, 6u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventTether(41, 1u, 102), native: () => f.Region.Tether(41, 1u, 102));
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 30742u, 1, 100, c);

        // Boss death cleanup
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P7S cleanup on boss death");
    }
}
