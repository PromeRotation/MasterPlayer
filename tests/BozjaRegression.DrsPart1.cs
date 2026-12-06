using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDrsPart1(Action<string, Action> run)
    {
        run("DrsPart1 DRS1TrinitySeeker full phase0-phase3 arena mercy chains blade firestorm splitter parity", Drs1FullTest);
        run("DrsPart1 DRS1TrinitySeeker cold activation phase transition and reset", Drs1ColdReset);
        run("DrsPart1 DRS2StygimolochWarrior full kb entrapment tremor flailing coerce parity", Drs2FullTest);
        run("DrsPart1 DRS2StygimolochWarrior cold activation and reset", Drs2ColdReset);
        run("DrsPart1 DRS7StygimolochLord full p0-p2 border fateful bolts cleave swipe hoof parity", Drs7FullTest);
        run("DrsPart1 DRS7StygimolochLord cold activation phase reset and cleanup", Drs7ColdReset);
    }

    private static CastrumFixture DrsPart1Fixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = 761 };
        for (var slot = 0; slot < 8; ++slot)
            f.Change((ulong)(100 + slot), a => a with { Position = f.Center + new Vector3((slot - 3.5f) * 2.5f, 0f, 5f) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, f.Center + new Vector3(-3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, f.Center + new Vector3(3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center + new Vector3(0f, 0f, -3f)));
        return f;
    }

    private static BossComponent ActivateDrsPart1Source(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateDrsPart1Rule(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void DeactivateDrsPart1Source(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.DeactivateDrsPart1Rule(name);
    }

    private static void DrsStatus(CastrumFixture f, double at, ulong actorId, uint sid, ushort param, double duration, bool gain)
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

    // ==================== DRS1 TrinitySeeker ====================
    private static void Drs1ColdReset()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs1, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS1 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "DRS1 active on combat");
        Check(f.Native.DrsPart1Phase == 0 && f.Native.DrsPart1Has("ArenaChange"), "DRS1 starts P0 with ArenaChange");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS1 completes cleanly");
    }

    private static void Drs1FullTest()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs1);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS7 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");
        for (var x = c.X - 30f; x <= c.X + 30f; x += 6f)
            for (var z = c.Z - 30f; z <= c.Z + 30f; z += 6f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS1 starting bounds parity at {x},{z}");

        // ArenaChange (23251) + MapEffect shrink
        AfStart(f, 1.0, 23251u, actor: 1, total: 5f, point: c);
        f.Frame(2.0);
        f.Effect(6.0, 23347u, source: 21);
        BomberFinish(f, 6.1, actor: 1);
        AfMap(f, 9.8, 0x1B, 0x00020001u);
        f.Frame(10.0);
        for (var x = c.X - 28f; x <= c.X + 28f; x += 5f)
            for (var z = c.Z - 28f; z <= c.Z + 28f; z += 5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS1 shrunk bounds parity at {x},{z}");

        // MercyFourfold + opposite Risky=false + MercifulBreeze + MercifulBlooms + MercifulArc
        ActivateDrsPart1Source(f, "MercyFourfold");
        f.Change(1, a => a with { Rotation = 0f });
        DrsStatus(f, 11.0, 1, 2056u, 0xF7, 15d, true); // -45 deg
        DrsStatus(f, 11.1, 1, 2056u, 0xFA, 15d, true); // +135 deg (opposite!)
        DrsStatus(f, 11.2, 1, 2056u, 0xF9, 15d, true); // +45 deg
        f.Frame(11.5);
        Check(f.Native.Drs1MercyCount == 3, "DRS1 MercyFourfold queued 3 AOEs");
        f.Effect(12.0, 23444u, source: 21);
        f.Frame(12.2);
        Check(f.Native.Drs1MercyCount == 2 && f.Native.DrsPart1Count("MercyFourfold") == 1, "DRS1 MercyFourfold advances");
        DeactivateDrsPart1Source(f, "MercyFourfold");

        ActivateDrsPart1Source(f, "MercifulArc");
        AfIcon(f, 13.0, 243u, 101);
        f.Frame(13.2);
        f.EffectAt(18.1, 23252u, 1, 101, c);
        DeactivateDrsPart1Source(f, "MercifulArc");

        // Transition P0 -> P1 via VerdantPathSword (23192)
        AfStart(f, 20.0, 23192u, actor: 1, total: 3f, point: c);
        f.Frame(20.1);
        Check(f.Native.DrsPart1Phase == 1 && f.Native.DrsPart1Has("BalefulSwathe"), "DRS1 transitioned P0->P1 BalefulSwathe");
        BomberFinish(f, 23.1, actor: 1);
        f.Effect(27.6, 23248u, source: 1);
        f.Frame(27.7);

        // BalefulOnslaught1 + BurningChains + BalefulBlade (23230 & 23231) + BalefulFirestorm
        ActivateDrsPart1Source(f, "BalefulOnslaught1");
        f.Change(1, a => a with { TargetId = 101 });
        f.Frame(28.0);
        DeactivateDrsPart1Source(f, "BalefulOnslaught1");

        ActivateDrsPart1Source(f, "BurningChains");
        AfTether(f, 29.0, 100, 128u, 102);
        f.Frame(29.2);
        AfTether(f, 30.0, 100, 0u, 0);
        DeactivateDrsPart1Source(f, "BurningChains");

        ActivateDrsPart1Source(f, "BalefulBlade");
        AfStart(f, 31.0, 23230u, actor: 1, total: 8f, point: c);
        f.Frame(32.0);
        f.Effect(39.0, 23230u, source: 1);
        AfStart(f, 40.0, 23231u, actor: 1, total: 8f, point: c);
        f.Frame(41.0);
        f.Effect(48.0, 23231u, source: 1);
        DeactivateDrsPart1Source(f, "BalefulBlade");

        ActivateDrsPart1Source(f, "BalefulFirestorm");
        f.Effect(49.0, 23255u, source: 21);
        f.Frame(49.2);
        f.Effect(56.6, 23256u, source: 21); // removes matched ID (early return)
        f.Effect(56.7, 23256u, source: 22); // increments NumCasts
        f.Frame(56.8);
        Check(f.Native.DrsPart1Count("BalefulFirestorm") == 1, "DRS1 BalefulFirestorm remove-then-count parity");
        DeactivateDrsPart1Source(f, "BalefulFirestorm");

        // Transition P1 -> P2 (VerdantPathFist 23193) + IronSplitter + MercifulMoon + DeadIron
        AfStart(f, 60.0, 23193u, actor: 1, total: 3f, point: c);
        f.Frame(60.1);
        Check(f.Native.DrsPart1Phase == 2, "DRS1 transitioned P1->P2");
        BomberFinish(f, 63.1, actor: 1);

        ActivateDrsPart1Source(f, "IronSplitter");
        AfStart(f, 64.0, 23232u, actor: 21, total: 5f, point: c);
        f.Frame(64.5);
        BomberFinish(f, 69.0, actor: 21);
        DeactivateDrsPart1Source(f, "IronSplitter");

        ActivateDrsPart1Source(f, "DeadIron");
        AfIcon(f, 70.0, 237u, 101);
        f.Frame(70.5);
        f.EffectAt(74.6, 23245u, 21, 101, c);
        DeactivateDrsPart1Source(f, "DeadIron");

        // Transition P2 -> P3 (VerdantPathKatana 23191) + ActOfMercy + MercifulMoon
        AfStart(f, 76.0, 23191u, actor: 1, total: 3f, point: c);
        f.Frame(76.1);
        Check(f.Native.DrsPart1Phase == 3 && f.Native.DrsPart1Has("ActOfMercy"), "DRS1 transitioned P2->P3 ActOfMercy");
        BomberFinish(f, 79.1, actor: 1);

        ActivateDrsPart1Source(f, "MercifulMoon");
        f.Actors.Add(Cll1Fixture.Actor(40, 0x3137u, c + new Vector3(0f, 0f, -15f)));
        f.Change(100, a => a with { Position = c, Rotation = MathF.PI });
        f.Frame(80.0);
        f.Change(100, a => a with { Rotation = 0f });
        f.Frame(80.5);
        f.Effect(85.8, 23241u, source: 40);
        DeactivateDrsPart1Source(f, "MercifulMoon");
    }

    // ==================== DRS2 StygimolochWarrior ====================
    private static void Drs2ColdReset()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs2, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS2 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.DrsPart1Has("Devour"), "DRS2 active with Devour");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS2 completes cleanly");
    }

    private static void Drs2FullTest()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs2);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS7 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");
        for (var x = c.X - 20f; x <= c.X + 20f; x += 5f)
            for (var z = c.Z - 20f; z <= c.Z + 20f; z += 5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS2 bounds parity at {x},{z}");

        // UnrelentingCharge (22425 -> 22426 x3 + immune check)
        ActivateDrsPart1Source(f, "UnrelentingCharge");
        f.Change(100, a => a with { Position = c + new Vector3(12f, 0f, 0f) });
        AfStart(f, 1.0, 22425u, actor: 1, total: 3f, point: c);
        f.Frame(2.0);
        BomberFinish(f, 4.0, actor: 1);
        f.Effect(4.3, 22426u, source: 1);
        SetImmuneStatus(f, 4.8, 100, 160u, 5d, true);
        f.Frame(5.0);
        SetImmuneStatus(f, 5.5, 100, 160u, 0d, false);
        DeactivateDrsPart1Source(f, "UnrelentingCharge");

        // EntrapmentNormal: uncover pattern 0 cell (index 8 -> x=0, z=1)
        ActivateDrsPart1Source(f, "EntrapmentNormal");
        f.Change(100, a => a with { Position = c + new Vector3(-15f, 0f, -10f) });
        f.Actors.Add(Cll1Fixture.Actor(50, 0x1EB0E3u, c + new Vector3(-15f, 0f, -10f)));
        f.Frame(7.0);
        f.EffectAt(8.0, 22430u, 21, 100, c + new Vector3(-15f, 0f, -10f));
        f.Frame(8.2);
        DeactivateDrsPart1Source(f, "EntrapmentNormal");
        f.Actors.RemoveAll(a => a.Id == 50);
        f.Frame(8.5);

        // EntrapmentInescapable: SurgingFlood (Toad = 22403) + Toad Trap (0x1EB0E4)
        ActivateDrsPart1Source(f, "EntrapmentInescapable");
        AfStart(f, 9.0, 22403u, actor: 1, total: 10f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(51, 0x1EB0E4u, c + new Vector3(-5f, 0f, -10f))); // index 10
        f.Frame(10.0);
        BomberFinish(f, 19.0, actor: 1);
        DeactivateDrsPart1Source(f, "EntrapmentInescapable");

        // FocusedTremorSmall (riskless SafeFromAOE -> Activate() risky) + FlailingStrikeBait + FlailingStrike rotation
        ActivateDrsPart1Source(f, "FocusedTremorSmall");
        AfStart(f, 20.0, 22417u, actor: 21, total: 15f, point: c + new Vector3(-5f, 0f, 0f));
        AfStart(f, 20.1, 22417u, actor: 22, total: 15f, point: c + new Vector3(5f, 0f, 0f));
        f.Frame(20.5);
        var ftSmall = f.Source!.Components.Single(comp => comp.GetType().Name == "FocusedTremorSmall");
        ftSmall.GetType().GetMethod("Activate")!.Invoke(ftSmall, null);
        f.Native.ActivateDrs2SmallTremors();
        f.Frame(21.0);
        BomberFinish(f, 25.0, actor: 21);
        BomberFinish(f, 25.0, actor: 22);
        DeactivateDrsPart1Source(f, "FocusedTremorSmall");

        ActivateDrsPart1Source(f, "FlailingStrikeBait");
        AfTether(f, 26.0, 1, 17u, 101);
        f.Frame(26.2);
        AfTether(f, 27.0, 1, 0u, 0);
        DeactivateDrsPart1Source(f, "FlailingStrikeBait");

        ActivateDrsPart1Source(f, "FlailingStrike");
        AfStart(f, 28.0, 22412u, actor: 1, total: 3f, point: c, rot: 0f);
        f.Frame(29.0);
        BomberFinish(f, 31.0, actor: 1);
        f.Effect(32.6, 22413u, source: 1);
        f.Frame(33.0);
        DeactivateDrsPart1Source(f, "FlailingStrike");

        // Coerce ForcedMarch
        ActivateDrsPart1Source(f, "Coerce");
        DrsStatus(f, 34.0, 100, 1293u, 0, 4d, true); // ForwardMarch pending
        DrsStatus(f, 34.5, 100, 1257u, 1, 4d, true); // Active forced march
        f.Frame(35.0);
        DrsStatus(f, 38.6, 100, 1257u, 1, 0d, false);
        f.Frame(39.0);
        DeactivateDrsPart1Source(f, "Coerce");
    }

    // ==================== DRS7 StygimolochLord ====================
    private static void Drs7ColdReset()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs7, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "DRS7 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.DrsPart1Has("RapidBoltsAOE"), "DRS7 P0 starts with RapidBoltsAOE");
        f.Change(1, a => a with { Targetable = false });
        f.Frame(0.3);
        Check(f.Native.Active && f.Native.DrsPart1Phase == 1, "DRS7 P0->P1 transition");
        f.Change(1, a => a with { Targetable = true });
        f.Frame(0.4);
        Check(f.Native.Active && f.Native.DrsPart1Phase == 2, "DRS7 P1->P2 DeathPhase transition");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "DRS7 completes cleanly");
    }

    private static void Drs7FullTest()
    {
        using var f = DrsPart1Fixture(DrsPart1Catalog.Drs7);
        var c = f.Center;
        f.Frame(0);
        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"DRS7 center parity {f.Source.Arena.Center.ToVec3()} vs {f.Native.Center}");
        for (var x = c.X - 36f; x <= c.X + 36f; x += 6f)
            for (var z = c.Z - 36f; z <= c.Z + 36f; z += 6f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS7 default bounds parity at {x},{z}");

        // P0: FoeSplitter + ViciousSwipe + Whack + RapidBoltsAOE
        ActivateDrsPart1Source(f, "FoeSplitter");
        f.Change(1, a => a with { TargetId = 101 });
        f.Frame(1.0);
        DeactivateDrsPart1Source(f, "FoeSplitter");

        ActivateDrsPart1Source(f, "ViciousSwipe");
        f.Change(100, a => a with { Position = c + new Vector3(4f, 0f, 0f) });
        f.Frame(2.0);
        f.Change(100, a => a with { Position = c + new Vector3(12f, 0f, 0f) }); // outside 8y
        f.Frame(2.5);
        f.Effect(3.0, 21842u, source: 1);
        DeactivateDrsPart1Source(f, "ViciousSwipe");

        var puddlePos = c + new Vector3(-5f, 0f, 5f);
        for (var i = 0; i < 12; ++i)
            f.EffectAt(4.0 + i * 0.1, 22478u, 21, 100, puddlePos);
        f.Frame(5.5);

        // Transition P0 -> P1 (!Targetable -> PhaseAdds Border + FatefulWords)
        f.Change(1, a => a with { Targetable = false });
        f.Frame(6.0);
        Check(f.Native.DrsPart1Phase == 1 && f.Native.DrsPart1Has("Border"), "DRS7 P0->P1 Border activated");

        AfStart(f, 7.0, 22467u, actor: 1, total: 3f, point: c);
        BomberFinish(f, 10.0, actor: 1);
        f.Frame(10.2);
        for (var x = c.X - 32f; x <= c.X + 32f; x += 6f)
            for (var z = c.Z - 32f; z <= c.Z + 32f; z += 6f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS7 Lab bounds parity at {x},{z}");

        // FatefulWords (WanderersFate 2430 & SacrificesFate 2431) + DevastatingBolt
        ActivateDrsPart1Source(f, "FatefulWords");
        f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, -27.5f) });
        DrsStatus(f, 11.0, 100, 2430u, 0, 8d, true);
        AfStart(f, 12.0, 22473u, actor: 1, total: 5f, point: c);
        f.Frame(13.0);
        DrsStatus(f, 14.0, 100, 2431u, 0, 8d, true);
        DrsStatus(f, 14.0, 100, 2430u, 0, 0d, false);
        f.Frame(14.5);
        BomberFinish(f, 17.0, actor: 1);
        f.Effect(17.5, 22474u, source: 21);
        DeactivateDrsPart1Source(f, "FatefulWords");

        // Transition P1 -> P2 (Targetable -> resets LabArena to DefaultArena!)
        f.Change(1, a => a with { Targetable = true });
        f.Frame(18.0);
        Check(f.Native.DrsPart1Phase == 2 && f.Native.DrsPart1Has("RapidBoltsAOE"), "DRS7 P1->P2 resets bounds");
        for (var x = c.X - 32f; x <= c.X + 32f; x += 8f)
            for (var z = c.Z - 32f; z <= c.Z + 32f; z += 8f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DRS7 P2 restored bounds parity at {x},{z}");

        // RapidBoltsBait + CrushingHoof
        ActivateDrsPart1Source(f, "RapidBoltsBait");
        AfIcon(f, 19.0, 160u, 100);
        AfIcon(f, 19.1, 160u, 101);
        f.Frame(19.5);
        DeactivateDrsPart1Source(f, "RapidBoltsBait");

        ActivateDrsPart1Source(f, "CrushingHoof");
        AfStart(f, 20.0, 22485u, actor: 1, total: 5f, point: c + new Vector3(10f, 0f, 0f));
        f.Frame(21.0);
        BomberFinish(f, 25.0, actor: 1);
        f.Effect(26.0, 22486u, source: 21);
        DeactivateDrsPart1Source(f, "CrushingHoof");
    }
}
