using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDrsPart2(Action<string, Action> run)
    {
        run("DrsPart2 Lumina client CFC 761 T937 BNpcName and Action CastTime verification", DrsPart2Client);
        run("DrsPart2 DRS4QueensGuard full P0-P3 bounds forge offensive lot board winds play fire unseen portent pawnoff turret coat parity", Drs4FullTest);
        run("DrsPart2 DRS4QueensGuard cold activation P0->P1->P2->P3 transitions and cleanup", Drs4ColdReset);
        run("DrsPart2 DRS6TrinityAvowed full arena arsenal wrath flames bow1 staff1 sword1 bow2 staff2 temp march parity", Drs6FullTest);
        run("DrsPart2 DRS6TrinityAvowed cold activation fork switch and reset", Drs6ColdReset);
        run("DrsPart2 DRS8Queen full P0-P1 arena chess northswain winds unseen offensive blade play turret heaven portent board parity", Drs8FullTest);
        run("DrsPart2 DRS8Queen cold activation P0->P1 transition and reset", Drs8ColdReset);
    }

    private static CastrumFixture DrsPart2Fixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = 761 };
        for (var slot = 0; slot < 8; ++slot)
            f.Change((ulong)(100 + slot), a => a with { Position = f.Center + new Vector3((slot - 3.5f) * 2.5f, 0f, 5f) });
        if (def == DrsPart2Catalog.Drs4)
        {
            f.Actors.Add(Cll1Fixture.Actor(21, 0x30C7u, f.Center + new Vector3(-4f, 0f, 0f))); // Warrior
            f.Actors.Add(Cll1Fixture.Actor(22, 0x30CBu, f.Center + new Vector3(4f, 0f, 0f)));  // Soldier
            f.Actors.Add(Cll1Fixture.Actor(23, 0x30CFu, f.Center + new Vector3(0f, 0f, -4f))); // Gunner
        }
        else if (def == DrsPart2Catalog.Drs8)
        {
            f.Actors.Add(Cll1Fixture.Actor(21, 0x3118u, f.Center + new Vector3(-20f, 0f, -15f))); // Warrior
            f.Actors.Add(Cll1Fixture.Actor(22, 0x311Cu, f.Center + new Vector3(-15f, 0f, -20f))); // Soldier
            f.Actors.Add(Cll1Fixture.Actor(23, 0x311Eu, f.Center + new Vector3(+15f, 0f, -20f))); // Gunner
            f.Actors.Add(Cll1Fixture.Actor(24, 0x3115u, f.Center + new Vector3(+20f, 0f, -15f))); // Knight
        }
        return f;
    }

    private static BossComponent ActivateDrsPart2Source(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateDrsPart2Rule(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void DeactivateDrsPart2Source(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.DeactivateDrsPart2Rule(name);
    }

    // ==================== Client Lumina Verification ====================
    private static void DrsPart2Client()
    {
        Initialize();
        var cfc = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(761);
        Check(cfc.HasValue && cfc.Value.TerritoryType.RowId == 937, "Lumina CFC 761 -> Territory 937");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9838) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 9838 DRS4");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9853) is { } n6 && !string.IsNullOrEmpty(n6.Singular.ToString()), "Lumina BNpcName 9853 DRS6");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9863) is { } n8 && !string.IsNullOrEmpty(n8.Singular.ToString()), "Lumina BNpcName 9863 DRS8");

        var extraList = new List<string>();
        foreach (var def in DrsPart2Catalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                if (row!.Value.ExtraCastTime100ms != 0)
                    extraList.Add($"{def.Key}:{aid}={row.Value.ExtraCastTime100ms}");
            }
        }
        if (extraList.Count > 0)
            Console.WriteLine("DrsPart2 Lumina ExtraCastTime100ms != 0: " + string.Join(", ", extraList));
    }

    // ==================== DRS4 QueensGuard ====================
    private static void Drs4ColdReset()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs4, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS4 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "DRS4 active on combat");
        Check(f.Native.DrsPart2Phase == 0 && f.Native.DrsPart2Has("ArenaChange"), "DRS4 P0 ArenaChange active");
        f.Change(1, a => a with { Hp = 100, Targetable = false });
        f.Change(21, a => a with { Hp = 100, Targetable = false });
        f.Change(22, a => a with { Hp = 100, Targetable = false });
        f.Change(23, a => a with { Hp = 100, Targetable = false });
        f.Frame(0.3);
        Check(f.Native.DrsPart2Phase == 1 && f.Native.DrsPart2Has("SpellforgeSteelstingHint"), "DRS4 P0->P1 SpellforgeSteelstingHint");
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Change(21, a => a with { Hp = 1, Targetable = false });
        f.Frame(0.4);
        Check(f.Native.DrsPart2Phase == 2 && !f.Native.DrsPart2Has("SpellforgeSteelstingHint"), "DRS4 P1->P2");
        f.Change(22, a => a with { Hp = 1, Targetable = false });
        f.Change(23, a => a with { Hp = 1, Targetable = false });
        f.Frame(0.5);
        Check(f.Native.DrsPart2Phase == 3 && f.Native.DrsPart2Has("CoatOfArms"), "DRS4 P2->P3 CoatOfArms");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.6);
        Check(f.Native.Active, "DRS4 P3 stays active while Primary not Destroyed");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(0.7);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS4 completes on Primary Destroyed");
    }

    private static void Drs4FullTest()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs4);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS4 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");
        for (var x = c.X - 32f; x <= c.X + 32f; x += 6f)
            for (var z = c.Z - 32f; z <= c.Z + 32f; z += 6f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS4 starting bounds parity at {x},{z}");

        // P0: ArenaChange + MapEffect shrink + SpellforgeSteelstingHint + OptimalOffensive + UnluckyLot
        AfStart(f, 1.0, 22546u, actor: 1, total: 5f, point: c); // ArenaChange cast
        f.Frame(2.0);
        f.Effect(5.8, 22547u, source: 1);
        BomberFinish(f, 5.9, actor: 1);
        AfMap(f, 6.0, 0x13, 0x00020001u);
        f.Frame(6.2);
        for (var x = c.X - 28f; x <= c.X + 28f; x += 5f)
            for (var z = c.Z - 28f; z <= c.Z + 28f; z += 5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS4 shrunk bounds parity at {x},{z}");

        ActivateDrsPart2Source(f, "SpellforgeSteelstingHint");
        AfStart(f, 7.0, 22558u, actor: 1, total: 3f, point: c);
        f.Frame(7.5);
        BomberFinish(f, 10.0, actor: 1);
        DeactivateDrsPart2Source(f, "SpellforgeSteelstingHint");

        ActivateDrsPart2Source(f, "OptimalOffensiveSword");
        AfStart(f, 11.0, 22553u, actor: 1, total: 5f, point: c + new Vector3(0f, 0f, -10f));
        f.Frame(12.0);
        BomberFinish(f, 16.0, actor: 1);
        DeactivateDrsPart2Source(f, "OptimalOffensiveSword");

        ActivateDrsPart2Source(f, "OptimalOffensiveShield");
        AfStart(f, 17.0, 22554u, actor: 21, total: 5f, point: c + new Vector3(10f, 0f, 0f));
        f.Frame(18.0);
        BomberFinish(f, 22.0, actor: 21);
        DeactivateDrsPart2Source(f, "OptimalOffensiveShield");

        ActivateDrsPart2Source(f, "OptimalOffensiveShieldKnockback");
        AfStart(f, 23.0, 22555u, actor: 21, total: 5f, point: c);
        f.Frame(24.0);
        BomberFinish(f, 28.0, actor: 21);
        DeactivateDrsPart2Source(f, "OptimalOffensiveShieldKnockback");

        ActivateDrsPart2Source(f, "UnluckyLot");
        f.Actors.Add(Cll1Fixture.Actor(40, 0x30C5u, c + new Vector3(8f, 0f, 0f)));
        f.Frame(29.0);
        AfStart(f, 30.0, 22557u, actor: 21, total: 4f, point: c + new Vector3(8f, 0f, 0f));
        f.Frame(31.0);
        BomberFinish(f, 34.0, actor: 21);
        DeactivateDrsPart2Source(f, "UnluckyLot");
        f.Actors.RemoveAll(a => a.Id == 40);

        // P0->P1: AboveBoard + WindsOfWeight + OptimalPlay
        f.Change(1, a => a with { Hp = 100, Targetable = false });
        f.Change(21, a => a with { Hp = 100, Targetable = false });
        f.Change(22, a => a with { Hp = 100, Targetable = false });
        f.Change(23, a => a with { Hp = 100, Targetable = false });
        f.Frame(35.0);
        Check(f.Native.DrsPart2Phase == 1 && f.Native.DrsPart2Has("SpellforgeSteelstingHint"), "DRS4 P1 SpellforgeSteelstingHint");
        f.Change(1, a => a with { Targetable = true });
        f.Change(21, a => a with { Targetable = true });
        ActivateDrsPart2Source(f, "AboveBoard");
        f.Frame(35.2);
        f.Actors.Add(Cll1Fixture.Actor(41, 0x30C9u, c + new Vector3(-6f, 0f, 0f))); // short bomb
        f.Actors.Add(Cll1Fixture.Actor(42, 0x30CAu, c + new Vector3(6f, 0f, 0f)));  // long bomb
        DrsStatus(f, 36.0, 42, 2442u, 0, 10d, true); // inverted bomb
        DrsStatus(f, 36.2, 100, 2444u, 0, 10d, true); // player inverted
        f.Frame(37.0);
        f.Effect(39.0, 23405u, source: 21);
        f.Frame(39.5);
        f.Actors.RemoveAll(a => a.Id is 41 or 42);
        DeactivateDrsPart2Source(f, "AboveBoard");

        ActivateDrsPart2Source(f, "WindsOfWeight");
        f.Actors.Add(Cll1Fixture.Actor(43, 0x30C8u, c + new Vector3(-10f, 0f, 0f))); // green wind
        f.Actors.Add(Cll1Fixture.Actor(44, 0x30C6u, c + new Vector3(10f, 0f, 0f)));  // purple gravity
        AfTether(f, 40.0, 43, 0u, 100);
        AfTether(f, 40.1, 44, 0u, 101);
        DrsStatus(f, 40.2, 100, 2445u, 0, 10d, true); // reverse winds
        f.Frame(41.0);
        f.Effect(43.0, 22572u, source: 43);
        f.Frame(43.5);
        f.Actors.RemoveAll(a => a.Id is 43 or 44);
        DeactivateDrsPart2Source(f, "WindsOfWeight");

        ActivateDrsPart2Source(f, "OptimalPlaySword");
        ActivateDrsPart2Source(f, "OptimalPlayShield");
        ActivateDrsPart2Source(f, "OptimalPlayCone");
        AfStart(f, 44.0, 22550u, actor: 1, total: 5f, point: c);
        AfStart(f, 44.1, 22552u, actor: 21, total: 5f, point: c, rot: 0f);
        f.Frame(45.0);
        BomberFinish(f, 49.0, actor: 1);
        BomberFinish(f, 49.0, actor: 21);
        DeactivateDrsPart2Source(f, "OptimalPlaySword");
        DeactivateDrsPart2Source(f, "OptimalPlayShield");
        DeactivateDrsPart2Source(f, "OptimalPlayCone");

        // P1->P2: GreatBallOfFire + QueensShotUnseen + TurretsTour + TurretsTourUnseen + Portents + PawnOff
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Change(21, a => a with { Hp = 1, Targetable = false });
        f.Frame(50.0);
        Check(f.Native.DrsPart2Phase == 2, "DRS4 P2");
        f.Change(22, a => a with { Targetable = true });
        f.Change(23, a => a with { Targetable = true });

        ActivateDrsPart2Source(f, "GreatBallOfFire");
        f.Actors.Add(Cll1Fixture.Actor(45, 0x30CDu, c + new Vector3(-5f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(46, 0x30CEu, c + new Vector3(12f, 0f, 0f)));
        f.Frame(51.0);
        f.Effect(54.0, 22589u, source: 45);
        f.Effect(54.1, 22590u, source: 46);
        f.Frame(54.5);
        f.Actors.RemoveAll(a => a.Id is 45 or 46);
        DeactivateDrsPart2Source(f, "GreatBallOfFire");

        ActivateDrsPart2Source(f, "QueensShotUnseen");
        DrsStatus(f, 55.0, 100, 2409u, 0, 8d, true); // Front weakpoint
        AfStart(f, 55.2, 22604u, actor: 23, total: 5f, point: c);
        f.Frame(56.0);
        BomberFinish(f, 60.2, actor: 23);
        DeactivateDrsPart2Source(f, "QueensShotUnseen");

        ActivateDrsPart2Source(f, "TurretsTour");
        f.Actors.Add(Cll1Fixture.Actor(47, 0x30D0u, c + new Vector3(0f, 0f, -15f)) with { Rotation = 0f });
        AfStart(f, 61.0, 22598u, actor: 23, total: 5f, point: c + new Vector3(0f, 0f, -15f), rot: 0f);
        f.Frame(62.0);
        BomberFinish(f, 66.0, actor: 23);
        f.Effect(66.5, 22600u, source: 47);
        f.Frame(67.0);
        f.Actors.RemoveAll(a => a.Id == 47);
        DeactivateDrsPart2Source(f, "TurretsTour");

        ActivateDrsPart2Source(f, "PawnOff");
        AfStart(f, 68.0, 22585u, actor: 22, total: 5f, point: c);
        AfStart(f, 68.1, 22586u, actor: 22, total: 5f, point: c + new Vector3(10f, 0f, 0f)); // PawnOffFake ignored
        f.Frame(69.0);
        BomberFinish(f, 73.0, actor: 22);
        DeactivateDrsPart2Source(f, "PawnOff");

        ActivateDrsPart2Source(f, "FieryPortent");
        ActivateDrsPart2Source(f, "IcyPortent");
        AfStart(f, 74.0, 22591u, actor: 22, total: 6f, point: c);
        f.Frame(75.0);
        BomberFinish(f, 80.0, actor: 22);
        DeactivateDrsPart2Source(f, "FieryPortent");
        DeactivateDrsPart2Source(f, "IcyPortent");

        // P2->P3: CoatOfArms + Fracture + GuardForbiddenTargets parity
        f.Change(22, a => a with { Hp = 1, Targetable = false });
        f.Change(23, a => a with { Hp = 1, Targetable = false });
        f.Frame(81.0);
        Check(f.Native.DrsPart2Phase == 3 && f.Native.DrsPart2Has("CoatOfArms"), "DRS4 P3 CoatOfArms");
        ActivateDrsPart2Source(f, "Fracture");
        f.Actors.Add(Cll1Fixture.Actor(48, 0x30C4u, c + new Vector3(0f, 0f, -5f)) with { Rotation = 0f }); // Ward
        f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, -10f) }); // Behind Ward
        AfStart(f, 82.0, 22559u, actor: 48, total: 4f, point: c + new Vector3(0f, 0f, -5f), rot: 0f);
        f.Frame(83.0);
        DrsStatus(f, 86.0, 48, 2274u, 0, 10d, true); // Active Back parry
        f.Frame(86.5);
        var parryComp = f.Source!.Components.OfType<BossMod.Components.DirectionalParry>().Single();
        var ai = new AIHints();
        foreach (var act in f.Source.WorldState.Actors)
            if (act.CharacterSpawnIndex is >= 0 and < AIHints.NumEnemies)
            {
                var enemy = new AIHints.Enemy(act, 0, false);
                ai.Enemies[act.CharacterSpawnIndex] = enemy;
                ai.PotentialTargets.Add(enemy);
            }
        parryComp.AddAIHints(0, f.Viewer!, default, ai);
        Check(ai.PotentialTargets.Where(t => t.Priority == -4).Select(t => t.Actor.InstanceID)
            .SequenceEqual(f.Native.Drs4ForbiddenTargets(f.NativeViewer!)), "DRS4 CoatOfArms ForbiddenTargets parity");

        AfStart(f, 87.0, 23445u, actor: 48, total: 3f, point: c); // Fracture
        f.Frame(88.0);
        BomberFinish(f, 90.0, actor: 48);
        f.Actors.RemoveAll(a => a.Id == 48);
    }

    // ==================== DRS6 TrinityAvowed ====================
    private static void Drs6ColdReset()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs6, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS6 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.DrsPart2Has("ArenaChanges") && f.Native.DrsPart2Has("AllegiantArsenal"), "DRS6 active with ArenaChanges+AllegiantArsenal");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS6 completes on death");
    }

    private static void Drs6FullTest()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs6);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS6 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");

        // ArenaChanges MapEffect shrink (0x11) + East/West border tests (0x12 / 0x13 / restore)
        AfMap(f, 1.0, 0x11, 0x00020001u);
        f.Frame(2.0);
        AfMap(f, 3.0, 0x12, 0x00020001u);
        f.Frame(4.0);
        AfMap(f, 5.0, 0x13, 0x00020001u);
        f.Frame(6.0);
        AfMap(f, 7.0, 0x13, 0x00080004u);
        f.Frame(8.0);

        // SinglePhase opening: WrathOfBozja (22862) -> GloryOfBozja (22863) -> 2x AllegiantArsenal (Sword 22917 + Staff 22919 -> BowSwordStaff)
        f.Change(101, a => a with { ClassJob = 19, Position = c + new Vector3(0f, 0f, 8f) });
        AfStart(f, 9.0, 22862u, actor: 1, total: 5f, point: c, target: 101);
        f.Frame(10.0);
        BomberFinish(f, 14.0, actor: 1);

        AfStart(f, 15.0, 22863u, actor: 1, total: 5f, point: c);
        f.Frame(16.0);
        BomberFinish(f, 20.0, actor: 1);

        AfStart(f, 21.0, 22917u, actor: 1, total: 3f, point: c);
        f.Frame(22.0);
        BomberFinish(f, 24.0, actor: 1);
        f.Effect(29.2, 22858u, source: 1); // InfernalSlash resolves AllegiantArsenal
        f.Frame(29.5);

        AfStart(f, 30.5, 22919u, actor: 1, total: 3f, point: c);
        f.Frame(31.5);
        BomberFinish(f, 33.5, actor: 1);
        f.Effect(38.7, 22860u, source: 1); // FuryOfBozja resolves AllegiantArsenal -> AppendDrs6Fork(BowSwordStaff)
        f.Frame(39.0);
        Check(f.Native.Drs6ArsenalOrder == Drs6ArsenalOrderKind.BowSwordStaff, $"DRS6 Arsenal order parity: {f.Native.Drs6ArsenalOrder}");

        // Bow1: AllegiantArsenal -> QuickMarchBow -> WrathOfBozjaBow -> FlamesOfBozja1 + QuickMarchBow1 -> ShimmeringShot1 -> GloryOfBozja
        AfStart(f, 40.0, 22918u, actor: 1, total: 3f, point: c);
        f.Frame(41.0);
        BomberFinish(f, 43.0, actor: 1);
        f.Effect(48.2, 22859u, source: 1);
        f.Frame(48.5);

        AfStart(f, 49.0, 23475u, actor: 1, total: 3f, point: c); // QuickMarchBow
        f.Frame(50.0);
        BomberFinish(f, 52.0, actor: 1);
        Check(f.Native.DrsPart2Has("FlamesOfBozja1") && f.Native.DrsPart2Has("QuickMarchBow1"), "DRS6 Bow1 FlamesOfBozja1 + QuickMarchBow1 active");

        AfStart(f, 53.0, 23477u, actor: 1, total: 5f, point: c, target: 101); // WrathOfBozjaBow
        f.Frame(54.0);
        BomberFinish(f, 58.0, actor: 1);

        DrsStatus(f, 58.5, 100, 2277u, 0, 30d, true); // Hot1
        DrsStatus(f, 58.7, 100, 2279u, 0, 30d, true); // Brand+1
        AfStart(f, 59.0, 22910u, actor: 1, total: 3f, point: c); // FlamesOfBozja visual
        f.Frame(60.0);
        BomberFinish(f, 62.0, actor: 1);
        AfStart(f, 62.5, 22841u, actor: 20, total: 5.5f, point: c + new Vector3(-20f, 0f, 0f), rot: MathF.PI * 0.5f); // Helper AOE
        DrsStatus(f, 63.0, 100, 1293u, 0, 4d, true); // ForwardMarch pending
        DrsStatus(f, 63.5, 100, 1257u, 1, 4d, true); // Active forced march
        f.Frame(64.0);
        DrsStatus(f, 67.6, 100, 1257u, 1, 0d, false);
        f.Effect(68.0, 22841u, source: 20);
        BomberFinish(f, 68.1, actor: 20);
        f.Frame(68.5);

        AfStart(f, 69.0, 23472u, actor: 1, total: 3f, point: c); // HotAndColdBow
        f.Frame(70.0);
        BomberFinish(f, 72.0, actor: 1);
        AfStart(f, 73.0, 22911u, actor: 1, total: 3f, point: c); // ShimmeringShot cast
        f.Frame(74.0);
        BomberFinish(f, 76.0, actor: 1);
        Check(f.Native.DrsPart2Has("ShimmeringShot1"), "DRS6 Bow1 ShimmeringShot1 active");
        AfMap(f, 76.5, 0x17, 0x00200010u); // WENormal pattern
        f.Actors.Add(Cll1Fixture.Actor(51, 0x30DDu, c + new Vector3(-20f, 0f, -20f)));
        f.Actors.Add(Cll1Fixture.Actor(52, 0x30DEu, c + new Vector3(-20f, 0f, -10f)));
        f.Actors.Add(Cll1Fixture.Actor(53, 0x30DFu, c + new Vector3(-20f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(54, 0x30E0u, c + new Vector3(-20f, 0f, 10f)));
        f.Frame(77.0);
        AfStart(f, 78.0, 22842u, actor: 51, total: 4f, point: c + new Vector3(0f, 0f, -20f));
        f.Frame(79.0);
        f.Effect(82.0, 22842u, source: 51);
        BomberFinish(f, 82.1, actor: 51);
        f.Actors.RemoveAll(a => a.Id is >= 51 and <= 54);
        f.Frame(83.0);

        AfStart(f, 84.0, 22863u, actor: 1, total: 5f, point: c); // Bow1 GloryOfBozja
        f.Frame(85.0);
        BomberFinish(f, 89.0, actor: 1);

        // Sword1: AllegiantArsenal -> HotAndColdSword -> UnwaveringApparition -> Disappear -> BladeOfEntropy x2 -> Reappear -> GloryOfBozja
        AfStart(f, 90.0, 22917u, actor: 1, total: 3f, point: c);
        f.Frame(91.0);
        BomberFinish(f, 93.0, actor: 1);
        f.Effect(98.2, 22858u, source: 1);
        f.Frame(98.5);
        AfStart(f, 99.0, 23471u, actor: 1, total: 3f, point: c);
        f.Frame(100.0);
        BomberFinish(f, 102.0, actor: 1);
        AfStart(f, 103.0, 23354u, actor: 1, total: 3f, point: c);
        f.Frame(104.0);
        BomberFinish(f, 106.0, actor: 1);
        f.Change(1, a => a with { Targetable = false, Position = c + new Vector3(-15f, 0f, 0f), Rotation = MathF.PI * 0.5f });
        f.Frame(107.0);
        AfStart(f, 108.0, 22854u, actor: 1, total: 10f, point: c + new Vector3(-15f, 0f, 0f), rot: MathF.PI * 0.5f);
        f.Frame(109.0);
        BomberFinish(f, 118.0, actor: 1);
        AfStart(f, 119.0, 22854u, actor: 1, total: 10f, point: c + new Vector3(-15f, 0f, 0f), rot: MathF.PI * 0.5f);
        f.Frame(120.0);
        BomberFinish(f, 129.0, actor: 1);
        f.Change(1, a => a with { Targetable = true, Position = c, Rotation = 0f });
        f.Frame(130.0);
        AfStart(f, 131.0, 22863u, actor: 1, total: 5f, point: c);
        f.Frame(132.0);
        BomberFinish(f, 136.0, actor: 1);

        // Staff1: AllegiantArsenal -> HotAndColdStaff -> QuickMarchStaff -> FreedomOfBozja -> ElementalImpact -> QuickMarchStaff1 + FreedomOfBozja1
        AfStart(f, 137.0, 22919u, actor: 1, total: 3f, point: c);
        f.Frame(138.0);
        BomberFinish(f, 140.0, actor: 1);
        f.Effect(145.2, 22860u, source: 1);
        f.Frame(145.5);
        AfStart(f, 146.0, 22907u, actor: 1, total: 3f, point: c);
        f.Frame(147.0);
        BomberFinish(f, 149.0, actor: 1);
        AfStart(f, 150.0, 22913u, actor: 1, total: 3f, point: c);
        f.Frame(151.0);
        BomberFinish(f, 153.0, actor: 1);
        AfStart(f, 154.0, 22908u, actor: 1, total: 3f, point: c);
        f.Frame(155.0);
        BomberFinish(f, 157.0, actor: 1);
        Check(f.Native.DrsPart2Has("ElementalImpact"), "DRS6 Staff1 ElementalImpact active");
        AfStart(f, 158.0, 22825u, actor: 20, total: 5f, point: c + new Vector3(-15f, 0f, -15f));
        f.Frame(159.0);
        f.Effect(163.0, 20308u, source: 20);
        BomberFinish(f, 163.1, actor: 20);

        f.Actors.Add(Cll1Fixture.Actor(55, 0x30E1u, c + new Vector3(-10f, 0f, -10f)));
        f.Actors.Add(Cll1Fixture.Actor(56, 0x30E3u, c + new Vector3(10f, 0f, 10f)));
        DrsStatus(f, 164.0, 100, 1293u, 0, 4d, true);
        DrsStatus(f, 164.5, 100, 1257u, 1, 4d, true);
        f.Frame(165.0);
        Check(f.Native.DrsPart2Has("FreedomOfBozja1") && f.Native.DrsPart2Has("QuickMarchStaff1"), "DRS6 Staff1 FreedomOfBozja1 + QuickMarchStaff1 active");
        DrsStatus(f, 168.6, 100, 1257u, 1, 0d, false);
        f.Effect(169.0, 22833u, source: 55);
        f.Frame(169.5);
        f.Actors.RemoveAll(a => a.Id is 55 or 56);

        // GleamingArrow spot-check
        ActivateDrsPart2Source(f, "GleamingArrow");
        AfStart(f, 170.0, 22861u, actor: 20, total: 4f, point: c, rot: 0f);
        f.Frame(171.0);
        BomberFinish(f, 174.0, actor: 20);
        DeactivateDrsPart2Source(f, "GleamingArrow");
    }

    // ==================== DRS8 Queen ====================
    private static void Drs8ColdReset()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs8, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS8 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.DrsPart2Phase == 0
            && f.Native.DrsPart2Has("ArenaChange") && !f.Native.DrsPart2Has("GodsSaveTheQueen"), "DRS8 P0 ArenaChange only");
        AfStart(f, 0.4, 23034u, actor: 1, total: 5f, point: f.Center);
        BomberFinish(f, 0.5, actor: 1);
        Check(f.Native.DrsPart2Phase == 1 && f.Native.DrsPart2Has("GodsSaveTheQueen") && f.Native.DrsPart2Has("ArenaChange"),
            "DRS8 P0->P1 transition GodsSaveTheQueen + keep ArenaChange");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.6);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS8 completes on death");
    }

    private static void Drs8FullTest()
    {
        using var f = DrsPart2Fixture(DrsPart2Catalog.Drs8);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS8 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");

        // ArenaChange (23415 + MapEffect 0x19 states 0x00020001 & 0x00200010)
        AfStart(f, 1.0, 23415u, actor: 1, total: 5f, point: c);
        f.Frame(2.0);
        BomberFinish(f, 6.0, actor: 1);
        AfMap(f, 6.1, 0x19, 0x00020001u);
        f.Frame(6.5);
        for (var x = c.X - 28f; x <= c.X + 28f; x += 5f)
            for (var z = c.Z - 28f; z <= c.Z + 28f; z += 5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS8 diamond bounds parity at {x},{z}");

        // QueensWill chess crosses & QueensEdict safespots + stun counter
        ActivateDrsPart2Source(f, "QueensWill");
        DrsStatus(f, 7.0, 21, 2056u, 0xE3, 10d, true); // 2 squares
        DrsStatus(f, 7.1, 22, 2056u, 0xE2, 10d, true); // 1 square
        DrsStatus(f, 7.2, 23, 2056u, 0xE4, 10d, true); // 3 squares
        DrsStatus(f, 7.3, 24, 2056u, 0xE2, 10d, true); // 1 square
        AfStart(f, 8.0, 23015u, actor: 21, total: 5f, point: c + new Vector3(-20f, 0f, 5f));
        f.Frame(9.0);
        BomberFinish(f, 13.0, actor: 21);
        DeactivateDrsPart2Source(f, "QueensWill");

        // NorthswainsGlow + WindsOfWeight + QueensShot + FieryIcyPortent + HeavensWrathAOE/KB + AboveBoard + MaelstromsBolt
        ActivateDrsPart2Source(f, "NorthswainsGlow");
        f.Actors.Add(Cll1Fixture.Actor(60, 0x3119u, c + new Vector3(10f, 0f, 10f)));
        AfStart(f, 14.0, 23028u, actor: 60, total: 5f, point: c + new Vector3(10f, 0f, 10f));
        f.Frame(15.0);
        BomberFinish(f, 19.0, actor: 60);
        f.Actors.RemoveAll(a => a.Id == 60);
        DeactivateDrsPart2Source(f, "NorthswainsGlow");

        ActivateDrsPart2Source(f, "WindsOfWeight");
        f.Actors.Add(Cll1Fixture.Actor(61, 0x311Au, c + new Vector3(-10f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(62, 0x3117u, c + new Vector3(10f, 0f, 0f)));
        AfTether(f, 20.0, 61, 0u, 100);
        AfTether(f, 20.1, 62, 0u, 101);
        DrsStatus(f, 20.2, 100, 2445u, 0, 10d, true);
        f.Frame(21.0);
        f.Effect(23.0, 23057u, source: 61);
        f.Frame(23.5);
        f.Actors.RemoveAll(a => a.Id is 61 or 62);
        DeactivateDrsPart2Source(f, "WindsOfWeight");

        ActivateDrsPart2Source(f, "QueensShot");
        DrsStatus(f, 24.0, 100, 2409u, 0, 8d, true);
        AfStart(f, 24.2, 23085u, actor: 23, total: 5f, point: c);
        f.Frame(25.0);
        BomberFinish(f, 29.2, actor: 23);
        DeactivateDrsPart2Source(f, "QueensShot");

        ActivateDrsPart2Source(f, "FieryIcyPortent");
        AfStart(f, 30.0, 23073u, actor: 1, total: 6f, point: c);
        f.Frame(31.0);
        BomberFinish(f, 36.0, actor: 1);
        DeactivateDrsPart2Source(f, "FieryIcyPortent");

        ActivateDrsPart2Source(f, "HeavensWrathAOE");
        ActivateDrsPart2Source(f, "HeavensWrathKnockback");
        AfStart(f, 37.0, 23031u, actor: 24, total: 5f, point: c, rot: 0f);
        f.Frame(38.0);
        BomberFinish(f, 42.0, actor: 24);
        DeactivateDrsPart2Source(f, "HeavensWrathAOE");
        DeactivateDrsPart2Source(f, "HeavensWrathKnockback");

        ActivateDrsPart2Source(f, "AboveBoard");
        f.Actors.Add(Cll1Fixture.Actor(63, 0x311Du, c + new Vector3(-5f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(64, 0x3116u, c + new Vector3(5f, 0f, 0f)));
        f.Frame(43.0);
        f.Effect(45.0, 23053u, source: 21);
        f.Frame(45.5);
        f.Actors.RemoveAll(a => a.Id is 63 or 64);
        DeactivateDrsPart2Source(f, "AboveBoard");

        ActivateDrsPart2Source(f, "MaelstromsBolt");
        f.Actors.Add(Cll1Fixture.Actor(65, 0x2FB0u, c + new Vector3(5f, 0f, 5f)));
        f.Actors.Add(Cll1Fixture.Actor(66, 0x1EB12Cu, c + new Vector3(-5f, 0f, -5f)));
        AfStart(f, 46.0, 21486u, actor: 1, total: 5f, point: c);
        f.Frame(47.0);
        Check(f.Native.Drs8MaelstromBallLightnings().Count() == 1 && f.Native.Drs8MaelstromDomes().Count() == 1, "DRS8 MaelstromsBolt objects");
        BomberFinish(f, 51.0, actor: 1);
        f.Actors.RemoveAll(a => a.Id is 65 or 66);
        DeactivateDrsPart2Source(f, "MaelstromsBolt");

        // Square ArenaChange + OptimalOffensive + OptimalOffensiveKnockback + UnluckyLotAetherialSphere + JudgmentBlade + PawnOff + OptimalPlay + TurretsTour + TurretsTourUnseen + QueensEdict
        AfMap(f, 52.0, 0x19, 0x00200010u);
        f.Frame(52.5);
        for (var x = c.X - 28f; x <= c.X + 28f; x += 5f)
            for (var z = c.Z - 28f; z <= c.Z + 28f; z += 5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS8 square bounds parity at {x},{z}");

        ActivateDrsPart2Source(f, "OptimalOffensive");
        ActivateDrsPart2Source(f, "OptimalOffensiveKnockback");
        ActivateDrsPart2Source(f, "UnluckyLotAetherialSphere");
        AfStart(f, 53.0, 23043u, actor: 24, total: 5f, point: c + new Vector3(0f, 0f, 10f));
        AfStart(f, 53.1, 23044u, actor: 20, total: 5f, point: c);
        AfStart(f, 53.2, 23045u, actor: 21, total: 5f, point: c + new Vector3(-8f, 0f, -8f));
        f.Frame(54.0);
        BomberFinish(f, 58.0, actor: 24);
        BomberFinish(f, 58.1, actor: 20);
        BomberFinish(f, 58.2, actor: 21);
        f.Effect(58.5, 23046u, source: 21);
        f.Frame(58.6);
        DeactivateDrsPart2Source(f, "OptimalOffensive");
        DeactivateDrsPart2Source(f, "OptimalOffensiveKnockback");
        DeactivateDrsPart2Source(f, "UnluckyLotAetherialSphere");

        ActivateDrsPart2Source(f, "JudgmentBlade");
        AfStart(f, 59.0, 23428u, actor: 1, total: 5f, point: c, rot: 0f);
        f.Frame(60.0);
        BomberFinish(f, 64.0, actor: 1);
        DeactivateDrsPart2Source(f, "JudgmentBlade");

        ActivateDrsPart2Source(f, "PawnOff");
        AfStart(f, 65.0, 23069u, actor: 22, total: 5f, point: c);
        f.Frame(66.0);
        BomberFinish(f, 70.0, actor: 22);
        DeactivateDrsPart2Source(f, "PawnOff");

        ActivateDrsPart2Source(f, "OptimalPlaySword");
        ActivateDrsPart2Source(f, "OptimalPlayShield");
        ActivateDrsPart2Source(f, "OptimalPlayCone");
        AfStart(f, 71.0, 23040u, actor: 24, total: 5f, point: c);
        AfStart(f, 71.1, 23041u, actor: 21, total: 5f, point: c, rot: 0f);
        f.Frame(72.0);
        BomberFinish(f, 76.0, actor: 24);
        BomberFinish(f, 76.1, actor: 21);
        DeactivateDrsPart2Source(f, "OptimalPlaySword");
        DeactivateDrsPart2Source(f, "OptimalPlayShield");
        DeactivateDrsPart2Source(f, "OptimalPlayCone");

        ActivateDrsPart2Source(f, "TurretsTour");
        f.Actors.Add(Cll1Fixture.Actor(67, 0x311Fu, c + new Vector3(0f, 0f, -15f)) with { Rotation = 0f });
        AfStart(f, 77.0, 23080u, actor: 23, total: 5f, point: c + new Vector3(0f, 0f, -15f), rot: 0f);
        f.Frame(78.0);
        BomberFinish(f, 82.0, actor: 23);
        f.Effect(82.5, 23081u, source: 67);
        f.Frame(83.0);
        f.Actors.RemoveAll(a => a.Id == 67);
        DeactivateDrsPart2Source(f, "TurretsTour");

        ActivateDrsPart2Source(f, "TurretsTourUnseen");
        DrsStatus(f, 84.0, 100, 2409u, 0, 8d, true);
        AfStart(f, 84.2, 23087u, actor: 23, total: 5f, point: c, rot: 0f);
        f.Frame(85.0);
        BomberFinish(f, 89.2, actor: 23);
        DeactivateDrsPart2Source(f, "TurretsTourUnseen");

        ActivateDrsPart2Source(f, "QueensEdict");
        DrsStatus(f, 90.0, 24, 2056u, 0xE2, 10d, true);
        DrsStatus(f, 90.1, 21, 2056u, 0xE3, 10d, true);
        DrsStatus(f, 90.2, 22, 2056u, 0xE2, 10d, true);
        DrsStatus(f, 90.3, 23, 2056u, 0xE4, 10d, true);
        AfMap(f, 90.4, 0x1D, 0x00020001u);
        DrsStatus(f, 90.5, 100, 2475u, 0, 10d, true);
        DrsStatus(f, 90.6, 100, 2478u, 0, 10d, true);
        DrsStatus(f, 91.0, 100, 149u, 0, 3d, true);
        f.Frame(91.5);
        Check(f.Native.Drs8NumStuns == 1 && f.Native.Drs8ChessMoves(f.NativeViewer!, DrsPart2Catalog.Drs8.Rules.Single(r => r.Component == "QueensEdict")).Any(),
            "DRS8 QueensEdict stun & chess safespots");
        DeactivateDrsPart2Source(f, "QueensEdict");
    }
}
