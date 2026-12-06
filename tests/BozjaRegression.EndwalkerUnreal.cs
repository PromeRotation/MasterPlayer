using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerUnreal(Action<string, Action> run)
    {
        run("EndwalkerUnreal Lumina client BNpcName RemovedUnreal CFC ExtraCastTime and ArenaBounds verification", EndwalkerUnrealClient);
        run("EndwalkerUnreal Un1Ultima phases mechanics garuda titan ifrit parity", Un1FullTest);
        run("EndwalkerUnreal Un1Ultima cold activation and wipe reset", Un1ColdReset);
        run("EndwalkerUnreal Un2Sephirot P1 P2 P3 cleave ein sof ratzon earthshaker mercy malkuth parity", Un2FullTest);
        run("EndwalkerUnreal Un2Sephirot cold activation phase transitions and wipe reset", Un2ColdReset);
        run("EndwalkerUnreal Un3Sophia 4 phases execute demiurges gaze ring of pain pairs tilt quasar parity", Un3FullTest);
        run("EndwalkerUnreal Un3Sophia cold activation phase transitions and wipe reset", Un3ColdReset);
        run("EndwalkerUnreal Un4Zurvan eidos platforms soar claws wave cannon tyrfing broken seal parity", Un4FullTest);
        run("EndwalkerUnreal Un4Zurvan cold activation phase transitions and multi-boss wipe reset", Un4ColdReset);
    }

    private static void UnEAnim(CastrumFixture f, double at, ulong actorId, uint state)
        => f.Frame(at, packet: new MechanicEventEObjAnimation(actorId, (ushort)(state >> 16), (ushort)(state & 0xFFFFu)),
            native: () => f.Region.EAnim(actorId, state));

    // ==================== Client Lumina Verification ====================
    private static void EndwalkerUnrealClient()
    {
        Initialize();
        var cfc825 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(825);
        var cfc875 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(875);
        var cfc926 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(926);
        var cfc951 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(951);
        Check(cfc825.HasValue && cfc825.Value.TerritoryType.RowId == 1208u, "Lumina RemovedUnreal CFC 825 recycled to Territory 1208");
        Check(cfc875.HasValue && cfc875.Value.TerritoryType.RowId == 0u, "Lumina RemovedUnreal CFC 875 has Territory 0");
        Check(cfc926.HasValue && cfc926.Value.TerritoryType.RowId == 0u, "Lumina RemovedUnreal CFC 926 has Territory 0");
        Check(cfc951.HasValue && cfc951.Value.TerritoryType.RowId == 0u, "Lumina RemovedUnreal CFC 951 has Territory 0");

        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(2137) is { } n1 && n1.Singular.ToString() == "究极神兵", "Lumina BNpcName 2137 Un1Ultima");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(4776) is { } n2 && n2.Singular.ToString() == "萨菲洛特", "Lumina BNpcName 4776 Un2Sephirot");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(5199) is { } n3 && n3.Singular.ToString() == "索菲娅", "Lumina BNpcName 5199 Un3Sophia");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(5567) is { } n4 && n4.Singular.ToString() == "祖尔宛", "Lumina BNpcName 5567 Un4Zurvan");

        foreach (var def in EndwalkerUnrealCatalog.Definitions)
        {
            Check(def.Territory == 0u, $"{def.Key} RemovedUnreal uses Territory 0");
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                Check(row!.Value.ExtraCastTime100ms == 0, $"{def.Key} Action {aid} ExtraCastTime100ms == 0");
            }
        }

        foreach (var def in EndwalkerUnrealCatalog.Definitions)
        {
            using var f = EwExFixture(def);
            f.Frame(0);
            for (var x = -22f; x <= 22f; x += 0.91f)
                for (var z = -22f; z <= 22f; z += 0.87f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} exact ArenaBounds at ({x:R},{z:R})");
        }
    }

    // ==================== Un1Ultima ====================
    private static void Un1ColdReset()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un1Ultima, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Un1 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Un1 active on combat");

        f.Change(1, a => a with { TargetId = 100UL, Hp = 50, MaxHp = 100 });
        f.Frame(0.4);
        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Un1 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x385Bu, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active, "Un1 reactivated after wipe");
    }

    private static void Un1FullTest()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un1Ultima);
        f.Change(1, a => a with { TargetId = 100UL, Hp = 90, MaxHp = 100, Rotation = 0f });
        f.Change(100, a => a with { Position = new(0f, 0f, 5f) });
        f.Change(101, a => a with { Position = new(0f, 0f, 6f) });
        f.Frame(0);

        // Tank stacks >= 4 + cleave + MagitekRay + Bit + Orbs
        EwExStatus(f, 0.5, 100UL, 369u, 4, 15, true);
        f.Change(1, a => a with { TargetId = 101UL, Hp = 70, Cast = f.Spell(28404u, 2.2) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x3861u, new(-5f, 0f, -5f)) with { Rotation = 0f, Cast = f.Spell(28421u, 2.5) }); // Bit
        f.Actors.Add(Cll1Fixture.Actor(22, 0x3860u, new(6f, 0f, 6f))); // Ultimaplasm
        f.Actors.Add(Cll1Fixture.Actor(23, 0x385Fu, new(-6f, 0f, 6f))); // Aetheroplasm
        f.Frame(1.0);
        f.EffectAt(1.2, 28423u, 20, 100UL, f.Center); // OrbFixate on viewer
        f.Change(1, a => a with { Cast = null, Hp = 45 });
        f.Actors.RemoveAll(a => a.Id == 23);
        f.Frame(1.5);
        f.EffectAt(1.7, 28407u, 22, 0, f.Center);
        f.Change(21, a => a with { Cast = null });
        f.Frame(2.0);

        // Garuda MistralSong + VulcanBurst + EOTS + Geocrush
        f.Actors.Add(Cll1Fixture.Actor(24, 0x385Eu, new(0f, 0f, -15f)) with { Rotation = 0f, Cast = f.Spell(28412u, 3.0) });
        f.Change(100, a => a with { Position = new(0f, 0f, -10f) });
        f.Frame(2.5);
        f.EffectAt(2.8, 28413u, 1, 0, f.Center);
        f.Change(24, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = f.Spell(28414u, 3.0, point: f.Center) }); // EOTS
        f.Actors.Add(Cll1Fixture.Actor(25, 0x385Du, f.Center) with { Cast = f.Spell(28415u, 4.0) }); // Geocrush hidden by EOTS
        f.Frame(3.2);
        f.Change(20, a => a with { Cast = null }); // EOTS ends -> Geocrush active
        f.Frame(3.5);
        f.Change(25, a => a with { Cast = null });
        f.Frame(3.8);

        // Titan / Ifrit
        f.Change(20, a => a with { Cast = f.Spell(28416u, 3.0, point: new(0f, 0f, -9f)) });
        f.Actors.Add(Cll1Fixture.Actor(26, 0x385Cu, new(-12f, 0f, 0f)) with { Rotation = MathF.PI / 2f, Cast = f.Spell(28420u, 3.0) });
        f.Change(1, a => a with { Hp = 10 });
        f.Frame(4.2);
        f.Change(20, a => a with { Cast = null });
        f.Change(26, a => a with { Cast = null });
        f.Frame(4.8);
    }

    // ==================== Un2Sephirot ====================
    private static void Un2ColdReset()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un2Sephirot, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Un2 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true, Targetable = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Source!.StateMachine.ActivePhaseIndex == 0, "Un2 Phase 0 active");

        f.Change(1, a => a with { Targetable = false });
        f.Frame(0.5);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1, "Un2 transitioned to Phase 1");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Un2 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x39DAu, f.Center) with { InCombat = true, Targetable = true });
        f.Frame(1.5);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Un2 reactivated after wipe");
    }

    private static void Un2FullTest()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un2Sephirot);
        f.Change(1, a => a with { Targetable = true, TargetId = 100UL });
        f.Change(100, a => a with { Position = new(0f, 0f, 6f) });
        f.Change(101, a => a with { Position = new(2f, 0f, 6f) });
        f.Frame(0);

        // P1 Cleave (target vs non-target), EinSof, FiendishRage, Ein + Ratzon
        ActivateEwExSource(f, "P1TripleTrial");
        f.Frame(0.2);
        f.Change(1, a => a with { TargetId = 101UL });
        f.Frame(0.4);
        DeactivateEwExSource(f, "P1TripleTrial");

        ActivateEwExSource(f, "EinSof");
        f.Actors.Add(Cll1Fixture.Actor(21, 0x1EA1A7u, new(5f, 0f, 5f)));
        UnEAnim(f, 0.6, 21UL, 0x00040008u);
        UnEAnim(f, 0.8, 21UL, 0x00010200u);
        DeactivateEwExSource(f, "EinSof");

        ActivateEwExSource(f, "P1FiendishRage");
        AfIcon(f, 1.0, 72u, 101UL);
        f.Change(1, a => a with { TargetId = 101UL });
        f.Frame(1.1);
        DeactivateEwExSource(f, "P1FiendishRage");

        ActivateEwExSource(f, "P1Ratzon");
        ActivateEwExSource(f, "P1Ein");
        AfIcon(f, 1.3, 70u, 100UL);
        AfIcon(f, 1.4, 71u, 102UL);
        f.Change(1, a => a with { Cast = f.Spell(30358u, 4.0) });
        f.Frame(1.6);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(1.8, 30360u, 20, 100UL, f.Center);
        DeactivateEwExSource(f, "P1Ein");
        DeactivateEwExSource(f, "P1Ratzon");

        // Phase 0 -> 1 -> 2
        f.Change(1, a => a with { Targetable = false });
        f.Frame(2.0);
        for (var i = 0; i < 2; ++i) f.EffectAt(2.1 + i * 0.02, 30391u, 20, 0, f.Center);
        for (var i = 0; i < 12; ++i) f.EffectAt(2.2 + i * 0.02, 30392u, 20, 0, f.Center);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source!.StateMachine.ActivePhaseIndex == 2, "Un2 entered Phase 2");

        // P3 BossP3 mechanics
        f.Actors.Add(Cll1Fixture.Actor(30, 0x39DBu, new(0f, 0f, -15f)) with { Targetable = true });
        f.Frame(2.6);

        // P3GevurahChesed + P3FiendishWail
        ActivateEwExSource(f, "P3GevurahChesed");
        ActivateEwExSource(f, "P3FiendishWail");
        EwExStatus(f, 2.8, 100UL, 1005u, 0, 20, true); // ForceAgainstMight
        f.Change(30, a => a with { Cast = f.Spell(30373u, 5.0) });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x39E0u, new(-5f, 0f, 0f)) with { Cast = f.Spell(30371u, 4.0) });
        f.Change(100, a => a with { Position = new(-6f, 0f, 0f) });
        f.Frame(3.0);
        f.Change(30, a => a with { Cast = null });
        f.Change(31, a => a with { Cast = null });
        f.Frame(3.2);
        DeactivateEwExSource(f, "P3FiendishWail");
        DeactivateEwExSource(f, "P3GevurahChesed");

        // P3Earthshaker + P3Daat + P3Yesod
        ActivateEwExSource(f, "P3Earthshaker");
        ActivateEwExSource(f, "P3Daat");
        AfIcon(f, 3.4, 40u, 101UL);
        f.Change(31, a => a with { Cast = f.Spell(30379u, 3.0, point: new(-6f, 0f, 0f)) });
        f.Change(100, a => a with { Position = new(2f, 0f, 6f) });
        f.Frame(3.6);
        f.EffectAt(3.8, 30378u, 31, 0, f.Center);
        f.EffectAt(3.9, 30378u, 31, 0, f.Center);
        f.Change(31, a => a with { Cast = null });
        DeactivateEwExSource(f, "P3Daat");
        DeactivateEwExSource(f, "P3Earthshaker");

        // P3PillarOfMercyAOE + Knockback + Malkuth + Surecast immunity
        ActivateEwExSource(f, "P3PillarOfMercyAOE");
        ActivateEwExSource(f, "P3PillarOfMercyKnockback");
        ActivateEwExSource(f, "P3Malkuth");
        f.Change(31, a => a with { Cast = f.Spell(30382u, 4.5, point: new(0f, 0f, -5f)) });
        f.Change(30, a => a with { Cast = f.Spell(30383u, 4.0, point: f.Center) });
        f.Frame(4.2);
        EwExStatus(f, 4.4, 100UL, 160u, 0, 6, true); // Surecast suppresses knockbacks
        f.Change(31, a => a with { Cast = null });
        f.Change(30, a => a with { Cast = null });
        DeactivateEwExSource(f, "P3Malkuth");
        DeactivateEwExSource(f, "P3PillarOfMercyKnockback");
        DeactivateEwExSource(f, "P3PillarOfMercyAOE");
    }

    // ==================== Un3Sophia ====================
    private static void Un3ColdReset()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un3Sophia, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Un3 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true, Targetable = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Un3 Phase 0 active");

        f.Change(1, a => a with { Targetable = false });
        f.Frame(0.5);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1, "Un3 entered Phase 1");

        f.Change(1, a => a with { Targetable = true, Cast = f.Spell(32170u, 3.0) });
        f.Frame(0.8);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source!.StateMachine.ActivePhaseIndex == 2, "Un3 entered Phase 2");

        f.Change(1, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(25, 0x3E15u, new(10f, 0f, 0f)));
        f.Frame(1.1);
        Check(f.Native.EndwalkerExtremePhase == 3 && f.Source!.StateMachine.ActivePhaseIndex == 3, "Un3 entered Phase 3");

        f.Frame(1.4, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Un3 deactivated on wipe");
    }

    private static void Un3FullTest()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un3Sophia);
        f.Change(1, a => a with { Targetable = true, TargetId = 101UL });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x3E16u, new(0f, 0f, -14f)) with { Rotation = 0f }); // Barbelo
        f.Actors.Add(Cll1Fixture.Actor(22, 0x3E19u, new(5f, 0f, 0f)) with { Targetable = true, Rotation = 0f }); // Demiurge1
        f.Actors.Add(Cll1Fixture.Actor(23, 0x1EA199u, new(8f, 0f, 8f)) with { EventState = 0 }); // RingOfPain voidzone
        f.Change(100, a => a with { TargetId = 22UL, Position = new(5f, 0f, 4f) });
        f.Frame(0);

        // Execute shapes + LightDew + Onrush + Gnosis
        ActivateEwExSource(f, "ThunderDonut");
        ActivateEwExSource(f, "LightDewShort");
        ActivateEwExSource(f, "Gnosis");
        f.Change(1, a => a with { Cast = f.Spell(32166u, 3.0) });
        f.Change(21, a => a with { Cast = f.Spell(32185u, 2.0) });
        f.Change(20, a => a with { Cast = f.Spell(32188u, 3.0, point: new(0f, 0f, -14f)) });
        f.Frame(0.3);
        f.Change(1, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        DeactivateEwExSource(f, "Gnosis");
        DeactivateEwExSource(f, "LightDewShort");
        DeactivateEwExSource(f, "ThunderDonut");

        // ArmsOfWisdom + Demiurges (DirectionalParry) + DivineSpark + RingOfPain
        ActivateEwExSource(f, "ArmsOfWisdom");
        ActivateEwExSource(f, "Demiurges");
        ActivateEwExSource(f, "DivineSpark");
        ActivateEwExSource(f, "RingOfPain");
        f.Change(1, a => a with { Cast = f.Spell(32190u, 0.8, 4f, target: 100UL) });
        f.Change(22, a => a with { Cast = f.Spell(32181u, 2.0) }); // VerticalKenoma Front|Back
        f.Change(20, a => a with { Cast = f.Spell(32176u, 4.0, point: new(0f, 0f, -10f)) }); // DivineSpark
        f.Change(21, a => a with { Cast = f.Spell(32180u, 3.0, point: new(-6f, 0f, 0f)) }); // RingOfPain
        f.Frame(0.8);
        EwExStatus(f, 1.0, 22UL, 680u, 0x3, 10, true); // Active Front|Back parry
        f.Change(22, a => a with { Cast = null });
        f.Change(21, a => a with { Cast = null });
        f.EffectAt(1.2, 32180u, 21, 0, new(-6f, 0f, 0f));
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(1.4);
        DeactivateEwExSource(f, "RingOfPain");
        DeactivateEwExSource(f, "DivineSpark");
        DeactivateEwExSource(f, "Demiurges");
        DeactivateEwExSource(f, "ArmsOfWisdom");

        // Pairs + ScalesOfWisdom + Quasar
        ActivateEwExSource(f, "Pairs");
        ActivateEwExSource(f, "ScalesOfWisdom");
        ActivateEwExSource(f, "Quasar");
        AfIcon(f, 1.6, 77u, 100UL);
        AfIcon(f, 1.7, 78u, 101UL);
        f.Change(101, a => a with { Position = new(5f, 0f, 5f) });
        f.EffectAt(1.8, 32156u, 1, 0, f.Center); // ScalesOfWisdom start (-90 deg, 28)
        f.Actors.Add(Cll1Fixture.Actor(26, 0x3E7Bu, new(-10f, 0f, 0f)) with { Cast = f.Spell(32163u, 7.2) }); // Heavy left (3)
        f.Actors.Add(Cll1Fixture.Actor(27, 0x3E7Bu, new(10f, 0f, 0f)) with { Cast = f.Spell(32162u, 7.2) }); // Light right (1)
        f.Frame(2.0); // WeightLeft=3 > WeightRight=1 -> -90 deg 37
        f.EffectAt(2.2, 32192u, 20, 0, f.Center); // QuasarTilt 1
        f.Frame(7.5); // Pairs expires after 5s
        DeactivateEwExSource(f, "Quasar");
        DeactivateEwExSource(f, "ScalesOfWisdom");
        DeactivateEwExSource(f, "Pairs");
    }

    // ==================== Un4Zurvan ====================
    private static void Un4ColdReset()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un4Zurvan, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Un4 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.EwExHas("P2Eidos") && f.Native.EndwalkerExtremePhase == 0, "Un4 P0 active with P2Eidos");

        f.EffectAt(0.5, 34138u, 1, 0, f.Center);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1 && f.Native.EwExHas("P2Eidos"),
            "Un4 transitioned P0->P1 preserving P2Eidos");

        f.EffectAt(0.8, 34144u, 1, 0, f.Center);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source!.StateMachine.ActivePhaseIndex == 2 && f.Native.EwExHas("P2Eidos"),
            "Un4 transitioned P1->P2 preserving P2Eidos");

        f.EffectAt(1.1, 34152u, 1, 0, f.Center);
        Check(f.Native.EndwalkerExtremePhase == 3 && f.Source!.StateMachine.ActivePhaseIndex == 3 && f.Native.EwExHas("P2Eidos"),
            "Un4 transitioned P2->P3 preserving P2Eidos");

        f.Frame(1.4, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Un4 deactivated on wipe");
    }

    private static void Un4FullTest()
    {
        using var f = EwExFixture(EndwalkerUnrealCatalog.Un4Zurvan);
        f.Change(1, a => a with { Targetable = true, TargetId = 100UL });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x1EA28Au, new(10f, 0f, 0f))); // PlatformE
        f.Actors.Add(Cll1Fixture.Actor(22, 0x3F67u, f.Center) with { Targetable = true, TargetId = 101UL }); // BossP2
        f.Actors.Add(Cll1Fixture.Actor(23, 0x3F68u, new(0f, 0f, -15f))); // SoarHelper
        f.Actors.Add(Cll1Fixture.Actor(24, 0x1EA2A5u, new(-8f, 0f, 0f)) with { EventState = 0 }); // IcyVoidzone
        f.Actors.Add(Cll1Fixture.Actor(25, 0x1EA2A7u, new(5f, 0f, 0f))); // FireTower
        f.Actors.Add(Cll1Fixture.Actor(26, 0x1EA2A8u, new(-5f, 0f, 0f))); // IceTower
        f.Change(100, a => a with { Position = new(0f, 0f, 6f) });
        f.Frame(0);

        // P1Platforms + P1MetalCutter + P1FlareStar
        ActivateEwExSource(f, "P1MetalCutter");
        ActivateEwExSource(f, "P1Platforms");
        ActivateEwExSource(f, "P1FlareStar");
        UnEAnim(f, 0.2, 21UL, 0x00040008u);
        f.Change(20, a => a with { Cast = f.Spell(34136u, 3.6, point: new(6f, 0f, 0f)) });
        f.Frame(0.4);
        f.Change(20, a => a with { Cast = null });
        UnEAnim(f, 0.6, 21UL, 0x00100020u);
        DeactivateEwExSource(f, "P1FlareStar");
        DeactivateEwExSource(f, "P1Platforms");
        DeactivateEwExSource(f, "P1MetalCutter");

        // Soar (2-stage TwinSpirit + FlamingHalberd + DemonicDive/CoolFlame)
        ActivateEwExSource(f, "P2SoarTwinSpirit");
        ActivateEwExSource(f, "P2SoarFlamingHalberd");
        ActivateEwExSource(f, "P2SoarDemonicDiveCoolFlame");
        f.Change(23, a => a with { Cast = f.Spell(34139u, 5.0, point: new(0f, 0f, 15f)) });
        AfIcon(f, 0.8, 44u, 100UL);
        AfIcon(f, 0.9, 62u, 101UL);
        AfIcon(f, 1.0, 23u, 102UL);
        f.Frame(1.1);
        f.Change(23, a => a with { Cast = null }); // Stage 1 -> Stage 2 toward ArenaCenter
        f.Change(23, a => a with { Position = new(0f, 0f, 15f), Cast = f.Spell(34140u, 1.0, point: f.Center) });
        f.Frame(1.3);
        f.Change(23, a => a with { Cast = null });
        f.EffectAt(1.5, 34141u, 20, 100UL, f.Center);
        f.EffectAt(1.6, 34142u, 22, 101UL, f.Center);
        f.EffectAt(1.7, 34143u, 20, 102UL, f.Center);
        DeactivateEwExSource(f, "P2SoarDemonicDiveCoolFlame");
        DeactivateEwExSource(f, "P2SoarFlamingHalberd");
        DeactivateEwExSource(f, "P2SoarTwinSpirit");

        // DemonsClaw (ignoreImmunes=true!) + WaveCannon WildCharge
        ActivateEwExSource(f, "P2DemonsClawKnockback");
        ActivateEwExSource(f, "P2DemonsClawWaveCannon");
        EwExStatus(f, 1.9, 100UL, 160u, 0, 10, true); // Surecast does NOT suppress DemonsClaw
        f.Change(22, a => a with { Cast = f.Spell(34170u, 2.0, 3f, target: 100UL) });
        f.Frame(2.1);
        f.Change(22, a => a with { Cast = null });
        f.Change(22, a => a with { Cast = f.Spell(34171u, 5.0) });
        f.Frame(2.3);
        f.Change(22, a => a with { Cast = null });
        DeactivateEwExSource(f, "P2DemonsClawWaveCannon");
        DeactivateEwExSource(f, "P2DemonsClawKnockback");

        // P2IcyVoidzone + P2Ciclicle + P2MeracydianFear (Gaze) + P2WaveCannon + P2TyrfingFire + P2BrokenSeal
        ActivateEwExSource(f, "P2IcyVoidzone");
        ActivateEwExSource(f, "P2Ciclicle");
        ActivateEwExSource(f, "P2MeracydianFear");
        ActivateEwExSource(f, "P2WaveCannon");
        ActivateEwExSource(f, "P2TyrfingFire");
        ActivateEwExSource(f, "P2BrokenSeal");
        f.Change(22, a => a with { Cast = f.Spell(34148u, 5.0) });
        f.Change(20, a => a with { Cast = f.Spell(34159u, 5.0, point: new(0f, 0f, -10f)) });
        f.EffectAt(2.5, 34160u, 20, 100UL, f.Center); // Fire
        f.EffectAt(2.6, 34161u, 20, 101UL, f.Center); // Ice
        AfTether(f, 2.7, 100UL, 1u, 101UL); // InfiniteAnguish TooFar
        f.Frame(2.8);
        f.Change(22, a => a with { Cast = f.Spell(34172u, 2.8, 5f, target: 100UL) });
        f.Frame(3.0);
        f.EffectAt(3.2, 34162u, 20, 100UL, f.Center); // Tower resolved
        f.Change(22, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(3.4);
        DeactivateEwExSource(f, "P2BrokenSeal");
        DeactivateEwExSource(f, "P2TyrfingFire");
        DeactivateEwExSource(f, "P2WaveCannon");
        DeactivateEwExSource(f, "P2MeracydianFear");
        DeactivateEwExSource(f, "P2Ciclicle");
        DeactivateEwExSource(f, "P2IcyVoidzone");
    }
}
