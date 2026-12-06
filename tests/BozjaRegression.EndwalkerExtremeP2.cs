using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerExtremeP2(Action<string, Action> run)
    {
        run("EndwalkerExtremeP2 Lumina client CFC BNpcName and Action CastTime verification", EndwalkerExtremeP2Client);
        run("EndwalkerExtremeP2 Ex4Barbariccia savage barbery hair raid tangle brutal rush winding gale boulders parity", Ex4BarbaricciaFullTest);
        run("EndwalkerExtremeP2 Ex4Barbariccia cold activation StiffBreeze and wipe reset", Ex4BarbaricciaColdReset);
        run("EndwalkerExtremeP2 Ex5Rubicante ordeal arch inferno adds welts flamerake dualfire claw parity", Ex5RubicanteFullTest);
        run("EndwalkerExtremeP2 Ex5Rubicante cold activation P0-P1 BlazingRapture transition and wipe reset", Ex5RubicanteColdReset);
        run("EndwalkerExtremeP2 Ex6Golbez gale sphere azdaja double meteor explosion void stardust parity", Ex6GolbezFullTest);
        run("EndwalkerExtremeP2 Ex6Golbez cold activation and wipe reset", Ex6GolbezColdReset);
        run("EndwalkerExtremeP2 Ex7Zeromus echoes sable dark matter visceral bio flare nox meteor black hole nails parity", Ex7ZeromusFullTest);
        run("EndwalkerExtremeP2 Ex7Zeromus cold activation P0-P1-P2 transitions and wipe reset", Ex7ZeromusColdReset);
    }

    private static void EwExP2EAnim(CastrumFixture f, double at, ulong actorId, uint state)
        => f.Frame(at, packet: new MechanicEventEObjAnimation(actorId, (ushort)(state >> 16), (ushort)(state & 0xFFFF)),
            native: () => f.Region.EAnim(actorId, state));

    private static void EwExP2Pate(CastrumFixture f, double at, ulong actorId, ushort id)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, id),
            native: () => f.Region.PlayActionTimeline(actorId, id));

    private static void EndwalkerExtremeP2Client()
    {
        Initialize();
        var cfc871 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(871);
        var cfc924 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(924);
        var cfc950 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(950);
        var cfc965 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(965);
        Check(cfc871.HasValue && cfc871.Value.TerritoryType.RowId == 1072, "Lumina CFC 871 -> Territory 1072");
        Check(cfc924.HasValue && cfc924.Value.TerritoryType.RowId == 1096, "Lumina CFC 924 -> Territory 1096");
        Check(cfc950.HasValue && cfc950.Value.TerritoryType.RowId == 1141, "Lumina CFC 950 -> Territory 1141");
        Check(cfc965.HasValue && cfc965.Value.TerritoryType.RowId == 1169, "Lumina CFC 965 -> Territory 1169");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(11398) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 11398 Ex4Barbariccia");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12057) is { } n5 && !string.IsNullOrEmpty(n5.Singular.ToString()), "Lumina BNpcName 12057 Ex5Rubicante");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12365) is { } n6 && !string.IsNullOrEmpty(n6.Singular.ToString()), "Lumina BNpcName 12365 Ex6Golbez");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12586) is { } n7 && !string.IsNullOrEmpty(n7.Singular.ToString()), "Lumina BNpcName 12586 Ex7Zeromus");

        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(30080) is { ExtraCastTime100ms: 10 }, "Lumina SecretBreeze(30080) ExtraCastTime100ms == 10");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(32006) is { ExtraCastTime100ms: 57 }, "Lumina BlazingRapture(32006) ExtraCastTime100ms == 57");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(33869) is { ExtraCastTime100ms: 20 }, "Lumina GaleSphere(33869) ExtraCastTime100ms == 20");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(33905) is { ExtraCastTime100ms: 30 }, "Lumina BlackFang(33905) ExtraCastTime100ms == 30");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(35651) is { ExtraCastTime100ms: 8 }, "Lumina VisceralWhirlR(35651) ExtraCastTime100ms == 8");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(35677) is { ExtraCastTime100ms: 10 }, "Lumina Flare(35677) ExtraCastTime100ms == 10");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(36136) is { ExtraCastTime100ms: 10 }, "Lumina Nox(36136) ExtraCastTime100ms == 10");
    }

    // ==================== Ex4Barbariccia ====================
    private static void Ex4BarbaricciaColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex4Barbariccia, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex4 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex4 active on combat");
        Check(f.Native.EwExHas("StiffBreeze"), "Ex4 StiffBreeze active at start of fight");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex4 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x39CEu, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active && f.Native.EwExHas("StiffBreeze"), "Ex4 reactivated after wipe");
    }

    private static void Ex4BarbaricciaFullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex4Barbariccia);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x39D0u, new(95f, 0f, 95f))); // StiffBreeze
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3973u, new(112f, 0f, 100f))); // Tangle obj
        f.Frame(0);

        // SavageBarbery + HairRaid + HairSprayDeadlyTwist + VoidAeroTankbuster
        ActivateEwExSource(f, "SavageBarbery");
        ActivateEwExSource(f, "HairRaid");
        ActivateEwExSource(f, "HairSprayDeadlyTwist");
        ActivateEwExSource(f, "VoidAeroTankbuster");
        f.Change(1, a => a with { TargetId = 100 });
        f.Change(20, a => a with { Cast = f.Spell(30068, 0.2, 7f, point: f.Center, target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, f.Center) with { Cast = f.Spell(30069, 0.3, 9f, point: f.Center, target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, f.Center) with { Cast = f.Spell(30077, 0.4, 8f, point: f.Center, target: 0) with { Rotation = 0.5f } });
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center) with { Cast = f.Spell(30119, 0.5, 8f, point: f.Center, target: 100) });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, f.Center) with { Cast = f.Spell(30118, 0.6, 8f, point: f.Center, target: 102) });
        f.Frame(1.0);
        f.Change(20, a => a with { Cast = null });
        f.Frame(1.2);
        DeactivateEwExSource(f, "SavageBarbery");
        DeactivateEwExSource(f, "HairRaid");
        DeactivateEwExSource(f, "HairSprayDeadlyTwist");
        DeactivateEwExSource(f, "VoidAeroTankbuster");

        // Tangle + SecretBreezeCones/Proteans + BrutalRush + WindingGale + WindingGaleCharge + BoulderBreak
        ActivateEwExSource(f, "Tangle");
        ActivateEwExSource(f, "SecretBreezeCones");
        ActivateEwExSource(f, "SecretBreezeProteans");
        ActivateEwExSource(f, "BrutalRush");
        ActivateEwExSource(f, "WindingGale");
        ActivateEwExSource(f, "WindingGaleCharge");
        ActivateEwExSource(f, "BoulderBreak");
        AfTether(f, 1.5, 100, 199u, 31);
        AfTether(f, 1.6, 101, 17u, 1);
        f.Change(21, a => a with { Cast = f.Spell(29717, 1.7, 4f, point: f.Center, target: 0) with { Rotation = 0.25f } });
        f.Change(22, a => a with { Cast = f.Spell(30089, 1.8, 2.5f, point: new(115f, 0f, 105f), target: 0) });
        f.Change(23, a => a with { Cast = f.Spell(29830, 1.9, 5f, point: f.Center, target: 0) with { Rotation = 0.8f }, Rotation = 0.4f });
        f.Change(24, a => a with { Cast = f.Spell(29571, 2.0, 5f, point: f.Center, target: 100) });
        f.Frame(2.3);
        DeactivateEwExSource(f, "Tangle");
        DeactivateEwExSource(f, "SecretBreezeCones");
        DeactivateEwExSource(f, "SecretBreezeProteans");
        DeactivateEwExSource(f, "BrutalRush");
        DeactivateEwExSource(f, "WindingGale");
        DeactivateEwExSource(f, "WindingGaleCharge");
        DeactivateEwExSource(f, "BoulderBreak");

        // ImpactKnockback (both vulnerable & immune) + BoldBoulderTrample
        ActivateEwExSource(f, "ImpactAOE");
        ActivateEwExSource(f, "ImpactKnockback");
        ActivateEwExSource(f, "BoldBoulderTrample");
        f.Change(20, a => a with { Cast = f.Spell(30113, 2.5, 6f, point: f.Center, target: 0) });
        f.Change(21, a => a with { Cast = f.Spell(30107, 2.6, 8f, point: f.Center, target: 104) });
        AfIcon(f, 2.7, 100u, 101u);
        f.Frame(3.0);
        EwExStatus(f, 3.2, 100, 1209u, 0, 6d, true); // Arm's Length -> immune for slot 0!
        f.Frame(3.4);
        f.EffectAt(3.6, 30114, 1, 101, f.Center);
        f.Frame(3.8);
    }

    // ==================== Ex5Rubicante ====================
    private static void Ex5RubicanteColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex5Rubicante, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex5 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex5 active on combat");

        // P0 -> P1 transition via BlazingRapture (32006)
        f.Change(1, a => a with { Cast = f.Spell(32006, 0.5, 4f, point: f.Center, target: 0) });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "Ex5 transitioned P0 -> P1");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex5 deactivated on wipe");
    }

    private static void Ex5RubicanteFullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex5Rubicante);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3D95u, f.Center) with { Rotation = 0f }); // Inner
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3D96u, f.Center) with { Rotation = MathF.PI / 2f }); // Middle
        f.Actors.Add(Cll1Fixture.Actor(32, 0x3D8Fu, f.Center) with { Rotation = 0f }); // Tri N
        f.Actors.Add(Cll1Fixture.Actor(33, 0x3D90u, f.Center) with { Rotation = MathF.PI / 4f }); // Sq NE
        f.Actors.Add(Cll1Fixture.Actor(34, 0x3D92u, new(90f, 0f, 100f))); // FlamesentNS
        f.Actors.Add(Cll1Fixture.Actor(35, 0x3D93u, new(110f, 0f, 100f))); // FlamesentSS
        f.Frame(0);

        // OrdealOfPurgation + ArchInferno + RadialFlagration
        ActivateEwExSource(f, "OrdealOfPurgation");
        ActivateEwExSource(f, "ArchInferno");
        ActivateEwExSource(f, "RadialFlagration");
        EwExStatus(f, 0.2, 30, 2056u, 0x21F, 20d, true);
        EwExStatus(f, 0.3, 31, 2056u, 0x221, 20d, true);
        EwExP2Pate(f, 0.4, 32, 0x11D1);
        EwExP2Pate(f, 0.5, 33, 0x11D1);
        f.Frame(0.6, packet: new MechanicEventMapEffect(1, 0x00200010u), native: () => f.Region.MapEffect(1, 0x00200010u));
        f.Frame(0.7, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => f.Region.MapEffect(3, 0x00020001u));
        f.Change(1, a => a with { Cast = f.Spell(33001, 0.8, 12f, point: f.Center, target: 0) });
        f.Frame(1.0);
        f.Change(1, a => a with { Cast = f.Spell(31993, 1.1, 6f, point: f.Center, target: 0) });
        f.Frame(1.4);
        DeactivateEwExSource(f, "OrdealOfPurgation");
        DeactivateEwExSource(f, "ArchInferno");
        DeactivateEwExSource(f, "RadialFlagration");

        // ShatteringHeatAdd + GhastlyWind + Welts + Flamerake + ScaldingFleetFirst + Dualfire + FlamespireClaw
        ActivateEwExSource(f, "ShatteringHeatAdd");
        ActivateEwExSource(f, "GhastlyWind");
        ActivateEwExSource(f, "Welts");
        ActivateEwExSource(f, "Flamerake");
        ActivateEwExSource(f, "ScaldingFleetFirst");
        ActivateEwExSource(f, "Dualfire");
        ActivateEwExSource(f, "FlamespireClaw");
        AfTether(f, 1.6, 34, 84u, 100);
        AfTether(f, 1.7, 35, 192u, 104);
        EwExStatus(f, 1.8, 101, 3483u, 0, 10d, true); // BloomingWelt flare
        EwExStatus(f, 1.9, 102, 3484u, 0, 10d, true); // FuriousWelt stack
        f.Frame(2.0, packet: new MechanicEventMapEffect(4, 0x00010001u), native: () => f.Region.MapEffect(4, 0x00010001u));
        AfIcon(f, 2.1, 230u, 100u);
        AfIcon(f, 2.2, 79u, 104u);
        AfIcon(f, 2.3, 80u, 105u);
        AfTether(f, 2.4, 104, 89u, 1);
        f.Frame(2.6);
        f.EffectAt(2.8, 32025, 20, 0, f.Center);
        f.EffectAt(2.9, 32021, 20, 102, f.Center);
        f.EffectAt(3.0, 32371, 20, 104, f.Center);
        f.Frame(3.2);
    }

    // ==================== Ex6Golbez ====================
    private static void Ex6GolbezColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex6Golbez, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex6 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex6 active on combat");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex6 deactivated on wipe");
    }

    private static void Ex6GolbezFullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex6Golbez);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F59u, new(100f, 0f, 85f)) with { Rotation = 0f }); // GaleSphere N
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3F58u, new(100f, 0f, 85f))); // ShadowDragon
        f.Frame(0);

        // GaleSphere + VoidBlizzard + AzdajasShadow + FlamesOfEventide
        ActivateEwExSource(f, "GaleSphere");
        ActivateEwExSource(f, "VoidBlizzard");
        ActivateEwExSource(f, "AzdajasShadow");
        ActivateEwExSource(f, "FlamesOfEventide");
        f.EffectAt(0.2, 33871, 30, 0, f.Center); // Prepare N
        f.EffectAt(0.3, 33872, 30, 0, f.Center); // Prepare E
        f.Change(30, a => a with { Cast = f.Spell(33880, 0.4, 4f, point: f.Center, target: 0) with { Rotation = 0f } });
        f.Change(20, a => a with { Cast = f.Spell(33890, 0.5, 6f, point: f.Center, target: 102) });
        f.Change(1, a => a with { TargetId = 100, Cast = f.Spell(33912, 0.6, 8f, point: f.Center, target: 0) });
        EwExStatus(f, 0.7, 100, 3573u, 2, 15d, true);
        f.Frame(1.0);
        DeactivateEwExSource(f, "GaleSphere");
        DeactivateEwExSource(f, "VoidBlizzard");
        DeactivateEwExSource(f, "AzdajasShadow");
        DeactivateEwExSource(f, "FlamesOfEventide");

        // DragonsDescent (KB 13 square) + DoubleMeteor + Explosion + Cauterize + VoidStardust
        ActivateEwExSource(f, "DragonsDescent");
        ActivateEwExSource(f, "DoubleMeteor");
        ActivateEwExSource(f, "Explosion");
        ActivateEwExSource(f, "Cauterize");
        ActivateEwExSource(f, "VoidStardust");
        AfIcon(f, 1.2, 474u, 100u);
        AfIcon(f, 1.3, 473u, 104u);
        f.Change(20, a => a with { Cast = f.Spell(33949, 1.4, 10.5f, point: new(92f, 0f, 100f), target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(108f, 0f, 100f)) with { Cast = f.Spell(33950, 1.5, 10.5f, point: new(108f, 0f, 100f), target: 0) });
        AfTether(f, 1.6, 31, 17u, 105);
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, new(95f, 0f, 95f)) with { Cast = f.Spell(33958, 1.7, 6f, point: new(95f, 0f, 95f), target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, new(105f, 0f, 95f)) with { Cast = f.Spell(33960, 1.8, 1f, point: new(105f, 0f, 95f), target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, new(105f, 0f, 105f)) with { Cast = f.Spell(33960, 1.9, 1f, point: new(105f, 0f, 105f), target: 0) });
        EwExStatus(f, 2.0, 101, 1209u, 0, 6d, true); // Arm's Length must STILL not ignore DragonsDescent!
        f.Frame(2.3);
        f.EffectAt(2.5, 33958, 22, 0, new(95f, 0f, 95f));
        f.Frame(2.7);
    }

    // ==================== Ex7Zeromus ====================
    private static void Ex7ZeromusColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex7Zeromus, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex7 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex7 active on combat");

        // P0 -> P1 transition (RendTheRift 35853 or Hp <= 1)
        f.Change(1, a => a with { Cast = f.Spell(35853, 0.4, 6f, point: f.Center, target: 0) });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "Ex7 transitioned P0 -> P1");

        // P1 -> P2 transition (Enrage 35870)
        f.Change(1, a => a with { Cast = f.Spell(35870, 0.8, 10f, point: f.Center, target: 0) });
        f.Frame(1.0);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source.StateMachine.ActivePhaseIndex == 2, "Ex7 transitioned P1 -> P2");

        f.Frame(1.4, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex7 deactivated on wipe");
    }

    private static void Ex7ZeromusFullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex7Zeromus);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x40AFu, new(94f, 0f, 94f))); // ToxicBubble
        f.Actors.Add(Cll1Fixture.Actor(31, 0x40AEu, new(88f, 0f, 88f))); // Comet
        f.Frame(0);

        // AbyssalEchoes (MaxCasts 0 -> 5) + SableThread + DarkMatter + ForkedLightningDarkBeckons
        var echoes = ActivateEwExSource(f, "AbyssalEchoes");
        echoes.GetType().GetField("MaxCasts")!.SetValue(echoes, 0);
        f.Native.SetEx7EchoesMaxCasts(0);
        ActivateEwExSource(f, "SableThread");
        ActivateEwExSource(f, "DarkMatter");
        ActivateEwExSource(f, "ForkedLightningDarkBeckons");
        f.Change(20, a => a with { Cast = f.Spell(35650, 0.2, 16f, point: new(90f, 0f, 100f), target: 0) });
        f.EffectAt(0.3, 35567, 1, 104, f.Center);
        AfIcon(f, 0.4, 364u, 100u);
        AfIcon(f, 0.5, 62u, 102u);
        EwExStatus(f, 0.6, 104, 3799u, 0, 6d, true);
        f.Frame(0.8);
        echoes.GetType().GetField("MaxCasts")!.SetValue(echoes, 5);
        f.Native.SetEx7EchoesMaxCasts(5);
        f.Frame(1.0);
        DeactivateEwExSource(f, "AbyssalEchoes");
        DeactivateEwExSource(f, "SableThread");
        DeactivateEwExSource(f, "DarkMatter");
        DeactivateEwExSource(f, "ForkedLightningDarkBeckons");

        // VisceralWhirl + VoidBio + BondsOfDarkness + FlareTowers + Nox + FracturedEventide
        ActivateEwExSource(f, "VisceralWhirl");
        ActivateEwExSource(f, "VoidBio");
        ActivateEwExSource(f, "BondsOfDarkness");
        ActivateEwExSource(f, "FlareTowers");
        ActivateEwExSource(f, "Nox");
        ActivateEwExSource(f, "FracturedEventide");
        f.Change(20, a => a with { Cast = f.Spell(35652, 1.2, 9f, point: f.Center, target: 0) with { Rotation = 0f } });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(90f, 0f, 100f)) with { Cast = f.Spell(35653, 1.3, 9f, point: new(90f, 0f, 100f), target: 0) with { Rotation = 0f } });
        AfTether(f, 1.4, 101, 163u, 105);
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, new(105f, 0f, 95f)) with { Cast = f.Spell(35680, 1.5, 8f, point: new(105f, 0f, 95f), target: 0) });
        AfIcon(f, 1.6, 197u, 103u);
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center) with { Cast = f.Spell(36138, 1.7, 5f, point: new(95f, 0f, 105f), target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, f.Center) with { Cast = f.Spell(35646, 1.8, 10.5f, point: f.Center, target: 0) with { Rotation = 1.2f } });
        f.Frame(2.1);
        f.EffectAt(2.2, 36138, 23, 103, new(95f, 0f, 105f));
        f.Frame(2.4);
        DeactivateEwExSource(f, "VisceralWhirl");
        DeactivateEwExSource(f, "VoidBio");
        DeactivateEwExSource(f, "BondsOfDarkness");
        DeactivateEwExSource(f, "FlareTowers");
        DeactivateEwExSource(f, "Nox");
        DeactivateEwExSource(f, "FracturedEventide");

        // MeteorImpactCharge + BlackHole + FlowOfTheAbyssSpreadStack + AkhRhai + ChasmicNails
        ActivateEwExSource(f, "MeteorImpactCharge");
        ActivateEwExSource(f, "BlackHole");
        ActivateEwExSource(f, "FlowOfTheAbyssSpreadStack");
        ActivateEwExSource(f, "FlowOfTheAbyssAkhRhai");
        ActivateEwExSource(f, "ChasmicNails");
        f.EffectAt(2.6, 35676, 31, 0, new(88f, 0f, 88f));
        f.Frame(2.7, compare: false, packet: new MechanicEventTether(31, 255u, 100),
            native: () => f.Region.Tether(31, 255u, 100));
        using (MechanicDrawSink.Install(new(new())))
            f.Source!.Components.Single(c => c.GetType().Name == "MeteorImpactCharge").DrawArenaBackground(0, f.Viewer);
        f.Compare();
        AfIcon(f, 2.8, 330u, 104u);
        AfIcon(f, 2.9, 23u, 105u);
        AfIcon(f, 3.0, 211u, 106u);
        f.Actors.Add(Cll1Fixture.Actor(25, 0x233Cu, f.Center) with { Cast = f.Spell(35705, 3.1, 8f, point: f.Center, target: 0) with { Rotation = 0.3f } });
        f.Frame(3.3);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB94Cu, new(115f, 0f, 115f)) with { Kind = 7, SubKind = 0 });
        f.Frame(3.5);
        EwExP2EAnim(f, 3.7, 40, 0x00100008u);
        f.EffectAt(3.9, 35700, 20, 0, f.Center);
        f.Frame(4.2);
    }
}
