using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunDawntrailExtremeP3(Action<string, Action> run)
    {
        run("DawntrailExtremeP3 Lumina client CFC BNpcName and Action CastTime verification", DawntrailExtremeP3Client);
        run("DawntrailExtremeP3 Ex5Necron shockwave coldgrip memento aether grandcross prisons mass parity", Ex5NecronFullTest);
        run("DawntrailExtremeP3 Ex5Necron cold activation phases wipe and reset", Ex5NecronColdReset);
        run("DawntrailExtremeP3 Ex7Doomtrain car arenas safewalls overdraught plasma electray parity", Ex7DoomtrainFullTest);
        run("DawntrailExtremeP3 Ex7Doomtrain cold activation aether transition and wipe reset", Ex7DoomtrainColdReset);
        run("DawntrailExtremeP3 Ex8Enuo wildcharge vacuum deepfreeze gaze adds hunts parity", Ex8EnuoFullTest);
        run("DawntrailExtremeP3 Ex8Enuo cold activation adds p2 transitions and wipe reset", Ex8EnuoColdReset);
    }

    private static void DawntrailExtremeP3Client()
    {
        Initialize();
        var cfc1062 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1062);
        var cfc1077 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1077);
        var cfc1116 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1116);
        Check(cfc1062.HasValue && cfc1062.Value.TerritoryType.RowId == 1296, "Lumina CFC 1062 -> Territory 1296");
        Check(cfc1077.HasValue && cfc1077.Value.TerritoryType.RowId == 1308, "Lumina CFC 1077 -> Territory 1308");
        Check(cfc1116.HasValue && cfc1116.Value.TerritoryType.RowId == 1362, "Lumina CFC 1116 -> Territory 1362");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14093) is { } n5 && !string.IsNullOrEmpty(n5.Singular.ToString()), "Lumina BNpcName 14093 Ex5Necron");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14284) is { } n7 && !string.IsNullOrEmpty(n7.Singular.ToString()), "Lumina BNpcName 14284 Ex7Doomtrain");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14749) is { } n8 && !string.IsNullOrEmpty(n8.Singular.ToString()), "Lumina BNpcName 14749 Ex8Enuo");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            // Ex5Necron
            [44592u] = 10, [44553u] = 10, [44554u] = 10, [44591u] = 7,
            // Ex7Doomtrain
            [45663u] = 10, [45664u] = 10, [45677u] = 10, [45648u] = 10,
            [45700u] = 10, [45702u] = 10, [45701u] = 10, [47527u] = 10,
            // Ex8Enuo
            [49975u] = 10, [49973u] = 10, [50040u] = 10, [50032u] = 10,
            [50002u] = 10, [49994u] = 10, [50033u] = 10, [50043u] = 10,
            [50036u] = 10, [50022u] = 10, [50024u] = 10, [49976u] = 10,
            [50045u] = 10, [49992u] = 10, [50020u] = 10,
        };
        foreach (var (aid, extra) in expectedExtra)
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid) is { } r && r.ExtraCastTime100ms == extra,
                $"Lumina Action {aid} ExtraCastTime100ms == {extra}");

        foreach (var def in new[] { DawntrailExtremeCatalog.Ex5Necron, DawntrailExtremeCatalog.Ex7Doomtrain, DawntrailExtremeCatalog.Ex8Enuo })
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        }
    }

    private static void DtExDirector3(CastrumFixture f, double at, uint command, uint param1 = 0, uint param2 = 0)
        => f.Frame(at, packet: new MechanicEventDirectorUpdate(0, command, param1, param2, 0, 0),
            native: () => f.Region.Director(command, param1, param2));

    private static void DtExModelState(CastrumFixture f, double at, ulong actorId, byte modelState, byte anim1 = 0)
    {
        var idx = f.Actors.FindIndex(a => a.Id == actorId);
        var current = f.Actors[idx];
        var next = current with { ModelState = modelState, AnimationState1 = anim1 };
        f.Actors[idx] = next;
        f.Frame(at, compare: true);
    }

    // ==================== Ex5Necron ====================
    private static void Ex5NecronColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex5Necron, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex5Necron inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.EndwalkerExtremePhase == 0, "Ex5Necron active in P0");

        // Director 0x8000000C with param2==0 transitions P0 -> P1 (Intermission)
        DtExDirector3(f, 0.4, 0x8000000Cu, 1, 0);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1,
            "Ex5Necron transitioned to Intermission on 0x8000000C/param2=0");

        // Trigger Doom + targetable boss -> P2 (Phase3) keeping KeepOnPhaseChange Prisons
        ActivateEwExSource(f, "Prisons");
        EwExStatus(f, 0.5, 100u, 4683u, 0, 40f, true);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source.StateMachine.ActivePhaseIndex == 2
            && f.Native.EwExHas("Prisons"), "Ex5Necron transitioned to Phase3 keeping Prisons");

        // Director 0x80000029 Wipe terminates active fight without waiting for boss death
        DtExDirector3(f, 0.8, 0x80000029u);
        Check(!f.Native.Active && f.Source?.StateMachine.ActiveState == null, "Ex5Necron Wipe 0x80000029 deactivates both");

        // Full reset + re-pull
        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.1, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x490Bu, f.Center) with { InCombat = true });
        f.Frame(1.3);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Native.DtEx5IsDefaultArena, "Ex5Necron re-pulls cleanly after wipe");
    }

    private static void Ex5NecronFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex5Necron);
        f.Change(100u, a => a with { ClassJob = 19, Position = f.Center + new Vector3(0f, 0f, 5f) });
        f.Change(101u, a => a with { ClassJob = 21, Position = f.Center + new Vector3(4f, 0f, 5f) });
        f.Change(102u, a => a with { ClassJob = 24, Position = f.Center + new Vector3(-4f, 0f, 5f) });
        f.Frame(0.1);

        // 1. BlueShockwave TankSwap + Pass aggro / Provoke
        ActivateEwExSource(f, "BlueShockwave");
        f.Change(1, a => a with { TargetId = 100u, Cast = f.Spell(44592u, 0.2, 7f, f.Center, 1u) });
        f.Frame(0.3);
        f.EffectAt(0.4, 44593u, 20u, 100u, f.Center); // first hit
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Pass aggro!"), "Ex5Necron BlueShockwave Pass aggro hint");
        f.Change(1, a => a with { TargetId = 101u, Cast = null });
        f.Frame(0.5);
        f.EffectAt(0.6, 44593u, 20u, 101u, f.Center);
        DeactivateEwExSource(f, "BlueShockwave");

        // 2. FearOfDeath + FearOfDeathAOE + ChokingGraspBait1 + ChokingGraspBait2 + TheEndsEmbrace
        ActivateEwExSource(f, "FearOfDeath");
        ActivateEwExSource(f, "FearOfDeathAOE");
        ActivateEwExSource(f, "ChokingGraspBait1");
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x490Cu, f.Center + new Vector3(2f, 0f, 8f)));
        f.Change(1, a => a with { Cast = f.Spell(44550u, 0.7, 5f, f.Center, 1u) });
        f.Frame(0.8);
        f.Change(1, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = f.Spell(44551u, 0.9, 3f, f.Center + new Vector3(2f, 0f, 8f), 20u) });
        f.Frame(1.0);
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(1.1, 44552u, 30u, 0u, f.Center);
        DeactivateEwExSource(f, "FearOfDeath");
        DeactivateEwExSource(f, "FearOfDeathAOE");
        DeactivateEwExSource(f, "ChokingGraspBait1");

        ActivateEwExSource(f, "TheEndsEmbrace");
        DtExIcon(f, 1.2, 614u, 100u, 100u);
        f.EffectAt(1.3, 44598u, 20u, 100u, f.Center);
        DeactivateEwExSource(f, "TheEndsEmbrace");

        ActivateEwExSource(f, "ChokingGraspBait2");
        DtExModelState(f, 1.4, 30u, 0, 1);
        f.Change(30u, a => a with { Cast = f.Spell(44567u, 1.5, 3f, f.Center + new Vector3(2f, 0f, 8f), 30u) });
        f.Frame(1.6);
        f.Change(30u, a => a with { Cast = null });
        DeactivateEwExSource(f, "ChokingGraspBait2");
        f.Actors.RemoveAll(a => a.Id == 30u);

        // 3. ColdGripExistentialDread
        ActivateEwExSource(f, "ColdGripExistentialDread");
        f.Change(20u, a => a with { Cast = f.Spell(44612u, 1.7, 6f, f.Center, 20u) });
        f.Change(1, a => a with { Cast = f.Spell(44553u, 1.7, 6f, f.Center, 1u) });
        f.Frame(1.8);
        f.Change(20u, a => a with { Cast = null });
        f.Change(1, a => a with { Cast = null });
        f.Frame(1.9);
        DeactivateEwExSource(f, "ColdGripExistentialDread");

        // 4. MementoMori (SplitArena) + SmiteOfGloom + ChokingGraspMM
        ActivateEwExSource(f, "SmiteOfGloom");
        ActivateEwExSource(f, "ChokingGraspMM");
        ActivateEwExSource(f, "MementoMori");
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x490Cu, f.Center + new Vector3(-10f, 0f, 5f)));
        f.Change(1, a => a with { Cast = f.Spell(44566u, 2.0, 5f, f.Center, 1u) });
        f.Frame(2.1);
        f.Change(1, a => a with { Cast = null });
        AfMap(f, 2.2, 0x18, 0x00020001u);
        f.EffectAt(2.3, 44602u, 20u, 100u, f.Center);
        AfMap(f, 2.4, 0x18, 0x00080004u);
        DeactivateEwExSource(f, "SmiteOfGloom");
        DeactivateEwExSource(f, "ChokingGraspMM");
        DeactivateEwExSource(f, "MementoMori");
        f.Actors.RemoveAll(a => a.Id == 31u);

        // 5. Aetherblight + RelentlessReaping ModelState rotation + InvertedCircle hint
        ActivateEwExSource(f, "Shockwave");
        ActivateEwExSource(f, "Aetherblight");
        f.Change(1, a => a with { Cast = f.Spell(44564u, 2.5, 15f, f.Center, 1u) });
        f.Frame(2.6);
        DtExIcon(f, 2.7, 604u, 1u, 1u); // Out
        DtExIcon(f, 2.8, 605u, 1u, 1u); // In (donut) -> at index 1!
        DtExIcon(f, 2.9, 606u, 1u, 1u); // Middle
        DtExIcon(f, 3.0, 607u, 1u, 1u); // Sides
        DtExModelState(f, 3.1, 1u, 147); // Rotate index 1 -> [In, Middle, Sides, Out] -> wait rotate to [Out, In, ...] for 21 or [Middle, Sides, Out, In]
        f.Change(1, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = f.Spell(45184u, 3.2, 1f, f.Center, 20u) });
        f.Frame(3.3);
        f.Change(20u, a => a with { Cast = null });
        DtExModelState(f, 3.4, 1u, 21); // reset ModelState cleanly
        DeactivateEwExSource(f, "Aetherblight");
        DeactivateEwExSource(f, "Shockwave");

        // 6. GrandCross: CircleArena (Director 0x8000000D/2) + AzureAether1/2 tethers + Shock + NeutronRing
        ActivateEwExSource(f, "GrandCross");
        ActivateEwExSource(f, "GrandCrossArenaChange");
        ActivateEwExSource(f, "GrandCrossRect");
        f.Change(20u, a => a with { Cast = f.Spell(44604u, 3.5, 7f, f.Center, 20u) });
        f.Frame(3.6);
        DtExDirector3(f, 3.7, 0x8000000Du, 0x2u);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "GrandCrossArenaChange");
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x4949u, f.Center + new Vector3(15f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(41u, 0x4914u, f.Center + new Vector3(-15f, 0f, 0f)));
        AfTether(f, 3.8, 40u, 1u, 1u);
        AfTether(f, 3.9, 41u, 1u, 1u);
        ActivateEwExSource(f, "GrandCrossSpread");
        ActivateEwExSource(f, "Shock");
        DtExIcon(f, 4.0, 611u, 100u, 100u);
        f.Change(20u, a => a with { Cast = f.Spell(44573u, 4.1, 5f, f.Center, 20u) });
        f.Frame(4.2);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "GrandCross");
        DeactivateEwExSource(f, "GrandCrossRect");
        DeactivateEwExSource(f, "GrandCrossSpread");
        DeactivateEwExSource(f, "Shock");

        // 7. LimitBreakAdds tank priority + DarknessOfEternity + Prisons teleporters + Slow hints-only
        ActivateEwExSource(f, "LimitBreakAdds");
        f.Actors.Add(Cll1Fixture.Actor(50u, 0x4912u, f.Center + new Vector3(5f, 0f, 5f)) with { InCombat = true });
        f.Actors.Add(Cll1Fixture.Actor(51u, 0x4911u, f.Center + new Vector3(-5f, 0f, 5f)) with { InCombat = true });
        f.Frame(4.3);
        Check(f.Native.DtEx5TargetPriority(f.NativeViewer, f.Native.Actors[50u].Actor) == 1
            && f.Native.DtEx5TargetPriority(f.NativeViewer, f.Native.Actors[51u].Actor) == 0,
            "Ex5Necron LimitBreakAdds Tank prioritizes BeckoningHands");
        DeactivateEwExSource(f, "LimitBreakAdds");

        ActivateEwExSource(f, "Prisons");
        ActivateEwExSource(f, "SpreadingFearEnrage");
        ActivateEwExSource(f, "SpreadingFearInterrupt");
        ActivateEwExSource(f, "Slow");
        f.Actors.Add(Cll1Fixture.Actor(52u, 0x490Fu, new(100f, -150f, -100f)) with { Cast = f.Spell(44586u, 4.4, 5f, new(100f, -150f, -100f), 100u) });
        f.Change(100u, a => a with { Position = new(100f, -150f, -100f) });
        AfMap(f, 4.45, 0x00, 0x00020001u); // activate Prison 0 teleporters
        EwExStatus(f, 4.5, 100u, 3464u, 0, 15f, true); // Slow debuff -> hints only!
        f.Frame(4.6);
        Check(f.Native.NativeTeleporters(f.NativeViewer).Length == 3 && f.Native.DtEx5SampleRadius == 17.5f,
            "Ex5Necron Prisons switches viewer to Prison 0 bounds and publishes 3 teleporters");
        Check(f.Native.EndwalkerExtremeInterruptTargets().Any(a => a.Actor.Id == 52u),
            "Ex5Necron SpreadingFearInterrupt surfaces IcyHands5 interrupt target");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "You were slowed! Get cleansed fast."),
            "Ex5Necron Slow emits CleansableDebuff hint without auto-Esuna");
        f.Change(100u, a => a with { Position = f.Center + new Vector3(0f, 0f, 5f) });
        f.Change(52u, a => a with { Cast = null });
        EwExStatus(f, 4.7, 100u, 3464u, 0, 0f, false);
        f.Frame(4.8);
        DeactivateEwExSource(f, "Prisons");
        DeactivateEwExSource(f, "SpreadingFearEnrage");
        DeactivateEwExSource(f, "SpreadingFearInterrupt");
        DeactivateEwExSource(f, "Slow");

        // 8. Invitation + MassMacabre (MagicVulnerabilityUp + MacabreMark + MapEffect towers)
        ActivateEwExSource(f, "Invitation");
        f.Actors.Add(Cll1Fixture.Actor(60u, 0x49DDu, f.Center + new Vector3(-8f, 0f, -10f)));
        AfTether(f, 4.9, 60u, 1u, 1u);
        DeactivateEwExSource(f, "Invitation");

        ActivateEwExSource(f, "MassMacabre");
        f.Change(1, a => a with { Cast = f.Spell(44595u, 5.0, 4f, f.Center, 1u) });
        f.Frame(5.1);
        AfMap(f, 5.2, 0x1A, 0x00020001u);
        EwExStatus(f, 5.3, 100u, 2941u, 0, 10f, true);
        f.EffectAt(5.4, 44819u, 20u, 100u, new(100f, 0f, 94f), 100u);
        f.Change(1, a => a with { Cast = null });
        DeactivateEwExSource(f, "MassMacabre");
    }

    // ==================== Ex7Doomtrain ====================
    private static void Ex7DoomtrainColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex7Doomtrain, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex7Doomtrain inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex7Doomtrain active in SinglePhase");

        // Verify exact AdjustForHitboxInwards (-0.5f) hole bounds match ArenaBoundsCustom
        for (var x = 88f; x <= 112f; x += 1.3f)
            for (var z = 84f; z <= 116f; z += 1.3f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Ex7Doomtrain Car1 AdjustForHitboxInwards parity at ({x:R},{z:R})");

        // Upstream DeathPhase exits SinglePhase as soon as OID.Aether spawns
        f.Actors.Add(Cll1Fixture.Actor(200u, 0x4A3Au, new(-400f, 0f, -400f)));
        f.Frame(0.4);
        Check(!f.Native.Active && f.Source?.StateMachine.ActiveState == null,
            "Ex7Doomtrain SinglePhase exits on OID.Aether spawn matching upstream");

        f.Frame(0.6, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        f.Actors.RemoveAll(a => a.Id is 1 or 200u);
        f.Frame(0.7, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x4A37u, f.Center) with { InCombat = true });
        f.Frame(0.9);
        Check(f.Native.Active && f.Native.Center == f.Center, "Ex7Doomtrain re-pulls on Car1 after wipe");
    }

    private static void Ex7DoomtrainFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex7Doomtrain);
        f.Change(100u, a => a with { ClassJob = 19, HitboxRadius = 0.5f, Position = new(102f, 0f, 102f) });
        f.Change(101u, a => a with { ClassJob = 24, HitboxRadius = 0.5f, Position = new(96f, 0f, 102f) });
        f.Frame(0.1);

        // 1. Car 1: DeadMansOverdraught + DeadMansExpress SafeWalls + PlasmaBeam + DeadMansWindpipe + DeadMansBlastpipe
        ActivateEwExSource(f, "ArenaChanges");
        ActivateEwExSource(f, "DeadMansOverdraught");
        f.Change(1, a => a with { Cast = f.Spell(45664u, 0.2, 5f, f.Center, 1u) }); // Stack
        f.Frame(0.3);
        f.Change(1, a => a with { Cast = null });

        ActivateEwExSource(f, "DeadMansExpress");
        ActivateEwExSource(f, "PlasmaBeam");
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x4A38u, new(97.5f, 0f, 86f)) with { Rotation = 0f });
        f.Change(1, a => a with { Cast = f.Spell(45670u, 0.4, 6f, new(100f, 0f, 80f), 1u) with { Rotation = 0f } });
        f.Frame(0.5);
        f.Change(1, a => a with { Cast = null });
        DeactivateEwExSource(f, "DeadMansExpress");
        f.EffectAt(0.6, 45676u, 20u, 100u, f.Center);
        f.Change(30u, a => a with { Cast = f.Spell(45671u, 0.65, 1f, new(97.5f, 0f, 86f), 30u) });
        f.Frame(0.7);
        f.Change(30u, a => a with { Cast = null });
        DeactivateEwExSource(f, "PlasmaBeam");
        f.Actors.RemoveAll(a => a.Id == 30u);

        ActivateEwExSource(f, "DeadMansBlastpipe");
        ActivateEwExSource(f, "DeadMansWindpipe");
        f.Change(100u, a => a with { Position = new(102f, 0f, 92f) }); // in blastpipe zone when pulled backward
        f.Change(20u, a => a with { Cast = f.Spell(45696u, 0.8, 7f, new(100f, 0f, 85f), 20u) with { Rotation = 0f } });
        f.Frame(0.9);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "DeadMansWindpipe");
        f.Change(20u, a => a with { Cast = f.Spell(45679u, 1.0, 3f, new(99.992f, 0f, 84.978f), 20u) with { Rotation = MathF.PI * 0.5f } });
        f.Frame(1.1);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "DeadMansBlastpipe");
        DeactivateEwExSource(f, "DeadMansOverdraught");

        // 2. Car 2 ArenaChanges (MapEffect 0x04 / 0x00020001) + AdjustForHitboxInwards + Car 2 X-length PlasmaBeam + Electray + LightningBurst
        AfMap(f, 1.2, 0x04, 0x00020001u);
        for (var x = 88f; x <= 112f; x += 2.3f)
            for (var z = 134f; z <= 166f; z += 2.3f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Ex7Doomtrain Car2 AdjustForHitboxInwards parity at ({x:R},{z:R})");

        f.Change(100u, a => a with { Position = new(101f, 0f, 152f) });
        ActivateEwExSource(f, "PlasmaBeam");
        ActivateEwExSource(f, "DeadMansExpress");
        ActivateEwExSource(f, "DeadMansBlastpipe");
        ActivateEwExSource(f, "DeadMansWindpipe");
        ActivateEwExSource(f, "LightningBurst");
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x4A38u, new(92.5f, 0f, 136f))); // Medium on Car 2
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x4A38u, new(107.5f, 0f, 136f))); // Short on Car 2
        DtExIcon(f, 1.3, 343u, 100u, 100u);
        f.Change(1, a => a with { Cast = f.Spell(45670u, 1.35, 6f, new(100f, 0f, 135f), 1u) with { Rotation = 0f } });
        f.Change(20u, a => a with { Cast = f.Spell(45696u, 1.35, 7f, new(100f, 0f, 135f), 20u) with { Rotation = 0f } });
        f.Frame(1.4);
        f.Change(1, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(1.5, 45715u, 20u, 100u, f.Center);
        DeactivateEwExSource(f, "PlasmaBeam");
        DeactivateEwExSource(f, "DeadMansExpress");
        DeactivateEwExSource(f, "DeadMansBlastpipe");
        DeactivateEwExSource(f, "DeadMansWindpipe");
        DeactivateEwExSource(f, "LightningBurst");
        f.Actors.RemoveAll(a => a.Id is 31u or 32u);

        // 3. Car 3 ArenaChanges (MapEffect 0x05 / 0x00020001) + Intermission components (using GhostTrain without Aether so DeathPhase stays open)
        AfMap(f, 1.6, 0x05, 0x00020001u);
        Check(f.Native.Center == new Vector3(100f, 0f, 200f) && f.Native.SampleRadius == 14.5f, "Ex7Doomtrain Car 3 arena switched");

        ActivateEwExSource(f, "AetherocharAetherosote");
        ActivateEwExSource(f, "AetherialRay");
        ActivateEwExSource(f, "RunawayTrain");
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x4B81u, new(-400f, 0f, -420f)));
        DtExIcon(f, 1.7, 637u, 101u, 101u); // stack on healers
        DtExIcon(f, 1.75, 412u, 100u, 100u); // AetherialRay from GhostTrain
        f.EffectAt(1.8, 45698u, 20u, 101u, new(-400f, 0f, -400f));
        f.EffectAt(1.85, 45693u, 20u, 100u, new(-400f, 0f, -400f));
        DeactivateEwExSource(f, "AetherocharAetherosote");
        DeactivateEwExSource(f, "AetherialRay");
        DeactivateEwExSource(f, "RunawayTrain");
        DeactivateEwExSource(f, "ArenaChanges");
    }

    // ==================== Ex8Enuo ====================
    private static void Ex8EnuoColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex8Enuo, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex8Enuo inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.EndwalkerExtremePhase == 0, "Ex8Enuo active in P0");

        // P0 -> P2 (Adds) on AllForNaught 50010u cast
        f.Change(1, a => a with { Cast = f.Spell(50010u, 0.3, 5f, f.Center, 1u) });
        f.Frame(0.4);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source.StateMachine.ActivePhaseIndex == 1 && f.Source.StateMachine.ActivePhase?.Name == "Adds"
            && f.Native.EwExHas("LoomingShadowAdd"), "Ex8Enuo transitioned to AddsPhase with 14 components");

        // P2 -> P3 (LightlessWorldCastbar 50029u)
        f.Change(1, a => a with { Cast = f.Spell(50029u, 0.5, 10f, f.Center, 1u) });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 3 && f.Source.StateMachine.ActivePhaseIndex == 2 && f.Source.StateMachine.ActivePhase?.Name == "P2"
            && f.Native.EwExHas("LightlessWorld"), "Ex8Enuo transitioned to P2 LightlessWorld");

        // Wipe reset restores phase 0 & radius 20
        f.Frame(0.8, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Native.SampleRadius == 20f, "Ex8Enuo wipe resets phase and arena");

        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(0.9, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x4DC1u, f.Center) with { InCombat = true });
        f.Frame(1.1);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Ex8Enuo re-pulls cleanly after wipe");
    }

    private static void Ex8EnuoFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex8Enuo);
        f.Change(100u, a => a with { ClassJob = 19, Position = f.Center + new Vector3(0f, 0f, 6f) });
        f.Change(101u, a => a with { ClassJob = 24, Position = f.Center + new Vector3(0f, 0f, 10f) });
        f.Change(102u, a => a with { ClassJob = 22, Position = f.Center + new Vector3(0f, 0f, 14f) });
        f.Frame(0.1);

        // 1. NaughtGrowsWildCharge (Single 702 + Double 701 InverseWildCharge)
        ActivateEwExSource(f, "NaughtGrowsWildCharge");
        DtExIcon(f, 0.2, 702u, 1u, 101u);
        f.EffectAt(0.3, 49984u, 20u, 101u, f.Center);
        DtExIcon(f, 0.4, 701u, 1u, 1u);
        f.EffectAt(0.5, 49983u, 20u, 101u, f.Center);
        DeactivateEwExSource(f, "NaughtGrowsWildCharge");

        // 2. MeltdownWait (Stay2) + DeepFreeze (Move) + DenseAiryEmptiness + GazeOfTheVoidSoaks
        ActivateEwExSource(f, "MeltdownWait");
        ActivateEwExSource(f, "DeepFreeze");
        EwExStatus(f, 0.6, 100u, 4562u, 0, 6f, true);
        f.Change(20u, a => a with { Cast = f.Spell(50044u, 0.65, 6f, f.Center, 100u) });
        f.Frame(0.7);
        Check(f.Native.DtEx8SpecialMode(f.NativeViewer)?.Mode is "NoMovement" or "Freezing", "Ex8Enuo SpecialMode active");
        EwExStatus(f, 0.75, 100u, 4562u, 0, 0f, false);
        f.Change(20u, a => a with { Cast = null });
        EwExStatus(f, 0.8, 100u, 3523u, 0, 5f, true);
        f.Frame(0.85);
        EwExStatus(f, 0.9, 100u, 3523u, 0, 0f, false);
        DeactivateEwExSource(f, "MeltdownWait");
        DeactivateEwExSource(f, "DeepFreeze");

        ActivateEwExSource(f, "DenseAiryEmptiness");
        f.Change(1, a => a with { Cast = f.Spell(50032u, 1.0, 5f, f.Center, 1u) });
        f.Frame(1.1);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(1.2, 50035u, 20u, 0u, f.Center);
        DeactivateEwExSource(f, "DenseAiryEmptiness");

        ActivateEwExSource(f, "GazeOfTheVoidSoaks");
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x4DC5u, f.Center + new Vector3(5f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x4DC6u, f.Center + new Vector3(-5f, 0f, 0f)));
        f.Frame(1.3);
        DeactivateEwExSource(f, "GazeOfTheVoidSoaks");
        f.Actors.RemoveAll(a => a.Id is 30u or 31u);

        // 3. VacuumAOE (LastFrameMovement filter) + VacuumArc1/2/3 (DonutSector SDF)
        ActivateEwExSource(f, "VacuumAOE");
        ActivateEwExSource(f, "VacuumArc1");
        ActivateEwExSource(f, "VacuumArc2");
        ActivateEwExSource(f, "VacuumArc3");
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x4DC4u, f.Center + new Vector3(12f, 0f, 0f)) with { RenderFlags = 0 });
        f.Frame(1.4); // moved on spawn/step if changed -> wait, frame 1.4 has LastFrameMovement == 0!
        f.Change(40u, a => a with { Position = f.Center + new Vector3(14f, 0f, 0f) });
        f.Frame(1.5); // moved this frame -> filtered out!
        f.Frame(1.6); // stationary this frame -> active!
        f.Change(20u, a => a with { Cast = f.Spell(49999u, 1.65, 4f, f.Center, 20u) with { Rotation = 0.5f } });
        f.Frame(1.7);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "VacuumAOE");
        DeactivateEwExSource(f, "VacuumArc1");
        DeactivateEwExSource(f, "VacuumArc2");
        DeactivateEwExSource(f, "VacuumArc3");
        f.Actors.RemoveAll(a => a.Id == 40u);

        // 4. AddsPhase: ArenaChanges 40->20, LoomingEmptinessKB, EmptyShadowTower+VoidalTurbulanceCone, DemonEye Gaze, DrainTouch Interrupt, CurseoftheFlesh Hints-only
        ActivateEwExSource(f, "ArenaChanges");
        ActivateEwExSource(f, "BeaconAdd");
        ActivateEwExSource(f, "LoomingEmptinessKB");
        ActivateEwExSource(f, "EmptyShadowTower");
        ActivateEwExSource(f, "VoidalTurbulanceCone");
        ActivateEwExSource(f, "DemonEye");
        ActivateEwExSource(f, "DrainTouch");
        ActivateEwExSource(f, "CurseoftheFlesh");
        f.Actors.Add(Cll1Fixture.Actor(50u, 0x4DC7u, f.Center + new Vector3(0f, 0f, -12f)) with { InCombat = true });
        f.Actors.Add(Cll1Fixture.Actor(51u, 0x4DC8u, f.Center + new Vector3(6f, 0f, 0f)) with { InCombat = true, Cast = f.Spell(50018u, 1.8, 5f, f.Center, 100u) });
        f.Actors.Add(Cll1Fixture.Actor(52u, 0x4DCBu, f.Center + new Vector3(10f, 0f, 10f)) with { InCombat = true });
        f.Change(20u, a => a with { Cast = f.Spell(49369u, 1.8, 6f, f.Center, 20u) });
        f.Frame(1.9);
        Check(f.Native.SampleRadius == 40f, "Ex8Enuo ArenaChanges expands to 40f");
        DtExIcon(f, 1.95, 721u, 100u, 100u);
        f.Change(20u, a => a with { Cast = f.Spell(50013u, 2.0, 7f, f.Center + new Vector3(0f, 0f, 5f), 20u) });
        f.Change(50u, a => a with { Cast = f.Spell(50022u, 2.0, 5f, f.Center + new Vector3(0f, 0f, -12f), 50u) });
        EwExStatus(f, 2.05, 100u, 3943u, 0, 12f, true);
        f.Frame(2.1);
        Check(f.Native.EndwalkerExtremeInterruptTargets().Any(a => a.Actor.Id == 51u), "Ex8Enuo DrainTouch interrupt target");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "You were doomed! Get cleansed fast."), "Ex8Enuo CurseoftheFlesh hint without auto-Esuna");
        f.Change(20u, a => a with { Cast = null });
        f.Change(50u, a => a with { Cast = null });
        f.Change(51u, a => a with { Cast = null });
        f.Change(52u, a => a with { Dead = true });
        f.Frame(2.2);
        Check(f.Native.SampleRadius == 20f, "Ex8Enuo BeaconInTheDark death restores Circle(20f)");
        DeactivateEwExSource(f, "ArenaChanges");
        DeactivateEwExSource(f, "BeaconAdd");
        DeactivateEwExSource(f, "LoomingEmptinessKB");
        DeactivateEwExSource(f, "EmptyShadowTower");
        DeactivateEwExSource(f, "VoidalTurbulanceCone");
        DeactivateEwExSource(f, "DemonEye");
        DeactivateEwExSource(f, "DrainTouch");
        DeactivateEwExSource(f, "CurseoftheFlesh");

        // 5. ShroudedHoly + DimensionZero + NaughtHunts + NaughtHuntsJumps
        ActivateEwExSource(f, "ShroudedHoly");
        ActivateEwExSource(f, "DimensionZero");
        f.Change(20u, a => a with { Cast = f.Spell(50046u, 2.3, 6f, f.Center, 101u) });
        DtExIcon(f, 2.35, 719u, 1u, 100u);
        f.Frame(2.4);
        f.EffectAt(2.5, 50048u, 1u, 100u, f.Center);
        f.EffectAt(2.55, 50048u, 1u, 100u, f.Center);
        f.EffectAt(2.6, 50048u, 1u, 100u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "ShroudedHoly");
        DeactivateEwExSource(f, "DimensionZero");

        ActivateEwExSource(f, "NaughtHunts");
        ActivateEwExSource(f, "NaughtHuntsJumps");
        f.Actors.Add(Cll1Fixture.Actor(60u, 0x4EB5u, f.Center + new Vector3(-10f, 0f, 0f)));
        DtExIcon(f, 2.7, 172u, 100u, 100u);
        AfTether(f, 2.75, 60u, 404u, 100u);
        AfTether(f, 2.8, 100u, 405u, 101u);
        f.EffectAt(2.85, 49993u, 60u, 100u, f.Center);
        f.Actors.RemoveAll(a => a.Id == 60u);
        f.Frame(2.9);
        DeactivateEwExSource(f, "NaughtHunts");
        DeactivateEwExSource(f, "NaughtHuntsJumps");
    }
}
