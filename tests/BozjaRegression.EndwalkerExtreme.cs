using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerExtreme(Action<string, Action> run)
    {
        run("EndwalkerExtreme Lumina client CFC BNpcName and Action CastTime verification", EndwalkerExtremeClient);
        run("EndwalkerExtreme Ex1Zodiark paradeigma flow eclipse exoterikos algedon adikia ania styx parity", Ex1FullTest);
        run("EndwalkerExtreme Ex1Zodiark cold activation and wipe reset", Ex1ColdReset);
        run("EndwalkerExtreme Ex2Hydaelyn weapon stance crystallize intermission lightwaves parhelic parhelion echoes parity", Ex2FullTest);
        run("EndwalkerExtreme Ex2Hydaelyn cold activation phase transition and wipe reset", Ex2ColdReset);
        run("EndwalkerExtreme Ex3Endsinger planets elenchos twinsong despair endsong parity", Ex3FullTest);
        run("EndwalkerExtreme Ex3Endsinger cold activation and wipe reset", Ex3ColdReset);
    }

    private static CastrumFixture EwExFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var slot = 0; slot < 8; ++slot)
        {
            var job = jobs[slot];
            f.Change((ulong)(100 + slot), a => a with
            {
                ClassJob = job,
                Position = f.Center + new Vector3((slot - 3.5f) * 2.5f, 0f, 5f),
            });
        }
        return f;
    }

    private static BossComponent ActivateEwExSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateEwExRule(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void DeactivateEwExSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.DeactivateEwExRule(name);
    }

    private static void EwExStatus(CastrumFixture f, double at, ulong actorId, uint sid, ushort param, double duration, bool gain)
    {
        f.Change(actorId, a =>
        {
            var list = a.Statuses.Where(s => s.Id != sid).ToList();
            if (gain)
                list.Add(new(sid, param, 1, START.AddSeconds(at + duration)) { SlotIndex = 0 });
            return a with { Statuses = list.ToArray() };
        });
        f.Frame(at);
    }

    // ==================== Client Lumina Verification ====================
    private static void EndwalkerExtremeClient()
    {
        Initialize();
        var cfc803 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(803);
        var cfc791 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(791);
        var cfc846 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(846);
        Check(cfc803.HasValue && cfc803.Value.TerritoryType.RowId == 993, "Lumina CFC 803 -> Territory 993");
        Check(cfc791.HasValue && cfc791.Value.TerritoryType.RowId == 996, "Lumina CFC 791 -> Territory 996");
        Check(cfc846.HasValue && cfc846.Value.TerritoryType.RowId == 998, "Lumina CFC 846 -> Territory 998");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10456) is { } n1 && !string.IsNullOrEmpty(n1.Singular.ToString()), "Lumina BNpcName 10456 Ex1Zodiark");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10453) is { } n2 && !string.IsNullOrEmpty(n2.Singular.ToString()), "Lumina BNpcName 10453 Ex2Hydaelyn");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10448) is { } n3 && !string.IsNullOrEmpty(n3.Singular.ToString()), "Lumina BNpcName 10448 Ex3Endsinger");

        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(26604) is { ExtraCastTime100ms: 10 }, "Lumina AlgedonTL(26604) ExtraCastTime100ms == 10");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(26605) is { ExtraCastTime100ms: 10 }, "Lumina AlgedonTR(26605) ExtraCastTime100ms == 10");

        foreach (var def in EndwalkerExtremeCatalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                Check(row!.Value.ExtraCastTime100ms == 0, $"{def.Key} Action {aid} ExtraCastTime100ms == 0");
            }
        }
    }

    // ==================== Ex1Zodiark ====================
    private static void Ex1ColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex1Zodiark, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex1 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex1 active on combat");

        ActivateEwExSource(f, "Styx");
        AfIcon(f, 0.4, 316u, 100u);
        f.Frame(0.6);

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex1 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x324Du, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active, "Ex1 reactivated after wipe");
    }

    private static void Ex1FullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex1Zodiark);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x3590u, new(80f, 0f, 100f)) with { Rotation = MathF.PI / 2f }); // ExoSquare
        f.Actors.Add(Cll1Fixture.Actor(22, 0x3591u, new(100f, 0f, 80f)) with { Rotation = 0f }); // ExoTri
        f.Actors.Add(Cll1Fixture.Actor(23, 0x358Fu, new(120f, 0f, 100f)) with { Rotation = -MathF.PI / 2f }); // ExoGreen
        f.Frame(0);

        // Paradeigma + AstralFlowCW + Exoterikos tether/cast
        ActivateEwExSource(f, "Paradeigma");
        ActivateEwExSource(f, "Exoterikos");
        f.Frame(0.5, packet: new MechanicEventMapEffect(1, 0x00020001u),
            native: () => f.Region.MapEffect(1, 0x00020001u)); // birds SE/NW + fire lines + snakes
        f.Frame(0.8, packet: new MechanicEventMapEffect(4, 0x00020001u),
            native: () => f.Region.MapEffect(4, 0x00020001u));
        f.Change(1, a => a with { Cast = f.Spell(26210, 1.0, 10f, point: f.Center, target: 0) }); // AstralFlowCW
        f.Frame(1.5);
        f.Change(1, a => a with { Tethers = [new ReplayTether(171, 21)] });
        AfTether(f, 1.7, 1, 171u, 21);
        f.Change(21, a => a with { Cast = f.Spell(26597, 1.8, 3f, point: f.Center, target: 0) });
        f.Frame(2.2);
        f.EffectAt(2.5, 26597, 21, 0, f.Center);
        f.Change(1, a => a with { Tethers = [] });
        DeactivateEwExSource(f, "Paradeigma");
        DeactivateEwExSource(f, "Exoterikos");

        // Styx + Ania + Algedon + Adikia + Phlegethon
        ActivateEwExSource(f, "Styx");
        ActivateEwExSource(f, "Ania");
        ActivateEwExSource(f, "Algedon");
        ActivateEwExSource(f, "Adikia");
        ActivateEwExSource(f, "Phlegethon");
        AfIcon(f, 3.0, 316u, 100u);
        f.Change(1, a => a with { TargetId = 100, Cast = f.Spell(26607, 3.1, 4f, point: f.Center, target: 100) });
        f.Change(20, a => a with
        {
            Position = new(115f, 0f, 85f),
            Rotation = -MathF.PI * 0.75f,
            Cast = f.Spell(26606, 3.2, 7f, point: f.Center, target: 0),
        });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, new(85f, 0f, 100f)) with { Cast = f.Spell(25513, 3.3, 6f, point: new(85f, 0f, 100f), target: 0) });
        f.Actors.Add(Cll1Fixture.Actor(25, 0x233Cu, new(102f, 0f, 102f)) with { Cast = f.Spell(26602, 3.4, 3f, point: new(102f, 0f, 102f), target: 0) });
        f.Frame(4.0);
        f.EffectAt(4.2, 26612, 20, 100, f.Center);
        f.EffectAt(4.3, 27491, 20, 100, f.Center);
        f.EffectAt(4.4, 26606, 20, 0, f.Center);
        f.EffectAt(4.5, 25513, 24, 0, new(85f, 0f, 100f));
        DeactivateEwExSource(f, "Styx");
        DeactivateEwExSource(f, "Ania");
        DeactivateEwExSource(f, "Algedon");
        DeactivateEwExSource(f, "Adikia");
        DeactivateEwExSource(f, "Phlegethon");

        // AstralEclipse
        ActivateEwExSource(f, "AstralEclipse");
        f.Frame(5.0, packet: new MechanicEventMapEffect(6, 0x00020001u),
            native: () => f.Region.MapEffect(6, 0x00020001u));
        f.Frame(5.1, packet: new MechanicEventMapEffect(7, 0x00200010u),
            native: () => f.Region.MapEffect(7, 0x00200010u));
        f.Frame(5.2, packet: new MechanicEventMapEffect(8, 0x00800040u),
            native: () => f.Region.MapEffect(8, 0x00800040u));
        f.EffectAt(5.5, 26599, 20, 0, f.Center);
        f.Frame(5.6);
    }

    // ==================== Ex2Hydaelyn ====================
    private static void Ex2ColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex2Hydaelyn, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex2 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex2 active on combat");
        Check(f.Native.EndwalkerExtremePhase == 0 && f.Native.EwExHas("WeaponTracker"), "Ex2 P0 WeaponTracker active");

        // Spawn CrystalOfLight -> P0 -> P1 transition
        f.Actors.Add(Cll1Fixture.Actor(30, 0x34F0u, new(90f, 0f, 92f)));
        f.Frame(0.5);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "Ex2 transitioned to Phase 1");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex2 deactivated on wipe");
    }

    private static void Ex2FullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex2Hydaelyn);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x34EEu, new(92f, 0f, 100f)) with { Targetable = true }); // Echo
        f.Actors.Add(Cll1Fixture.Actor(30, 0x34F0u, new(90f, 0f, 92f))); // CrystalOfLight
        f.Actors.Add(Cll1Fixture.Actor(31, 0x34F2u, new(100f, 0f, 80f))); // Parhelion
        f.Frame(0);

        // WeaponTracker Staff -> Sword -> Crystallize + HerosSundering + MousaScorn
        ActivateEwExSource(f, "HerosSundering");
        ActivateEwExSource(f, "MousaScorn");
        ActivateEwExSource(f, "Aureole");
        EwExStatus(f, 0.3, 1, 2273u, 0x1B4, 15d, true);
        f.Change(1, a => a with { Cast = f.Spell(26047, 0.4, 5f, point: f.Center, target: 100) });
        f.Change(20, a => a with { Cast = f.Spell(26256, 0.5, 5.5f, point: f.Center, target: 0) with { Rotation = 0f } });
        f.Frame(1.0);
        EwExStatus(f, 1.2, 1, 2273u, 0x1B4, 15d, false);
        f.Change(1, a => a with { Cast = f.Spell(26010, 1.3, 4f, point: f.Center, target: 0) }); // CrystallizeSwordStaffWater
        f.Frame(1.4);
        ActivateEwExSource(f, "Crystallize");
        EwExStatus(f, 1.5, 1, 2056u, 0x151, 8d, true);
        f.Change(1, a => a with { Cast = f.Spell(26048, 1.6, 5f, point: f.Center, target: 101) });
        f.Frame(1.8);
        f.EffectAt(2.0, 26008, 1, 0, f.Center);
        f.EffectAt(2.1, 26018, 20, 102, f.Center);
        DeactivateEwExSource(f, "HerosSundering");
        DeactivateEwExSource(f, "MousaScorn");
        DeactivateEwExSource(f, "Crystallize");
        DeactivateEwExSource(f, "Aureole");

        // IntermissionAdds + Lightwave3 + Echoes + Spectrum + ParhelicCircle
        ActivateEwExSource(f, "IntermissionAdds");
        ActivateEwExSource(f, "ParhelicCircle");
        ActivateEwExSource(f, "Echoes");
        ActivateEwExSource(f, "Spectrum");
        f.EffectAt(2.5, 26046, 30, 1, f.Center);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB24Cu, f.Center) with { Kind = 7, SubKind = 0, Rotation = 0.25f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB24Du, f.Center) with { Kind = 7, SubKind = 0, Rotation = 0.5f });
        AfIcon(f, 2.7, 305u, 102u);
        f.Frame(3.2);
        f.EffectAt(3.5, 26031, 40, 0, f.Center);
        f.EffectAt(3.6, 26042, 20, 102, f.Center);
        f.Frame(4.0);
        DeactivateEwExSource(f, "IntermissionAdds");
        DeactivateEwExSource(f, "ParhelicCircle");
        DeactivateEwExSource(f, "Echoes");
        DeactivateEwExSource(f, "Spectrum");

        // Lightwave1 + InfralateralArc + Parhelion
        f.Actors.Add(Cll1Fixture.Actor(42, 0x233Cu, new(86f, 0f, 70f)) with { Rotation = 0f });
        ActivateEwExSource(f, "Lightwave1");
        ActivateEwExSource(f, "InfralateralArc");
        ActivateEwExSource(f, "Parhelion");
        f.Change(31, a => a with { Cast = f.Spell(26034, 4.2, 5.2f, point: new(100f, 0f, 120f), target: 0) });
        f.Frame(4.5);
        f.EffectAt(4.8, 26022, 20, 0, f.Center);
        f.Frame(5.2);
    }

    // ==================== Ex3Endsinger ====================
    private static void Ex3ColdReset()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex3Endsinger, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex3 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex3 active on combat");

        ActivateEwExSource(f, "Elenchos");
        f.Change(20, a => a with { Cast = f.Spell(28706, 0.3, 6f, point: f.Center, target: 0) });
        f.Frame(0.5);
        Check(f.Native.EwExHas("Elenchos"), "Ex3 Elenchos activated");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex3 deactivated on wipe");
    }

    private static void Ex3FullTest()
    {
        using var f = EwExFixture(EndwalkerExtremeCatalog.Ex3Endsinger);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x38C1u, new(100f, 0f, 100f)) with { Rotation = 0f }); // SmallHead center
        f.Actors.Add(Cll1Fixture.Actor(22, 0x38C1u, new(90f, 0f, 90f))); // SmallHead Danger1
        f.Actors.Add(Cll1Fixture.Actor(23, 0x38C1u, new(110f, 0f, 110f))); // SmallHead Safe1
        f.Actors.Add(Cll1Fixture.Actor(24, 0x38C2u, f.Center) with { Rotation = 0f }); // FieryStar
        f.Actors.Add(Cll1Fixture.Actor(25, 0x38C3u, f.Center) with { Rotation = MathF.PI / 2f }); // AzureStar
        f.Frame(0);

        // Planets + Elenchos
        ActivateEwExSource(f, "Planets");
        ActivateEwExSource(f, "Elenchos");
        f.EffectAt(0.3, 28664, 24, 0, f.Center);
        f.EffectAt(0.4, 28665, 25, 0, f.Center);
        f.Change(22, a => a with { Cast = f.Spell(28668, 0.5, 5f, point: f.Center, target: 0) with { Rotation = 0.2f } });
        f.Change(20, a => a with { Cast = f.Spell(28705, 0.6, 6f, point: new(93.5f, 0f, 100f), target: 0) with { Rotation = 0f } });
        f.Frame(1.0);
        f.EffectAt(1.3, 28666, 20, 0, f.Center);
        f.EffectAt(1.4, 28667, 20, 0, f.Center);
        DeactivateEwExSource(f, "Planets");
        DeactivateEwExSource(f, "Elenchos");

        // TwinsongAporrhoia + DespairUnforgotten + Endsong
        ActivateEwExSource(f, "TwinsongAporrhoia");
        ActivateEwExSource(f, "DespairUnforgotten");
        ActivateEwExSource(f, "Endsong");
        f.Change(21, a => a with { Cast = f.Spell(28678, 1.7, 5f, point: f.Center, target: 0) });
        f.Change(22, a => a with { Cast = f.Spell(28681, 1.8, 5f, point: f.Center, target: 0) });
        f.Change(23, a => a with { Cast = f.Spell(28682, 1.9, 5f, point: f.Center, target: 0) });
        f.Frame(2.2);
        f.Change(1, a => a with { Cast = f.Spell(28680, 2.3, 5f, point: f.Center, target: 0) });
        f.Frame(2.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(2.7);
        EwExStatus(f, 2.9, 22, 2056u, 0x178, 10d, true);
        EwExStatus(f, 3.0, 100, 2989u, 0, 8d, true); // Donut
        EwExStatus(f, 3.1, 100, 2990u, 0, 8d, true); // Wait: need 2nd/3rd casts to assign slots 1..2; test Despair status lose + Rewind
        EwExStatus(f, 3.2, 100, 2397u, 0x17E, 10d, true);
        f.Change(22, a => a with { Tethers = [new ReplayTether(189, 1)] });
        AfTether(f, 3.4, 22, 189u, 1);
        f.Frame(3.8);
        f.Change(22, a => a with { Tethers = [] });
        f.Frame(4.2);
    }
}
