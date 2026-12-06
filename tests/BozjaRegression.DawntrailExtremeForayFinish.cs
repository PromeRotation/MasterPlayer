using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailExtremeForayFinish(Action<string, Action> run)
    {
        run("DawntrailExtremeForayFinish Lumina client CFC BNpcName ExtraCastTime and Polygon bounds parity", DawntrailExtremeForayFinishClient);
        run("DawntrailExtremeForayFinish InconstantGardener Burst March Goal and ForcedMovements parity", CrescentFateVariantRegression.InconstantGardenerFullTest);
        run("DawntrailExtremeForayFinish Ex6GuardianArkveld 24 components towers chase weal exaflares parity", Ex6GuardianArkveldFullTest);
        run("DawntrailExtremeForayFinish Ex6GuardianArkveld cold activation and wipe reset", Ex6GuardianArkveldColdReset);
        run("DawntrailExtremeForayFinish FTMN4Index 6 phases 15 components dynamic arena orbs prophecy parity", FTMN4IndexFullTest);
        run("DawntrailExtremeForayFinish FTMN4Index cold activation early death and wipe reset", FTMN4IndexColdReset);
    }

    // ==================== Client Lumina + Bounds Grid Verification ====================
    private static void DawntrailExtremeForayFinishClient()
    {
        Initialize();

        var cfc1044 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1044);
        var cfc1093 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1093);
        Check(cfc1044.HasValue && cfc1044.Value.TerritoryType.RowId == 1306u, "Lumina CFC 1044 -> Territory 1306");
        Check(cfc1093.HasValue && cfc1093.Value.TerritoryType.RowId == 1346u, "Lumina CFC 1093 -> Territory 1346");

        Check(Service.LuminaRow<Lumina.Excel.Sheets.Fate>(2079) is { } f2079
            && f2079.Name.ToString() == "自怨自艾的歌手——伊阿姆柏", "Lumina Fate 2079 InconstantGardener");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14237) is { } bn14237
            && bn14237.Singular.ToString() == "护锁刃龙", "Lumina BNpcName 14237 Ex6GuardianArkveld");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14717) is { } bn14717
            && bn14717.Singular.ToString() == "目录", "Lumina BNpcName 14717 FTMN4Index");

        foreach (var aid in CrescentFateCatalog.Definitions.Single(d => d.Name == "InconstantGardener").Rules.SelectMany(r => r.Actions).Distinct())
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid) is { ExtraCastTime100ms: 0 },
                $"InconstantGardener Action {aid} ExtraCastTime100ms == 0");

        foreach (var aid in DawntrailExtremeCatalog.Ex6GuardianArkveld.Rules.SelectMany(r => r.Actions).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"Ex6GuardianArkveld Action {aid} exists");
            var expectedExtra = aid switch
            {
                43926u or 43952u => (sbyte)0,
                _ => (sbyte)0,
            };
            Check(row!.Value.ExtraCastTime100ms == expectedExtra,
                $"Ex6GuardianArkveld Action {aid} ExtraCastTime100ms == {expectedExtra}");
        }

        Dictionary<uint, sbyte> ftmn4Extra = new()
        {
            [48384u] = 20, [48386u] = 21, [48394u] = 10, [48401u] = 11,
        };
        foreach (var aid in ForkedNormalIndexCatalog.Definition.Rules.SelectMany(r => r.Actions).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"FTMN4Index Action {aid} exists");
            var exp = ftmn4Extra.GetValueOrDefault(aid, (sbyte)0);
            Check(row!.Value.ExtraCastTime100ms == exp,
                $"FTMN4Index Action {aid} ExtraCastTime100ms == {exp}");
        }

        // Exact arena polygon grid parity: Ex6 40-gon (radius 20.030838f)
        using (var ex6 = EwExFixture(DawntrailExtremeCatalog.Ex6GuardianArkveld))
        {
            ex6.Frame(0);
            Check(ex6.Source!.Arena.Bounds.Radius == ex6.Native.SampleRadius,
                $"Ex6 Arena Radius parity: src={ex6.Source.Arena.Bounds.Radius:R} nat={ex6.Native.SampleRadius:R}");
            for (var x = 78f; x <= 122f; x += 0.91f)
                for (var z = 78f; z <= 122f; z += 0.87f)
                    Check(ex6.Source.Arena.InBounds(new(x, z)) == ex6.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"Ex6 40-gon ArenaBounds mismatch at ({x:R},{z:R})");
        }

        // Exact arena polygon grid parity: FTMN4Index InitialBounds & FullBounds
        using (var idx = EwExFixture(ForkedNormalIndexCatalog.Definition))
        {
            idx.Frame(0);
            Check(MathF.Abs(idx.Source!.Arena.Bounds.Radius - idx.Native.SampleRadius) < 1e-4f,
                $"FTMN4 Initial Radius parity: src={idx.Source.Arena.Bounds.Radius:R} nat={idx.Native.SampleRadius:R}");
            for (var x = -30f; x <= 30f; x += 0.91f)
                for (var z = -658f; z <= -598f; z += 0.87f)
                    Check(idx.Source.Arena.InBounds(new(x, z)) == idx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"FTMN4 InitialBounds mismatch at ({x:R},{z:R})");

            // Switch to FullBounds via OmniElements (48394) finish
            idx.Change(1u, a => a with { Cast = idx.Spell(48394u, 4.0) });
            idx.Frame(0.2);
            idx.Change(1u, a => a with { Cast = null });
            idx.Frame(4.3);
            Check(MathF.Abs(idx.Source.Arena.Bounds.Radius - idx.Native.SampleRadius) < 1e-4f,
                $"FTMN4 Full Radius parity: src={idx.Source.Arena.Bounds.Radius:R} nat={idx.Native.SampleRadius:R}");
            for (var x = -30f; x <= 30f; x += 0.91f)
                for (var z = -658f; z <= -598f; z += 0.87f)
                    Check(idx.Source.Arena.InBounds(new(x, z)) == idx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"FTMN4 FullBounds mismatch at ({x:R},{z:R})");
        }
    }

    private static ReplayCast CastAt(CastrumFixture f, uint action, double at, float total,
        float rotation = 0f, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rotation };

    // ==================== Ex6GuardianArkveld ====================
    private static void Ex6GuardianArkveldColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex6GuardianArkveld, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex6 inactive pre-combat");
        f.Change(1u, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex6 active on combat");

        f.Change(1u, a => a with { Cast = CastAt(f, 43950u, 0.2, 5.0f) });
        f.Frame(0.4);

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex6 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1u);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x48E5u, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active, "Ex6 re-activates after wipe");
    }

    private static void Ex6GuardianArkveldFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex6GuardianArkveld);
        f.Change(100u, a => a with { ClassJob = 19, Position = new(96f, 0f, 100f) });
        f.Change(101u, a => a with { ClassJob = 21, Position = new(104f, 0f, 100f) });
        f.Change(102u, a => a with { ClassJob = 24, Position = new(100f, 0f, 108f) });
        f.Change(103u, a => a with { ClassJob = 28, Position = new(92f, 0f, 108f) });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, new(100f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, new(100f, 0f, 80f)));
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x48E7u, new(90f, 0f, 90f))); // CrackedCrystal1 Big (12f)
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x48E6u, new(110f, 0f, 110f))); // CrackedCrystal2 Small (6f)
        f.Frame(0.1);

        // 1. Roar (already active in P0 state 0) -> ForgedFury
        f.Change(1u, a => a with { Cast = CastAt(f, 43950u, 0.1, 5.0f) });
        f.Frame(0.2);
        f.Change(1u, a => a with { Cast = null });
        f.Frame(0.25); // Cast finish without Effect still retains RaidwideCasts
        DeactivateEwExSource(f, "Roar");

        ActivateEwExSource(f, "ForgedFury");
        f.Change(20u, a => a with { Cast = CastAt(f, 43935u, 0.25, 7.0f) });
        f.Change(21u, a => a with { Cast = CastAt(f, 44792u, 0.25, 7.8f) });
        f.Frame(0.4);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Frame(0.45);
        f.EffectAt(0.5, 43935u, 20u, 0u, f.Center);
        DeactivateEwExSource(f, "ForgedFury");

        // 2. WyvernsRadianceCleave + ChainbladeBlow
        ActivateEwExSource(f, "ChainbladeBlow");
        ActivateEwExSource(f, "WyvernsRadianceCleave");
        f.Change(20u, a => a with { Cast = CastAt(f, 43891u, 0.5, 7.2f, 0f, new(100f, 0f, 80f)) }); // FirstL1
        f.Change(21u, a => a with { Cast = CastAt(f, 43889u, 0.5, 6.2f, 0f, new(100f, 0f, 80f)) }); // ChainbladeBlowFirst1
        f.Frame(0.6);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Frame(0.7);
        f.Change(20u, a => a with { Cast = CastAt(f, 43898u, 0.7, 2.2f, 0f, new(86f, 0f, 80f)) }); // SecondR1 refine
        f.Frame(0.8);
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.9);
        DeactivateEwExSource(f, "WyvernsRadianceCleave");
        DeactivateEwExSource(f, "ChainbladeBlow");

        // 3. GuardianWyvernsSiegeflight + WhiteFlash + Dragonspark
        ActivateEwExSource(f, "GuardianWyvernsSiegeflight");
        ActivateEwExSource(f, "WhiteFlash");
        ActivateEwExSource(f, "Dragonspark");
        f.Change(20u, a => a with { Cast = CastAt(f, 43900u, 0.9, 6.5f, 0f, new(100f, 0f, 80f)) });
        f.Change(21u, a => a with { Cast = CastAt(f, 43905u, 0.9, 10.0f, 0f, new(90f, 0f, 80f)) }); // Sides1 -> offset OrthoL
        f.Change(22u, a => a with { Cast = CastAt(f, 43904u, 0.9, 10.1f, 0f, new(110f, 0f, 80f)) }); // Sides2 -> offset OrthoR
        f.Frame(1.0);
        // WhiteFlash & Dragonspark stacks
        f.Change(20u, a => a with { Cast = CastAt(f, 43906u, 1.0, 8.0f, target: 102u) });
        f.Change(21u, a => a with { Cast = CastAt(f, 43907u, 1.0, 8.0f, target: 103u) });
        f.Frame(1.1);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null });
        f.Frame(1.2);
        DeactivateEwExSource(f, "GuardianWyvernsSiegeflight");
        DeactivateEwExSource(f, "WhiteFlash");
        DeactivateEwExSource(f, "Dragonspark");

        // 4. Exaflare1 + Baited Circle
        ActivateEwExSource(f, "WyvernsRadianceExaflare1");
        ActivateEwExSource(f, "WyvernsRadianceGuardianResonanceCircle");
        f.Change(20u, a => a with { Position = new(100f, 0f, 85f), Rotation = 0f, Cast = CastAt(f, 43940u, 1.2, 2.5f, 0f, new(100f, 0f, 85f)) });
        f.Change(21u, a => a with { Cast = CastAt(f, 43942u, 1.2, 5.0f, point: new(95f, 0f, 95f)) });
        f.Frame(1.3);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Frame(1.4);
        DeactivateEwExSource(f, "WyvernsRadianceExaflare1");
        DeactivateEwExSource(f, "WyvernsRadianceGuardianResonanceCircle");

        // 5. WyvernsRadianceExaflare2 (deg == 44 table + promotion)
        ActivateEwExSource(f, "WyvernsRadianceExaflare2");
        f.Change(20u, a => a with { Cast = CastAt(f, 43944u, 1.4, 3.5f, 44.9f * MathF.PI / 180f, new(100f, 0f, 100f)) });
        f.Frame(1.5);
        f.Change(20u, a => a with { Cast = null });
        f.Frame(1.6);
        DeactivateEwExSource(f, "WyvernsRadianceExaflare2");

        // 6. WyvernsRadianceRush + WyvernsRadianceConcentric + WildEnergy + WyvernsOuroblade
        ActivateEwExSource(f, "WyvernsRadianceRush");
        ActivateEwExSource(f, "WyvernsRadianceConcentric");
        f.Change(20u, a => a with { Position = new(82f, 0f, 100f), Cast = CastAt(f, 43908u, 1.6, 2.5f, point: new(118f, 0f, 100f)) });
        f.Change(21u, a => a with { Position = new(118f, 0f, 100f), Cast = CastAt(f, 43908u, 1.6, 2.5f, point: new(100f, 0f, 82f)) });
        f.Change(22u, a => a with { Cast = CastAt(f, 43911u, 1.6, 7.5f, point: f.Center) });
        f.Frame(1.7);
        f.EffectAt(1.8, 43909u, 1u, 0u, new(118f, 0f, 100f));
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null }); // Concentric1 finishes -> step 1 (Donut 8-14)
        f.Frame(1.9);
        DeactivateEwExSource(f, "WyvernsRadianceRush");
        DeactivateEwExSource(f, "WyvernsRadianceConcentric");

        ActivateEwExSource(f, "WildEnergy");
        ActivateEwExSource(f, "WyvernsOuroblade");
        f.Change(20u, a => a with { Cast = CastAt(f, 43932u, 1.9, 8.0f, target: 100u) });
        f.Change(21u, a => a with { Cast = CastAt(f, 43916u, 1.9, 7.0f, 0f, f.Center) });
        f.Frame(2.0);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        DeactivateEwExSource(f, "WildEnergy");
        DeactivateEwExSource(f, "WyvernsOuroblade");

        // 7. GuardianResonanceTowers (43921/43920 + 43923 bait toggle + 4.5f margin)
        ActivateEwExSource(f, "GuardianResonanceTowers");
        ActivateEwExSource(f, "WyvernsRadianceGuardianResonanceCircle");
        for (var t = 0; t < 2; ++t)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + t), 0x233Cu, new(90f + t * 20f, 0f, 100f))
                with { Cast = CastAt(f, 43921u, 2.0, 11.0f, point: new(90f + t * 20f, 0f, 100f)) }); // Tank 4f
        for (var t = 0; t < 4; ++t)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(42 + t), 0x233Cu, new(100f, 0f, 88f + t * 8f))
                with { Cast = CastAt(f, 43920u, 2.0, 11.0f, point: new(100f, 0f, 88f + t * 8f)) }); // Regular 2f
        f.Frame(2.1);
        f.Change(22u, a => a with { Cast = CastAt(f, 43923u, 2.1, 3.0f, point: new(95f, 0f, 100f)) }); // aoesStarted -> all forbidden
        f.Frame(2.2);
        // Jump ahead < 4s remaining so next 43923 restores tower masks
        f.Change(22u, a => a with { Cast = CastAt(f, 43923u, 9.9, 3.0f, point: new(97f, 0f, 100f)) });
        f.Frame(10.0);
        f.Change(22u, a => a with { Cast = null });
        for (var t = 0; t < 6; ++t)
            f.Change((ulong)(40 + t), a => a with { Cast = null });
        f.Frame(13.5);
        DeactivateEwExSource(f, "GuardianResonanceTowers");
        DeactivateEwExSource(f, "WyvernsRadianceGuardianResonanceCircle");

        // 8. WyvernsVengeance + WyvernsRadianceCrackedCrystal + ChainbladeCharge
        ActivateEwExSource(f, "WyvernsVengeance");
        ActivateEwExSource(f, "WyvernsRadianceCrackedCrystal");
        ActivateEwExSource(f, "ChainbladeCharge");
        f.Change(20u, a => a with { Position = new(90f, 0f, 90f), Cast = CastAt(f, 43926u, 13.5, 5.0f, 0f, new(90f, 0f, 90f)) });
        DtExIcon(f, 13.7, 100u, 102u, 102u);
        f.Frame(13.8);
        f.EffectAt(13.9, 43926u, 20u, 0u, new(90f, 0f, 90f));
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(14.0, 44812u, 21u, 102u, new(100f, 0f, 108f));
        DeactivateEwExSource(f, "WyvernsVengeance");
        DeactivateEwExSource(f, "WyvernsRadianceCrackedCrystal");
        DeactivateEwExSource(f, "ChainbladeCharge");

        // 9. ClamorousChaseBait (Icons 404..411 + 43958 CCW + Safe Circle(2f) Outline + Spot SDF) + ClamorousChaseAOE
        ActivateEwExSource(f, "ClamorousChaseBait");
        ActivateEwExSource(f, "ClamorousChaseAOE");
        f.Change(1u, a => a with { Cast = CastAt(f, 43958u, 14.0, 8.0f) });
        for (uint slot = 0; slot < 8; ++slot)
            DtExIcon(f, 14.2, 404u + slot, 1u, 100u + slot);
        f.Frame(14.3);
        f.Change(1u, a => a with { Cast = null });
        f.EffectAt(14.5, 43959u, 1u, 100u, new(80f, 0f, 100f)); // Jump 1 -> CCW -90 deg cleave
        f.Change(20u, a => a with { Cast = CastAt(f, 43960u, 14.5, 1.0f, -MathF.PI * 0.5f, new(80f, 0f, 100f)) });
        f.Frame(14.6);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "ClamorousChaseBait");
        DeactivateEwExSource(f, "ClamorousChaseAOE");

        // 10. WyvernsWeal + WyvernsWealAOE
        ActivateEwExSource(f, "WyvernsWeal");
        ActivateEwExSource(f, "WyvernsWealAOE");
        DtExIcon(f, 14.8, 470u, 100u, 100u);
        f.Change(20u, a => a with { Cast = CastAt(f, 43937u, 14.8, 2.0f, 0f, f.Center) });
        f.Frame(14.9);
        f.Change(20u, a => a with { Cast = null });
        f.Change(1u, a => a with { ModelState = 0, AnimationState1 = 0, AnimationState2 = 1 });
        f.Frame(15.1);
        Check(f.Native.DtEx6WealFinishedLasers == 1, "Ex6 WyvernsWeal laser finished count == 1");
        DeactivateEwExSource(f, "WyvernsWeal");
        DeactivateEwExSource(f, "WyvernsWealAOE");
    }

    // ==================== FTMN4Index ====================
    private static void FTMN4IndexColdReset()
    {
        using var f = EwExFixture(ForkedNormalIndexCatalog.Definition, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "FTMN4 inactive pre-combat");
        f.Change(1u, a => a with { InCombat = true, Targetable = true, Cast = CastAt(f, 48415u, 0.1, 4.7f) });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Source.StateMachine.ActivePhaseIndex == 0, "FTMN4 entered p0");

        // Flare finishes -> p1
        f.Change(1u, a => a with { Cast = null });
        f.Frame(5.0);
        Check(f.Source.StateMachine.ActivePhaseIndex == 1 && f.Native.HasForkedNormalIndexDrawing, "FTMN4 transitioned p0 -> p1");

        // Wipe reset and re-pull with new actor ID 2u
        f.Frame(5.2, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "FTMN4 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1u);
        f.Frame(5.4, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x4B5Fu, f.Center) with { InCombat = true, Targetable = true, Cast = CastAt(f, 48415u, 5.5, 4.7f) });
        f.Frame(5.6);
        Check(f.Native.Active && f.Source?.StateMachine.ActiveState != null, "FTMN4 re-activates after wipe");

        // Early boss death in intermediate p1 cleanly closes both Source StateMachine and Native encounter
        f.Change(2u, a => a with { Cast = null });
        f.Frame(10.5);
        f.Change(2u, a => a with { Dead = true, Hp = 0 });
        f.Frame(10.7);
        Check(!f.Native.Active && f.Native.Completed && f.Source?.StateMachine.ActiveState == null, "FTMN4 early boss death closes encounter cleanly");
    }

    private static void FTMN4IndexFullTest()
    {
        using var f = EwExFixture(ForkedNormalIndexCatalog.Definition, combat: false);
        // Add FireSector (0x1EC008 rot=0), ThunderSector (0x1EC00A rot=60°), IceSector (0x1EC009 rot=120°)
        const float deg = MathF.PI / 180f;
        f.Actors.Add(Cll1Fixture.Actor(10u, 0x1EC008u, f.Center) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(11u, 0x1EC00Au, f.Center) with { Rotation = 60f * deg });
        f.Actors.Add(Cll1Fixture.Actor(12u, 0x1EC009u, f.Center) with { Rotation = 120f * deg });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x4B62u, ForkedNormalIndexCatalog.PhantomPositions[0])); // HolyLance N
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x4B72u, new(-13.423f, 0f, -635.75f))); // Index2 SW
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x4B63u, f.Center)); // ForetoldPhenomenon
        f.Change(100u, a => a with { Position = new(0f, 0f, -619f) }); // ~9y North inside Hex15 & outside Hex6 hole
        f.Frame(0);

        // Engage with Flare (48415) -> p0
        f.Change(1u, a => a with { InCombat = true, Targetable = true, Cast = CastAt(f, 48415u, 0.1, 4.7f) });
        f.Frame(0.2);

        // Finish Flare -> p1 (SealedImplements cycle)
        f.Change(1u, a => a with { Cast = null });
        f.Frame(0.4);

        // Primary starts SealedImplements (48384) -> p1 activates 12 ordinary components; Helper Away (48385 R15) & Near (48387 R11 + Center Goal w=2)
        f.Change(1u, a => a with { Cast = CastAt(f, 48384u, 0.4, 5.0f) });
        f.Change(20u, a => a with { Position = f.Center, Cast = CastAt(f, 48385u, 0.4, 7.0f, 0f, f.Center) });
        f.Frame(0.6);
        CheckIndexGoals(f, "p1 SealedImplementsAway only");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Change(1u, a => a with { Cast = CastAt(f, 48386u, 0.6, 5.0f) });
        f.Change(20u, a => a with { Position = new(0f, 0f, -607.5f), Cast = CastAt(f, 48387u, 0.6, 7.1f, 0f, new(0f, 0f, -607.5f)) });
        f.Frame(0.8);
        CheckIndexGoals(f, "p1 SealedImplementsNear R9.5 goal");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(1.0);

        // p1 -> p2 (OmniElements 48394)
        f.Change(1u, a => a with { Cast = CastAt(f, 48394u, 1.0, 4.0f) });
        f.Frame(1.2);
        // Finish 48394 -> Arena expands to FullBounds + ElementWaitGuide activates
        f.Change(1u, a => a with { Cast = null });
        f.Frame(5.5);
        CheckIndexGoals(f, "p2 ElementWaitGuide active after OmniElements finish");

        // ElementOrbs: spawn 3 orbs at staggered angles, wait >0.5s batch, untether Thunder orb (0x4B66), Fire Effect (48396)
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x4B65u, new(0f, 0f, -648f))); // BallOfFire
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x4B66u, new(15f, 0f, -628f))); // BallOfLevin
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x4B64u, new(-15f, 0f, -628f))); // SwirlingOrb
        f.Change(31u, a => a with { Tethers = [new(363, 31u)] });
        f.Frame(6.0);
        f.Frame(6.7); // >0.5s since last orb -> waves assigned
        f.Change(31u, a => a with { Tethers = [] }); // Untether calibrates Thunder orb to +0.63s
        f.Frame(6.9);
        f.EffectAt(7.2, 48396u, 20u, 0u, f.Center); // Fire orb resolves

        // ElementRings (0x1EC00B FireRing, 0x1EC00D ThunderRing spawned while p2 active)
        f.Actors.Add(Cll1Fixture.Actor(35u, 0x1EC00Bu, f.Center));
        f.Frame(7.4);
        f.Actors.Add(Cll1Fixture.Actor(36u, 0x1EC00Du, f.Center));
        f.Frame(11.4);

        // ElementaryChemistry (48401) + ElementaryChemistryRects (48905)
        f.Change(1u, a => a with { Cast = CastAt(f, 48401u, 11.4, 3.9f) });
        f.Change(20u, a => a with { Position = new(0f, 0f, -656f), Cast = CastAt(f, 48905u, 11.4, 6.0f, 0f, new(0f, 0f, -656f)) });
        f.Frame(11.6);
        CheckIndexGoals(f, "p2 ElementaryChemistry disables WaitGuide + draws ExtraShape");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(16.8);

        // PropulsiveProphecy (48403) starts FlyingDecreeGuide + FlyingDecreeKnockbacks (KeepOnPhaseChange!)
        f.Change(1u, a => a with { Cast = CastAt(f, 48403u, 16.8, 2.7f) });
        f.Frame(17.0);
        f.Change(1u, a => a with { Cast = null });
        f.Frame(19.8);

        // p2 -> p3 (SealedImplements 48384 starts!) -> verify KeepOnPhaseChange persists FlyingDecree* across phase switch
        f.Change(1u, a => a with { Cast = CastAt(f, 48384u, 19.8, 5.0f) });
        f.Frame(20.0);
        Check(f.Source!.StateMachine.ActivePhaseIndex == 3, "FTMN4 transitioned p2 -> p3");

        // HolyLanceShockwaves (48405/48406 deduplicated at same pos) finishes & deactivates FlyingDecree*
        f.Change(21u, a => a with { Cast = CastAt(f, 48405u, 20.0, 5.0f, point: ForkedNormalIndexCatalog.PhantomPositions[0]) });
        f.Change(20u, a => a with { Position = ForkedNormalIndexCatalog.PhantomPositions[0], Cast = CastAt(f, 48406u, 20.0, 5.0f, point: ForkedNormalIndexCatalog.PhantomPositions[0]) });
        f.Frame(20.2);
        f.Change(1u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(25.5);

        // SlashCombos (WindSlash 48391 6s) + AllConsumingFlames (Icon 466 + 48420)
        f.Change(20u, a => a with { Position = f.Center, Cast = CastAt(f, 48391u, 25.5, 6.0f, 0f, f.Center) });
        DtExIcon(f, 25.7, 466u, 100u, 100u);
        f.Frame(29.0); // <= 3s left -> SlashCombos transitions to Colors.Danger + Risky
        f.EffectAt(29.2, 48420u, 20u, 100u, new(0f, 0f, -619f));

        // ProphecyMeteors timing suppression test:
        // Preview settles at +9.4s (= 38.8s):
        // Case A: SealedImplementsAway (48385) finishes at 39.5s (delta 0.7s <= 1.5s margin) -> NOT suppressed!
        // Case B: SealedImplementsNear (48387) finishes at 41.2s (delta 2.4s > 1.5s margin) -> Center Goal SUPPRESSED (circle nav kept)!
        // Case C: SlashCombos (48391) finishes at 42.0s (delta 3.2s > 1.5s margin) -> Nav SUPPRESSED (visual kept)!
        f.Change(22u, a => a with { Tethers = [new(88, 23u)] });
        EwExStatus(f, 29.4, 23u, 2552u, (ushort)0x44Cu, 12f, true); // Donut 5-15 @ SW (preview +9.4 = 38.8)

        f.Actors.Add(Cll1Fixture.Actor(40u, 0x233Cu, f.Center) with { Cast = CastAt(f, 48385u, 29.4, 9.8f, point: f.Center) }); // Finish 39.5s (not suppressed)
        f.Frame(29.5);

        f.Change(40u, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(41u, 0x233Cu, new(0f, 0f, -607.5f)) with { Cast = CastAt(f, 48387u, 29.5, 11.4f, point: new(0f, 0f, -607.5f)) }); // Finish 41.2s (goal suppressed!)
        f.Change(20u, a => a with { Position = f.Center, Cast = CastAt(f, 48389u, 29.5, 12.2f, point: f.Center) }); // Finish 42.0s (slash nav suppressed!)
        f.Frame(29.6);
        CheckIndexGoals(f, "ProphecyMeteors suppresses Near Goal and SlashCombos Nav");

        // Cleansing (48414) 0.5s cast replaces preview
        f.Change(23u, a => a with { Position = new(-13.423f, 0f, -635.75f), Cast = CastAt(f, 48414u, 38.0, 0.5f, point: new(-13.423f, 0f, -635.75f)) });
        f.Frame(38.4);
        f.Change(23u, a => a with { Cast = null });
        f.Change(41u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(39.0);
    }

    private static void CheckIndexGoals(CastrumFixture f, string label)
    {
        var ai = new AIHints();
        var slot = f.Source!.Raid.FindSlot(100u);
        foreach (var comp in f.Source.Components)
            comp.AddAIHints(slot, f.Viewer, default, ai);
        var natGoals = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Goal).ToArray();
        Check(ai.GoalZones.Count == natGoals.Length,
            $"FTMN4 GoalZone count ({label}): src={ai.GoalZones.Count} nat={natGoals.Length}");
        if (natGoals.Length == 0)
            return;
        var resolved = natGoals.Select(z => (MasterPlayer.Spatial.Geometry.IGoalPriorityGeometry)z.Shape!.Resolve(f.Native.Center, 0f, null)).ToArray();
        for (var x = -28f; x <= 28f; x += 2.75f)
            for (var z = -656f; z <= -600f; z += 2.75f)
            {
                var wp = new WPos(x, z);
                var expectedScore = ai.GoalZones.Sum(g => g(wp));
                var actualScore = resolved.Sum(r => r.PriorityAt(new(x, 0f, z)));
                Check(MathF.Abs(expectedScore - actualScore) < 1e-4f,
                    $"FTMN4 Goal score mismatch ({label}) at ({x:R},{z:R}): src={expectedScore:R} nat={actualScore:R}");
            }
    }
}
