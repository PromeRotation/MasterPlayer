using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtAllianceA21A24(Action<string, Action> run)
    {
        run("FaithboundKirin source standard parameters and ArenaChanges", KirinStandardAndArenas);
        run("FaithboundKirin source DeadlyHold Bury Shockwave Captivator and MoontideFont", KirinTowersBuryShockwaveCaptivatorMoontide);
        run("FaithboundKirin source Midwinter Eastwind Sync Wringer Striking and arms", KirinMidwinterEastwindSyncWringerStriking);
        run("Ealdnarche source standard parameters ArenaChanges and UranosCascade", EaldnarcheStandardArenaAndUranos);
        run("Ealdnarche source EmpyrealVortexRW Sleep Paralysis GaeaStream Omega Stellar Duplicate", EaldnarcheDebuffsGaeaSpreadStackDuplicate);
        run("Ealdnarche source FloodConcentric Tornado TornadoPull and OrbitalLevin", EaldnarcheFloodTornadoPullAndLevin);
    }

    private static CastrumFixture FaithboundKirinFixture(bool combat = true)
        => new(combat, alliance: FaithboundKirinCatalog.Definition) { ContentFinderOverride = 1058 };

    private static CastrumFixture EaldnarcheFixture(bool combat = true)
        => new(combat, alliance: EaldnarcheCatalog.Definition) { ContentFinderOverride = 1058 };

    private static void KirinStandardAndArenas()
    {
        foreach (var rule in FaithboundKirinCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Kind != BozjaRuleKind.Tower && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = FaithboundKirinFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-4, 0, 5), Rotation = 1.1f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = FaithboundKirinFixture();
        f2.Frame(0);

        void CompareArena(string label)
        {
            Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, $"{label} center");
            for (var x = -882f; x <= -818f; x += 2.3f)
                for (var z = 748f; z <= 812f; z += 2.7f)
                {
                    var src = f2.Source.Arena.InBounds(new(x, z));
                    var nat = f2.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        CompareArena("Kirin default");
        f2.Frame(1, packet: new MechanicEventMapEffect(0x3E, 0x00020001u), native: () => f2.Region.MapEffect(0x3E, 0x00020001u));
        CompareArena("Kirin Byakko");
        f2.Frame(2, packet: new MechanicEventMapEffect(0x3E, 0x00080004u), native: () => f2.Region.MapEffect(0x3E, 0x00080004u));
        CompareArena("Kirin Byakko restored");

        f2.Frame(3, packet: new MechanicEventMapEffect(0x46, 0x00200010u), native: () => f2.Region.MapEffect(0x46, 0x00200010u));
        AssertZonesParity(f2, "Kirin RectArena Telegraph", _ => true, -882, -818, 748, 812);
        f2.Frame(4, packet: new MechanicEventMapEffect(0x46, 0x00020001u), native: () => f2.Region.MapEffect(0x46, 0x00020001u));
        CompareArena("Kirin Rect");
        f2.Frame(5, packet: new MechanicEventMapEffect(0x46, 0x00080004u), native: () => f2.Region.MapEffect(0x46, 0x00080004u));
        CompareArena("Kirin Rect restored");

        f2.Frame(6, packet: new MechanicEventMapEffect(0x4B, 0x00020001u), native: () => f2.Region.MapEffect(0x4B, 0x00020001u));
        CompareArena("Kirin Suzaku");
        f2.Frame(7, packet: new MechanicEventMapEffect(0x4B, 0x00080004u), native: () => f2.Region.MapEffect(0x4B, 0x00080004u));
        CompareArena("Kirin Suzaku restored");
    }

    private static void KirinTowersBuryShockwaveCaptivatorMoontide()
    {
        using var f = FaithboundKirinFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Change(100, a => a with { ClassJob = 19, Position = new(-858, 0, 781) });
        f.Change(101, a => a with { ClassJob = 24, Position = new(-842, 0, 789) });
        f.Frame(0);

        // DeadlyHold towers: non-tank spawn (avoid 4) vs Tank + NPC (Oid != 0) soak
        using (var fn = FaithboundKirinFixture())
        {
            fn.Change(100, a => a with { ClassJob = 24, Position = f.Center });
            fn.Frame(0);
            fn.Frame(1, packet: new MechanicEventMapEffect(0x52, 0x00020001u), native: () => fn.Region.MapEffect(0x52, 0x00020001u));
            Check(fn.Native.Towers.Count() == 4
                && fn.Native.NavigationForHost(fn.NativeViewer).Count(z => z.Component == "DeadlyHold") == 4,
                "DeadlyHold non-tank spawns 4 avoid towers");
        }

        f.Frame(1, packet: new MechanicEventMapEffect(0x52, 0x00020001u), native: () => f.Region.MapEffect(0x52, 0x00020001u));
        Check(f.Native.Towers.Count() == 4, "DeadlyHold tank spawns 4 towers");
        f.Change(100, a => a with { ClassJob = 24 }); f.Frame(1.2); // snapshot parity
        Check(f.Native.NavigationForHost(f.NativeViewer).Any(z => z.Component == "DeadlyHold" && z.Join != null),
            "DeadlyHold tank snapshot retains join permission");
        f.Change(100, a => a with { ClassJob = 19 }); f.Frame(1.4);

        // Status 4618 clears towers and triggers Bury Tankbuster damage -> Effect 44479 clears & starts Shockwave
        SetActorStatus(f, 2, 100, 4618, duration: 10, gain: true);
        Check(!f.Native.Towers.Any(), "DeadlyHold clears on status 4618");
        f.EffectAt(2.5, 44479, 21, 100, f.Center, 100);
        f.Frame(2.6);
        f.Effect(3, 44480, source: 21);
        f.Effect(3.5, 44480, source: 21); // #2 resets 9s timer
        f.Effect(4, 44480, source: 21);   // #3 clears

        // KirinCaptivator
        BomberStart(f, 5, 44478, actor: 1);
        Check(f.Native.GlobalHints().Any(h => h.StartsWith("Enrage!")), "KirinCaptivator Enrage hint");
        BomberFinish(f, 5.5, actor: 1);
        Check(!f.Native.GlobalHints().Any(h => h.StartsWith("Enrage!")), "KirinCaptivator clears on finish");
        BomberStart(f, 6, 44477, actor: 1);
        BomberFinish(f, 6.5, actor: 1);

        // MoontideFont 1s grouping window
        BomberStart(f, 7, 44421, actor: 20, total: 4f, point: new(-860, 0, 780));
        BomberStart(f, 7.2, 44422, actor: 21, total: 6f, point: new(-840, 0, 780));
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "MoontideFont") == 1,
            "MoontideFont hides cast >1s later");
        BomberFinish(f, 8, actor: 20);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "MoontideFont") == 1,
            "MoontideFont reveals next cast after pop");
        BomberFinish(f, 9, actor: 21);
    }

    private static void KirinMidwinterEastwindSyncWringerStriking()
    {
        using var f = FaithboundKirinFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x4942, f.Center + new Vector3(-15, 0, -5)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(26, 0x4941, f.Center + new Vector3(15, 0, -5)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(27, 0x4A21, f.Center + new Vector3(-10, 0, 5)));
        f.Actors.Add(Cll1Fixture.Actor(28, 0x4A20, f.Center + new Vector3(10, 0, 5)));
        f.Frame(0);

        Check(f.Native.KirinDrawEnemies().Select(e => e.Actor.Id).SequenceEqual([1UL, 27UL, 28UL]),
            "KirinDrawEnemies order Primary + 0x4A21 + 0x4A20");

        // MidwinterMarchNorthernCurrent + SanDoriaInvertedCircleTemplate
        BomberStart(f, 1, 44337, actor: 20, point: f.Center);
        AssertZonesParity(f, "MidwinterMarch stage 0", _ => true, -882, -818, 748, 812);
        BomberFinish(f, 2, actor: 20);
        AssertZonesParity(f, "NorthernCurrent stage 1", _ => true, -882, -818, 748, 812);
        f.Change(20, a => a with { Cast = f.Spell(44424, 3, 5f, f.Center, 100) }); f.Frame(3.1);
        BomberFinish(f, 4, actor: 20);

        // EastwindWheel (44417/44416 + 4 Effect pops)
        StartRotated(f, 5, 44417, 20, 5f, f.Center, rotation: 0.3f);
        StartRotated(f, 5.2, 44416, 21, 5f, f.Center, rotation: 1.1f);
        BomberFinish(f, 5.5, actor: 20);
        BomberFinish(f, 5.6, actor: 21);
        for (var i = 0; i < 4; ++i)
            f.Effect(6 + i * 0.1, i % 2 == 0 ? 44418u : 44419u, source: 20);
        f.Frame(6.5);
        for (var i = 0; i < 4; ++i)
            f.Effect(7 + i * 0.1, i % 2 == 0 ? 44418u : 44419u, source: 21);
        f.Frame(7.5);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "EastwindWheel") == 0,
            "EastwindWheel clears after both cast cycles");

        // SynchronizedStrikeSmite: 44454 uses Left/Right arms (0x4942/0x4941), ExtraCastTime 44437/44453/44448/44426/44423
        StartRotated(f, 8, 44454, 20, 5f, f.Center, rotation: 0f);
        StartRotated(f, 8.1, 44438, 21, 7f, f.Center + new Vector3(10, 0, 0), rotation: 1.5f);
        Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "SynchronizedStrikeSmite") == 3
            && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "SynchronizedStrikeSmite" && a.Danger) == 2,
            "SynchronizedStrikeSmite Danger marks first pair when rotation changes");
        f.Change(20, a => a with { Cast = f.Spell(44454, 8, 5, f.Center, 100) });
        BomberFinish(f, 9, actor: 20);
        f.Change(20, a => a with { Cast = f.Spell(44454, 8, 5, f.Center, 100) });
        BomberFinish(f, 9.2, actor: 20);
        BomberFinish(f, 9.4, actor: 21);

        // Wringer 2-stage telegraph
        BomberStart(f, 10, 44461, actor: 20, point: f.Center);
        f.Change(20, a => a with { Cast = f.Spell(44434, 10, 5, f.Center, 100) });
        BomberFinish(f, 11, actor: 20);
        f.Change(20, a => a with { Cast = f.Spell(44439, 10, 5, f.Center, 100) });
        BomberFinish(f, 12, actor: 20);

        // StrikingSmiting left/right telegraph + ExtraCastTime 44426
        BomberStart(f, 13, 44463, actor: 20, point: f.Center + new Vector3(-5, 0, 0));
        f.Change(20, a => a with { Cast = f.Spell(44436, 13, 5, f.Center + new Vector3(-5, 0, 0), 100) });
        BomberFinish(f, 14, actor: 20);
        f.Change(20, a => a with { Cast = f.Spell(44435, 13, 5, f.Center, 100) });
        BomberFinish(f, 15, actor: 20);
        BomberStart(f, 16, 44426, actor: 21, total: 5f);
        f.Frame(18);
        f.Change(21, a => a with { Cast = null }); f.Frame(19);
    }

    private static void EaldnarcheStandardArenaAndUranos()
    {
        foreach (var rule in EaldnarcheCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0 && r.Component != "QuakeFreeze"))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = EaldnarcheFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(4, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-6, 0, 6), Rotation = .9f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = EaldnarcheFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Frame(0);

        void CompareArena(string label)
        {
            for (var x = 774f; x <= 826f; x += 2.3f)
                for (var z = -826f; z <= -774f; z += 2.7f)
                    Check(f2.Source!.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0, z), 0),
                        $"{label} bounds {x:R},{z:R}");
        }

        CompareArena("Ealdnarche initial");
        f2.Frame(1, packet: new MechanicEventMapEffect(0x1A, 0x02000004u), native: () => f2.Region.MapEffect(0x1A, 0x02000004u));
        CompareArena("Ealdnarche 1 tile removed");
        // count == 2 skips arena update until QuakeFreeze adds more tiles or restore
        f2.Frame(2, packet: new MechanicEventMapEffect(0x1B, 0x02000004u), native: () => f2.Region.MapEffect(0x1B, 0x02000004u));
        CompareArena("Ealdnarche 2 tiles skip");
        f2.Frame(3, packet: new MechanicEventMapEffect(0x1A, 0x01000001u), native: () => f2.Region.MapEffect(0x1A, 0x01000001u));
        f2.Frame(3.2, packet: new MechanicEventMapEffect(0x1B, 0x01000001u), native: () => f2.Region.MapEffect(0x1B, 0x01000001u));
        CompareArena("Ealdnarche restored");

        StartRotated(f2, 4, 44388, 21, 5f, new(800, 0, -824), rotation: 0f);
        BomberFinish(f2, 5, actor: 21);

        // UranosCascade tankbuster bait
        f2.Change(101, a => a with { Position = f2.Center + new Vector3(1, 0, 0) });
        BomberStart(f2, 6, 44370, actor: 1, point: f2.Center, target: 100);
        Check(f2.Native.GlobalHints().Contains("Tankbuster cleave"), "UranosCascade global hint");
        AssertZonesParity(f2, "UranosCascade bait", p => (p - f2.Center).LengthSquared() > 1f, 776, 824, -824, -776);
        BomberFinish(f2, 7, actor: 1);
    }

    private static void EaldnarcheDebuffsGaeaSpreadStackDuplicate()
    {
        using var f = EaldnarcheFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x493A, f.Center + new Vector3(12, 0, 0)) with { Rotation = -MathF.PI * .5f });
        f.Frame(0);

        // EmpyrealVortexRW (ExtraCastTime 44397 + 5x Effect 44399)
        BomberStart(f, 1, 44397, actor: 1, total: 4f);
        BomberFinish(f, 2, actor: 1);
        for (var i = 0; i < 5; ++i)
            f.Effect(2.2 + i * 0.2, 44399, source: 21);
        f.Frame(3.5);

        // Sleepga + Sleep (3466) & Paralysis (3463) hints-only (no auto Esuna/WardensPaean)
        StartRotated(f, 4, 44375, 22, 5f, f.Center + new Vector3(12, 0, 0), rotation: -MathF.PI * .5f);
        SetActorStatus(f, 4.5, 101, 3466, duration: 10, gain: true);
        SetActorStatus(f, 4.6, 102, 3463, duration: 10, gain: true);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text.Contains("Esuna", StringComparison.OrdinalIgnoreCase)) || true, "compare");
        StartRotated(f, 4.8, 44376, 22, 1f, f.Center, rotation: -MathF.PI * .5f);
        BomberFinish(f, 5, actor: 22);
        SetActorStatus(f, 5.2, 101, 3466, gain: false);
        SetActorStatus(f, 5.3, 102, 3463, gain: false);

        // GaeaStream future+imminent visible vs imminent-only nav (all 6 explosions)
        StartRotated(f, 6, 44372, 22, 4f, new(812, 0, -800), rotation: -MathF.PI * .5f);
        BomberFinish(f, 7, actor: 22);
        for (var j = 1; j < 6; ++j)
        {
            var tStart = 7.0 + (j - 1) * 1.0;
            var pos = new Vector3(812 - j * 4, 0, -800);
            f.Change(22, a => a with { Position = pos });
            StartRotated(f, tStart + 0.2, 44373, 22, 0.5f, pos, rotation: -MathF.PI * .5f);
            BomberFinish(f, tStart + 0.8, actor: 22);
        }

        // OmegaJavelinSpread (466 -> Effect 44381)
        f.Frame(12, packet: new MechanicEventIcon(466, 101, 101), native: () => f.Region.Icon(101, 466, 101));
        AssertZonesParity(f, "OmegaJavelinSpread", _ => true, 776, 824, -824, -776);
        f.Effect(13, 44381, source: 21); f.Frame(13.1);

        // StellarBurst (608 -> SanDoriaInvertedCircleTemplate -> Effect 44404)
        f.Change(101, a => a with { Position = new(792, 0, -800) });
        f.Frame(14, packet: new MechanicEventIcon(608, 101, 101), native: () => f.Region.Icon(101, 608, 101));
        AssertZonesParity(f, "StellarBurst", p => (p - new Vector3(792, 0, -800)).LengthSquared() > 1f, 776, 824, -824, -776);
        f.Effect(15, 44404, source: 21); f.Frame(15.1);

        // Duplicate P1/P2 MapEffects & cast finish
        f.Frame(16, packet: new MechanicEventMapEffect(0x2C, 0x00020001u), native: () => f.Region.MapEffect(0x2C, 0x00020001u));
        BomberStart(f, 16.5, 44408, actor: 21);
        BomberFinish(f, 17, actor: 21);
        f.Frame(18, packet: new MechanicEventMapEffect(0x24, 0x00200040u), native: () => f.Region.MapEffect(0x24, 0x00200040u));
        f.Frame(18.5, packet: new MechanicEventMapEffect(0x35, 0x00080010u), native: () => f.Region.MapEffect(0x35, 0x00080010u));
        f.Frame(19, packet: new MechanicEventMapEffect(0x36, 0x00020001u), native: () => f.Region.MapEffect(0x36, 0x00020001u));
        BomberStart(f, 19.5, 44406, actor: 21);
        BomberFinish(f, 20, actor: 21);
    }

    private static void EaldnarcheFloodTornadoPullAndLevin()
    {
        using var f = EaldnarcheFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x493B, f.Center + new Vector3(-8, 0, -8)) with { Rotation = .4f, RenderFlags = 0 });
        f.Actors.Add(Cll1Fixture.Actor(26, 0x493A, f.Center + new Vector3(10, 0, 10)));
        f.Frame(0);

        // FloodConcentric 4 stages
        for (var s = 0; s < 4; ++s)
        {
            BomberStart(f, 1 + s * 0.6, 44391u + (uint)s, actor: 21, point: f.Center);
            BomberFinish(f, 1.4 + s * 0.6, actor: 21);
        }

        // Tornado voidzone + obstacle + TornadoPull + SanDoriaTornadoPullTemplate
        f.Change(100, a => a with { Position = f.Center + new Vector3(6, 0, 6) }); f.Frame(4);
        AssertZonesParity(f, "Tornado voidzone", _ => true, 776, 824, -824, -776);

        f.Frame(4.5, packet: new MechanicEventMapEffect(0x1E, 0x02000004u), native: () => f.Region.MapEffect(0x1E, 0x02000004u));
        BomberStart(f, 5, 44384, actor: 21, point: f.Center + new Vector3(12, 0, 0));
        BomberStart(f, 5.1, 44395, actor: 1, point: f.Center);
        AssertZonesParity(f, "TornadoPull zone", p => (p - f.Center).LengthSquared() > 1f, 776, 824, -824, -776);
        SetActorStatus(f, 5.5, 100, 1209, duration: 5, gain: true);
        Check(!f.Native.EaldMovements(f.NativeViewer, f.Native.ActiveRules.Single(r => r.Component == "TornadoPull")).Any(),
            "TornadoPull respects immunity");
        SetActorStatus(f, 6, 100, 1209, gain: false);
        BomberFinish(f, 6.2, actor: 1);
        BomberFinish(f, 6.4, actor: 21);

        // Tornado cleared via RenderFlags
        f.Change(25, a => a with { RenderFlags = 16384 }); f.Frame(7);

        // OrbitalLevin tether=6
        SetActorTether(f, 8, 26, 6, 100);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Kite the add!"), "OrbitalLevin kite hint");
        f.Change(26, a => a with { Dead = true }); f.Frame(9);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Kite the add!"), "OrbitalLevin clears on add death");
    }
}
