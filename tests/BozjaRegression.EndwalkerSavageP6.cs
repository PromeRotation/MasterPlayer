using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP6(Action<string, Action> run)
    {
        run("EndwalkerSavageP6 Lumina CFC BNpcName Action CastTime and P12S1/P12S2 Arena Bounds parity", EndwalkerSavageP6Client);
        run("EndwalkerSavageP6 P12S1 Athena full mechanics Glaukopis Trinity WhiteFlame Engravement1/2/3 Superchain1/2A/2B Dialogos Palladion Parthenos parity", P12S1AthenaFullTest);
        run("EndwalkerSavageP6 P12S2 Pallas Athena full mechanics PalladianGrasp CrushHelm Gaiaochos MissingLink Geocentrism UltimaBlow Classical1/2 Caloric1/2 Ekpyrosis Pangenesis FactorIn parity", P12S2PallasAthenaFullTest);
    }

    private static void EndwalkerSavageP6Client()
    {
        Initialize();

        var cfc943 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(943);
        Check(cfc943.HasValue && cfc943.Value.TerritoryType.RowId == 1154, "Lumina CFC 943 -> T1154 (P12S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12377) is { } n12_1 && !string.IsNullOrEmpty(n12_1.Singular.ToString()), "Lumina BNpcName 12377 Athena");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12382) is { } n12_2 && !string.IsNullOrEmpty(n12_2.Singular.ToString()), "Lumina BNpcName 12382 Pallas Athena");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [33571u] = 26,
        };

        foreach (var def in new[] { EndwalkerSavageCatalog.P12S1Athena, EndwalkerSavageCatalog.P12S2PallasAthena })
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        Check(MathF.Abs(EndwalkerSavageCatalog.ExtraCastTime(33571u) - 2.6f) < 0.01f, "Catalog ExtraCastTime 33571 == 2.6");

        {
            using var fx1 = EwSav2Fixture(EndwalkerSavageCatalog.P12S1Athena);
            fx1.Frame(0);
            AssertGrid(fx1, "P12S1 square", 75f, 125f, 75f, 125f);
        }
        {
            using var fx2 = EwSav2Fixture(EndwalkerSavageCatalog.P12S2PallasAthena);
            fx2.Frame(0);
            AssertGrid(fx2, "P12S2 default rect", 75f, 125f, 75f, 115f);
            fx2.Native.P12S2SetArenaSmall();
            fx2.Source!.Arena.Bounds = new ArenaBoundsCircle(7f);
            fx2.Source.Arena.Center = new(100f, 90f);
            AssertGrid(fx2, "P12S2 small circle", 90f, 110f, 80f, 100f);
            fx2.Native.P12S2SetArenaDefault();
            fx2.Source.Arena.Bounds = new ArenaBoundsRect(20f, 15f);
            fx2.Source.Arena.Center = new(100f, 95f);
            AssertGrid(fx2, "P12S2 restored rect", 75f, 125f, 75f, 115f);
        }

        static void AssertGrid(CastrumFixture fx, string label, float minX, float maxX, float minZ, float maxZ)
        {
            for (var x = minX; x <= maxX; x += 2.3f)
                for (var z = minZ; z <= maxZ; z += 2.3f)
                    Check(fx.Source!.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{label} InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void P12S1AthenaFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P12S1Athena);
        f.Change(1, a => a with { TargetId = 100 });
        f.Change(100, a => a with { ClassJob = 19 }); // PLD Support
        f.Change(101, a => a with { ClassJob = 24 }); // WHM Support
        for (var i = 2; i < 8; ++i)
            f.Change((ulong)(100 + i), a => a with { ClassJob = (byte)(i < 4 ? 20 : 31) });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100, float rot = 0f, Vector3? pt = null)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, point: pt ?? c, target: target) with { Rotation = rot }, Rotation = rot });
            f.Frame(t, compare: true);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        void CastOnActor(ulong id, uint aid, float dur, Vector3 pt, float rot = 0f, ulong target = 100)
        {
            f.Change(id, a => a with { Position = pt, Rotation = rot, Cast = f.Spell(aid, t, dur, point: pt, target: target) with { Rotation = rot } });
            f.Frame(t, compare: true);
            t += dur + 0.1;
            f.Change(id, a => a with { Cast = null });
            f.Frame(t);
        }

        void StatusGain(ulong id, uint sid, double dur, ushort extra = 0)
        {
            f.Change(id, a => a with { Statuses = [.. a.Statuses, new(sid, extra, 1, f.Native.Now.AddSeconds(dur))] });
            f.Frame(t += 0.05);
        }

        void ActionTimeline(ulong id, ushort tid)
            => f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(id, tid), native: () => f.Region.PlayActionTimeline(id, tid));

        void Tether(ulong src, uint tid, ulong tgt, bool cancel = false)
        {
            if (cancel) f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(src), native: () => f.Region.Tether(src, 0, 0));
            else f.Frame(t += 0.05, packet: new MechanicEventTether(src, tid, tgt), native: () => f.Region.Tether(src, tid, tgt));
        }

        // Phase start: OnTheSoul
        BossCast(33540u, 5f);

        // TrinityOfSouls + WhiteFlame (Paradeigma)
        BossCast(33517u, 3f);
        f.Actors.Add(Cll1Fixture.Actor(401, 0x3F2Cu, new(85f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(402, 0x3F2Cu, new(115f, 0f, 100f)));
        f.Frame(t += 0.2);
        ActionTimeline(401, 0x1E46);
        ActionTimeline(402, 0x1E46);

        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33505u, t, 10f, point: c) with { Rotation = 0f }, Rotation = 0f });
        f.Frame(t += 0.5, compare: true);
        f.Frame(t += 0.5, packet: new MechanicEventIcon(421u, 1, 1), native: () => f.Region.Icon(1, 421u, 1));
        f.Frame(t += 2.0, packet: new MechanicEventIcon(424u, 1, 1), native: () => f.Region.Icon(1, 424u, 1));
        f.Frame(t += 2.0, packet: new MechanicEventIcon(431u, 1, 1), native: () => f.Region.Icon(1, 431u, 1));
        f.Frame(t += 0.2, compare: true);
        t += 5.5;
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(t, 33505u, 1, 100, c);
        f.EffectAt(t += 0.5, 33520u, 401, 100, c, targets: [100, 101]);
        f.EffectAt(t += 0.2, 33520u, 402, 102, c, targets: [102, 103]);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 1.2, 33508u, 1, 100, c);
        f.EffectAt(t += 2.6, 33509u, 1, 100, c);
        f.EffectAt(t += 0.5, 33520u, 403, 104, c, targets: [104, 105]);
        f.EffectAt(t += 0.2, 33520u, 404, 106, c, targets: [106, 107]);

        // EngravementOfSouls1: Paradeigma -> EngravementOfSouls -> Tethers + Spreads -> Towers -> RayOfLight
        BossCast(33517u, 3f);
        BossCast(33541u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(403, 0x3F2Cu, new(82f, 0f, 82f)) with { Rotation = 0.78f });
        f.Actors.Add(Cll1Fixture.Actor(404, 0x3F2Cu, new(118f, 0f, 82f)) with { Rotation = -0.78f });
        f.Actors.Add(Cll1Fixture.Actor(405, 0x3F2Cu, new(82f, 0f, 118f)) with { Rotation = 2.35f });
        f.Actors.Add(Cll1Fixture.Actor(406, 0x3F2Cu, new(118f, 0f, 118f)) with { Rotation = -2.35f });
        f.Frame(t += 0.2);

        Tether(403, 233u, 100);
        Tether(404, 251u, 101);
        Tether(405, 250u, 102);
        Tether(406, 234u, 103);
        StatusGain(104, 3579u, 10);
        StatusGain(105, 3580u, 10);
        StatusGain(100, 3576u, 10);
        StatusGain(101, 3577u, 10);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 1.0, 33521u, 403, 100, c);
        f.EffectAt(t += 0.1, 33522u, 404, 101, c);
        f.EffectAt(t += 0.1, 33521u, 405, 102, c);
        f.EffectAt(t += 0.1, 33522u, 406, 103, c);
        f.EffectAt(t += 0.5, 33548u, 401, 104, new(107f, 0f, 93f));
        f.EffectAt(t += 0.1, 33549u, 402, 105, new(93f, 0f, 107f));
        f.Frame(t += 0.2, compare: true);
        CastOnActor(401, 33550u, 2f, new(107f, 0f, 93f));
        f.EffectAt(t, 33550u, 401, 104, new(107f, 0f, 93f));
        f.EffectAt(t += 0.1, 33551u, 402, 105, new(93f, 0f, 107f));
        CastOnActor(402, 33518u, 5f, new(85f, 0f, 90f), 1.57f);
        f.EffectAt(t, 33518u, 402, 100, new(85f, 0f, 90f));

        // OnTheSoul + Glaukopis
        BossCast(33540u, 5f);
        BossCast(33532u, 5f, target: 100);
        f.EffectAt(t, 33532u, 1, 100, c);
        f.Change(1, a => a with { TargetId = 101 });
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 3.0, 33533u, 1, 101, c);
        f.Change(1, a => a with { TargetId = 100 });

        // SuperchainTheory1: 33498 -> 33541 -> 6 chains -> Engravement2Lines -> Engramevent2Spread -> Towers
        BossCast(33498u, 5f);
        BossCast(33541u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(410, 0x3F30u, new(100f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(411, 0x3F31u, new(100f, 0f, 97f)));
        f.Actors.Add(Cll1Fixture.Actor(412, 0x3F33u, new(100f, 0f, 98f)));
        f.Actors.Add(Cll1Fixture.Actor(413, 0x3F32u, new(100f, 0f, 107f)));
        f.Actors.Add(Cll1Fixture.Actor(414, 0x3F31u, new(100f, 0f, 107f)));
        f.Actors.Add(Cll1Fixture.Actor(415, 0x3F32u, new(100f, 0f, 110f)));
        f.Actors.Add(Cll1Fixture.Actor(416, 0x3F31u, new(100f, 0f, 115f)));
        f.Frame(t += 0.2);
        Tether(411, 228u, 410);
        Tether(412, 230u, 410);
        Tether(413, 229u, 410);
        Tether(414, 228u, 410);
        Tether(415, 229u, 410);
        Tether(416, 228u, 410);
        f.Frame(t += 0.2, compare: true);
        f.Change(411, a => a with { Position = new(100f, 0f, 92f) });
        f.Change(412, a => a with { Position = new(100f, 0f, 92f) });
        f.Frame(t += 0.2);
        f.EffectAt(t, 33499u, 411, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33501u, 412, 100, new(100f, 0f, 92f));
        StatusGain(102, 3581u, 15);
        StatusGain(103, 3582u, 15);
        StatusGain(104, 3578u, 15);
        f.Change(413, a => a with { Position = new(100f, 0f, 92f) });
        f.Change(414, a => a with { Position = new(100f, 0f, 92f) });
        f.Frame(t += 0.2);
        f.EffectAt(t, 33500u, 413, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33499u, 414, 100, new(100f, 0f, 92f));
        f.Frame(t += 0.2, compare: true); // Engravement2Lines active!
        f.EffectAt(t += 0.2, 33544u, 20, 102, c);
        f.Change(415, a => a with { Position = new(100f, 0f, 92f) });
        f.Change(416, a => a with { Position = new(100f, 0f, 92f) });
        f.Frame(t += 0.2);
        f.EffectAt(t, 33500u, 415, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.2, 33499u, 416, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.3, 33548u, 20, 100, new(107f, 0f, 93f));
        f.Frame(t += 0.2, compare: true); // EngrameventOfSouls2Spread + EngravementOfSoulsTowers predicted
        CastOnActor(401, 33550u, 2f, new(107f, 0f, 93f));
        f.EffectAt(t, 33542u, 20, 104, c);
        f.EffectAt(t += 0.2, 33550u, 401, 100, new(107f, 0f, 93f));

        // TrinityOfSouls 2 -> Dialogos -> OnTheSoul
        BossCast(33505u, 10f);
        f.EffectAt(t, 33505u, 1, 100, c);
        f.EffectAt(t += 2.6, 33508u, 1, 100, c);
        f.EffectAt(t += 2.6, 33509u, 1, 100, c);

        BossCast(33534u, 5f);
        f.Change(100, a => a with { Position = new(100f, 0f, 102f) });
        f.Change(101, a => a with { Position = new(100f, 0f, 118f) });
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.3, 33536u, 1, 101, c);
        f.EffectAt(t += 1.0, 33538u, 20, 100, c);

        BossCast(33540u, 5f);

        // EngravementOfSouls3: Paradeigma -> Engravement -> UnnaturalEnchainment + Shock -> Tethers -> Cross/Saltire + Spread -> WhiteFlame -> Towers -> OnTheSoul
        BossCast(33517u, 3f);
        BossCast(33541u, 4f);
        StatusGain(100, 3583u, 15);
        StatusGain(101, 3584u, 15);
        StatusGain(102, 3579u, 15);
        StatusGain(103, 3580u, 15);
        f.Actors.Add(Cll1Fixture.Actor(420, 0x3F65u, new(90f, 0f, 85f)));
        f.Frame(t += 0.2);
        Tether(420, 232u, 1);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33503u, t, 7f, point: c) });
        f.Frame(t, compare: true);
        f.Change(20, a => a with { Position = new(115f, 0f, 88f), Cast = f.Spell(33554u, t += 0.5, 4f, point: new(115f, 0f, 88f)) });
        f.Frame(t, compare: true);
        t += 4.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t, 33554u, 20, 100, new(115f, 0f, 88f));
        t += 2.5; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        Tether(403, 233u, 104);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.5, 33521u, 403, 104, c);
        f.Actors.Add(Cll1Fixture.Actor(407, 0x3F2Cu, new(85f, 0f, 100f)));
        f.Frame(t += 0.2);
        ActionTimeline(407, 0x1E46);
        CastOnActor(20, 33546u, 3f, c);
        f.EffectAt(t, 33546u, 20, 100, c);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.3, 33548u, 20, 102, new(108f, 0f, 105f));
        f.EffectAt(t += 0.5, 33520u, 407, 100, c, targets: [100]);
        CastOnActor(407, 33550u, 2f, new(108f, 0f, 105f));
        f.EffectAt(t, 33550u, 407, 100, new(108f, 0f, 105f));
        BossCast(33540u, 5f);

        // Glaukopis -> UltimaBlade -> Disappear -> Palladion -> DestroyPlatforms -> Reappear -> TheosUltima
        BossCast(33532u, 5f, target: 100);
        f.EffectAt(t, 33532u, 1, 100, c);
        f.EffectAt(t += 3.2, 33533u, 1, 100, c);
        f.EffectAt(t += 1.0, 33524u, 20, 100, c);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t += 0.5);
        uint[] palIcons = [336u, 337u, 338u, 339u, 437u, 438u, 439u, 440u];
        for (var i = 0; i < 8; ++i)
        {
            var icon = palIcons[i];
            var pid = (ulong)(100 + i);
            f.Frame(t += 0.1, packet: new MechanicEventIcon(icon, pid, pid), native: () => f.Region.Icon(pid, icon, pid));
        }
        f.Actors.Add(Cll1Fixture.Actor(430, 0x3F2Cu, new(85f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(431, 0x3F2Cu, new(115f, 0f, 100f)));
        f.Frame(t += 0.2);
        ActionTimeline(430, 0x11D4);
        ActionTimeline(431, 0x11D3);
        ActionTimeline(430, 0x1E39);
        ActionTimeline(431, 0x1E39);
        BossCast(33525u, 8f);
        f.Actors.Add(Cll1Fixture.Actor(435, 0x1E8FEAu, new(102f, 0f, 100f)));
        for (var j = 0; j < 8; ++j)
        {
            f.EffectAt(t += 0.5, 33526u, 1, (ulong)(100 + j), new(102f, 0f, 100f));
            if (j == 0) f.EffectAt(t += 0.2, 33519u, 430, 100, c);
            if (j == 1) f.EffectAt(t += 0.2, 33531u, 431, 100, c);
            if (j < 2) f.Frame(t += 0.2, compare: true);
        }
        f.EffectAt(t += 1.0, 33529u, 20, 100, c);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(t += 0.5);
        BossCast(33530u, 7f);

        // SuperchainTheory2A -> Trinity + 7 chains -> Dialogos -> OnTheSoul
        BossCast(34554u, 5f);
        f.Actors.Add(Cll1Fixture.Actor(440, 0x3F30u, new(100f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(441, 0x3F31u, new(100f, 0f, 98f)));
        f.Frame(t += 0.2);
        Tether(441, 228u, 440);
        BossCast(33505u, 10f);
        f.EffectAt(t, 33505u, 1, 100, c);
        f.EffectAt(t += 2.6, 33508u, 1, 100, c);
        f.EffectAt(t += 2.6, 33509u, 1, 100, c);
        f.Change(441, a => a with { Position = new(100f, 0f, 92f) });
        for (var k = 0; k < 7; ++k) f.EffectAt(t += 0.1, 33499u, 441, 100, new(100f, 0f, 92f));

        BossCast(33534u, 5f);
        f.EffectAt(t += 0.3, 33536u, 1, 101, c);
        f.EffectAt(t += 1.0, 33538u, 20, 100, c);
        BossCast(33540u, 5f);

        // SuperchainTheory2B -> Paradeigma -> Parthenos + 7 chains -> RayOfLight -> UnnaturalEnchainment -> OnTheSoul -> End
        BossCast(34555u, 5f);
        f.Actors.Add(Cll1Fixture.Actor(450, 0x3F30u, new(100f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(451, 0x3F31u, new(100f, 0f, 98f)));
        f.Frame(t += 0.2);
        Tether(451, 228u, 450);
        BossCast(33517u, 3f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33539u, t, 5f, point: c) });
        f.Frame(t, compare: true);
        f.Change(451, a => a with { Position = new(100f, 0f, 92f) });
        f.EffectAt(t += 0.5, 33499u, 451, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33499u, 451, 100, new(100f, 0f, 92f));
        t += 4.5; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33499u, 451, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33499u, 451, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.5, 33518u, 20, 100, c);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33503u, t, 7f, point: c) });
        f.Frame(t);
        f.EffectAt(t += 0.5, 33499u, 451, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33499u, 451, 100, new(100f, 0f, 92f));
        f.EffectAt(t += 0.1, 33499u, 451, 100, new(100f, 0f, 92f));
        t += 6.4; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.5, 33504u, 20, 100, c);
        BossCast(33540u, 5f);
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Frame(t += 1.0);
        Check(f.Native.Completed, "P12S1Athena completed at HP=1 !Targetable");
    }

    private static void P12S2PallasAthenaFullTest()
    {
        var c = new Vector3(100f, 0f, 95f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P12S2PallasAthena);
        f.Change(1, a => a with { Position = new(100f, 0f, 80f), TargetId = 100 });
        f.Change(100, a => a with { ClassJob = 19 });
        f.Change(101, a => a with { ClassJob = 24 });
        for (var i = 2; i < 8; ++i)
            f.Change((ulong)(100 + i), a => a with { ClassJob = (byte)(i < 4 ? 20 : 31) });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, point: c, target: target) });
            f.Frame(t, compare: true);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        void StatusGain(ulong id, uint sid, double dur, ushort extra = 0)
        {
            f.Change(id, a => a with { Statuses = [.. a.Statuses, new(sid, extra, 1, f.Native.Now.AddSeconds(dur))] });
            f.Frame(t += 0.05);
        }

        void Tether(ulong src, uint tid, ulong tgt, bool cancel = false)
        {
            if (cancel) f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(src), native: () => f.Region.Tether(src, 0, 0));
            else f.Frame(t += 0.05, packet: new MechanicEventTether(src, tid, tgt), native: () => f.Region.Tether(src, tid, tgt));
        }

        // Ultima -> PalladianGrasp
        BossCast(34434u, 5f);
        BossCast(33562u, 5f, target: 100);
        f.EffectAt(t, 33564u, 1, 100, c);
        f.Change(1, a => a with { TargetId = 101 });
        f.Frame(t += 0.3, compare: true);
        BossCast(33563u, 1f);
        f.EffectAt(t, 33565u, 1, 101, c);

        // Gaiaochos1 (Small arena 1) -> SummonDarkness -> MissingLink + UltimaRay -> DemiParhelion + Geocentrism + DivineExcoriation -> UltimaGaiaochos + GaiaochosEnd
        BossCast(33574u, 7f);
        f.Frame(t += 0.2);
        Check(f.Native.Arena == EndwalkerSavageCatalog.P12S2SmallArena, "P12S2 Arena switched to Small after Gaiaochos");
        BossCast(33583u, 3f);
        f.Actors.Add(Cll1Fixture.Actor(501, 0x3F36u, new(92f, 0f, 90f)));
        f.Actors.Add(Cll1Fixture.Actor(502, 0x3F36u, new(108f, 0f, 90f)));
        f.Frame(t += 0.2);
        Tether(100, 9u, 101);
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.5, 33584u, 501, 100, c);
        f.EffectAt(t += 0.2, 34182u, 20, 100, c);
        Tether(100, 9u, 101, cancel: true);

        BossCast(33575u, 3f);
        BossCast(33577u, 7f);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.2, 33576u, 20, 100, new(100f, 0f, 90f));
        f.Frame(t += 0.3, packet: new MechanicEventIcon(22u, 100, 100), native: () => f.Region.Icon(100, 22u, 100));
        for (var k = 0; k < 18; ++k) f.EffectAt(t += 0.05, 33580u, 20, 100, c);
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.5, 33582u, 20, 100, c);
        BossCast(34550u, 5f);
        f.Frame(t += 0.5, packet: new MechanicEventMapEffect(9, 0x02000001u), native: () => f.Region.MapEffect(9, 0x02000001u));
        f.Frame(t += 0.2);
        Check(f.Native.Arena == EndwalkerSavageCatalog.P12S2DefaultArena, "P12S2 Arena restored to Default after UltimaGaiaochos");

        // ClassicalConcepts1 -> PalladianRay -> Implode -> Ultima -> CrushHelm
        BossCast(33585u, 7f);
        ulong nextShapeId = 600;
        for (var col = 0; col < 4; ++col)
        {
            var x = 88f + col * 8f;
            f.Actors.Add(Cll1Fixture.Actor(nextShapeId++, 0x3F38u, new(x, 0f, 92f)));
            f.Actors.Add(Cll1Fixture.Actor(nextShapeId++, 0x3F37u, new(x, 0f, 84f)));
            f.Actors.Add(Cll1Fixture.Actor(nextShapeId++, 0x3F39u, new(x, 0f, 100f)));
        }
        f.Frame(t += 0.2);
        StatusGain(100, 3560u, 15);
        StatusGain(101, 3561u, 15);
        f.Frame(t += 0.1, packet: new MechanicEventIcon(370u, 100, 100), native: () => f.Region.Icon(100, 370u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(370u, 101, 101), native: () => f.Region.Icon(101, 370u, 101));
        Tether(100, 129u, 101);
        Tether(601, 1u, 100);
        f.Frame(t += 0.2, compare: true);
        Tether(601, 1u, 100, cancel: true);
        f.Change(600, a => a with { Cast = f.Spell(33587u, t += 0.1, 3f, point: new(88f, 0f, 92f)) });
        BossCast(33571u, 4.6f);
        f.EffectAt(t, 33587u, 600, 100, new(88f, 0f, 92f));
        f.Change(600, a => a with { Cast = null });
        f.EffectAt(t += 0.2, 33572u, 20, 100, new(92f, 0f, 92f));
        f.Frame(t += 0.2, compare: true);
        for (var k = 0; k < 5; ++k) f.EffectAt(t += 0.2, 33573u, 20, 100, new(92f, 0f, 92f));

        BossCast(34434u, 5f);
        BossCast(33559u, 5f);
        for (var k = 0; k < 4; ++k) f.EffectAt(t += 0.25, 33560u, 20, 100, c);
        f.EffectAt(t += 1.0, 33561u, 20, 100, c);

        // CaloricTheory1 (Part1 -> Part2 -> Part3)
        f.Frame(t += 0.2, packet: new MechanicEventIcon(303u, 100, 100), native: () => f.Region.Icon(100, 303u, 100));
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33592u, t, 8f, point: c) });
        f.Change(20, a => a with { Cast = f.Spell(33597u, t, 8f, point: c, target: 100) });
        f.Frame(t += 0.2, compare: true);
        t += 8.0;
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        StatusGain(102, 3590u, 8);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 1.0, 33594u, 20, 102, c);
        StatusGain(103, 3590u, 8);
        StatusGain(104, 3591u, 8);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 1.0, 33594u, 20, 103, c);
        f.EffectAt(t += 0.1, 33595u, 20, 104, c);

        // Ekpyrosis
        BossCast(33566u, 4f);
        f.Change(20, a => a with { Position = new(86f, 0f, 86f), Cast = f.Spell(33567u, t += 0.2, 6f, point: new(86f, 0f, 86f)) with { Rotation = MathF.PI * 0.5f }, Rotation = MathF.PI * 0.5f });
        f.Frame(t += 0.2, compare: true);
        t += 6.2;
        f.Change(20, a => a with { Cast = null });
        f.EffectAt(t, 33567u, 20, 100, new(86f, 0f, 86f));
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(100f, 0f, 85f)));
        f.Change(21, a => a with { Position = new(100f, 0f, 85f), Cast = f.Spell(33569u, t += 0.2, 7f, point: new(100f, 0f, 85f)) });
        f.Frame(t += 0.2, compare: true);
        t += 7.0;
        f.Change(21, a => a with { Cast = null });
        f.EffectAt(t, 33569u, 21, 100, new(100f, 0f, 85f));
        f.EffectAt(t += 0.5, 33570u, 20, 100, c);
        BossCast(34434u, 5f);

        // Pangenesis -> FactorIn -> PalladianGrasp
        BossCast(33599u, 7f);
        StatusGain(100, 3593u, 15, extra: 2);
        StatusGain(101, 3576u, 15);
        StatusGain(102, 3577u, 15);
        BossCast(33602u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(701, 0x3F36u, new(92f, 0f, 91f)));
        f.Actors.Add(Cll1Fixture.Actor(702, 0x3F36u, new(108f, 0f, 91f)));
        f.Frame(t += 0.2);
        for (var round = 0; round < 5; ++round)
        {
            f.Change(701, a => a with { Cast = f.Spell(33603u, t += 0.1, 5f, point: new(92f, 0f, 91f)) });
            f.Change(702, a => a with { Cast = f.Spell(33604u, t, 5f, point: new(108f, 0f, 91f)) });
            if (round == 0) f.Frame(t += 0.2, compare: true);
            t += 5.2;
            f.Change(701, a => a with { Cast = null });
            f.Change(702, a => a with { Cast = null });
            f.EffectAt(t, 33603u, 701, 100, new(92f, 0f, 91f), targets: [100, 102]);
            f.EffectAt(t += 0.1, 33604u, 702, 101, new(108f, 0f, 91f), targets: [101, 103]);
        }
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33562u, t, 5f, point: c, target: 100) });
        f.Actors.Add(Cll1Fixture.Actor(710, 0x3F3Au, new(95f, 0f, 95f)));
        StatusGain(100, 3594u, 10);
        Tether(710, 84u, 104);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.5, 33607u, 710, 104, c);
        t += 4.5;
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(t, 33564u, 1, 100, c);
        BossCast(33563u, 1f);
        f.EffectAt(t, 33565u, 1, 101, c);

        // ClassicalConcepts2 -> PantaRhei -> PalladianRay
        BossCast(33585u, 7f);
        BossCast(33590u, 10f);
        Tether(601, 1u, 100);
        BossCast(33571u, 4.6f);
        Tether(601, 1u, 100, cancel: true);
        f.EffectAt(t += 0.2, 33572u, 20, 100, new(92f, 0f, 92f));
        for (var k = 0; k < 5; ++k) f.EffectAt(t += 0.2, 33573u, 20, 100, new(92f, 0f, 92f));

        // Ultima -> CrushHelm -> CaloricTheory2 -> Ekpyrosis -> Gaiaochos2 -> Ignorabimus
        BossCast(34434u, 5f);
        BossCast(33559u, 5f);
        for (var k = 0; k < 4; ++k) f.EffectAt(t += 0.25, 33560u, 20, 100, c);
        f.EffectAt(t += 1.0, 33561u, 20, 100, c);

        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33592u, t, 8f, point: c) });
        f.Change(20, a => a with { Position = c, Cast = f.Spell(34706u, t, 8f, point: c, target: 100) });
        f.Frame(t += 0.2, compare: true);
        t += 8.0;
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33566u, t, 4f, point: c) });
        StatusGain(100, 3592u, 6, extra: 2);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.5, 33595u, 20, 100, c);
        t += 3.5; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.5, 33567u, 20, 100, new(86f, 0f, 86f));
        f.EffectAt(t += 0.5, 33569u, 20, 100, c);
        f.EffectAt(t += 0.5, 33570u, 20, 100, c);
        BossCast(34434u, 5f);

        BossCast(33574u, 7f);
        BossCast(33583u, 3f);
        BossCast(33575u, 3f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33577u, t, 7f, point: c) });
        Tether(100, 9u, 101);
        t += 7.2; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33576u, 20, 100, c);
        f.EffectAt(t += 0.2, 33584u, 501, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventIcon(22u, 100, 100), native: () => f.Region.Icon(100, 22u, 100));
        for (var k = 0; k < 18; ++k) f.EffectAt(t += 0.05, 33580u, 20, 100, c);
        f.EffectAt(t += 0.5, 33582u, 20, 100, c);

        BossCast(33583u, 3f);
        Tether(501, 1u, 100);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(34550u, t, 5f, point: c) });
        f.EffectAt(t += 0.5, 33608u, 501, 100, c);
        t += 4.6; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        Tether(502, 1u, 101);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(34550u, t, 5f, point: c) });
        f.EffectAt(t += 0.5, 33608u, 502, 101, c);
        t += 4.6; f.Change(1, a => a with { Cast = null }); f.Frame(t);

        BossCast(33609u, 15f);
        f.Change(1, a => a with { Dead = true });
        f.Frame(t += 1.0);
        Check(f.Native.Completed, "P12S2PallasAthena completed");
    }
}
