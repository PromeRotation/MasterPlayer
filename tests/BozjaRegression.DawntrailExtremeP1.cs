using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailExtremeP1(Action<string, Action> run)
    {
        run("DawntrailExtremeP1 Lumina client CFC BNpcName and Action CastTime verification", DawntrailExtremeP1Client);
        run("DawntrailExtremeP1 Ex1Valigarmanda spikesicle stance cross fire ice thunder beacons cry parity", Ex1ValigarmandaFullTest);
        run("DawntrailExtremeP1 Ex1Valigarmanda cold activation phase forks and wipe reset", Ex1ValigarmandaColdReset);
        run("DawntrailExtremeP1 Ex2ZoraalJa divide dawn bounds chasm forged track drum chains parity", Ex2ZoraalJaFullTest);
        run("DawntrailExtremeP1 Ex2ZoraalJa cold activation bounds reset and wipe recovery", Ex2ZoraalJaColdReset);
    }

    private static void DawntrailExtremeP1Client()
    {
        Initialize();
        var cfc833 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(833);
        var cfc996 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(996);
        Check(cfc833.HasValue && cfc833.Value.TerritoryType.RowId == 1196, "Lumina CFC 833 -> Territory 1196");
        Check(cfc996.HasValue && cfc996.Value.TerritoryType.RowId == 1201, "Lumina CFC 996 -> Territory 1201");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12854) is { } n1 && !string.IsNullOrEmpty(n1.Singular.ToString()), "Lumina BNpcName 12854 Ex1Valigarmanda");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12882) is { } n2 && !string.IsNullOrEmpty(n2.Singular.ToString()), "Lumina BNpcName 12882 Ex2ZoraalJa");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [36850u] = 5, [38340u] = 53, [36817u] = 53, [38339u] = 53,
            [36825u] = 8, [36821u] = 8, [36823u] = 8, [36848u] = 8,
            [36858u] = 10, [36829u] = 20, [36831u] = 8, [36834u] = 9,
            [36860u] = 16, [36866u] = 9, [36872u] = 30, [36871u] = 33, [37452u] = 30,
            [37755u] = 10, [37756u] = 10, [37757u] = 10, [37758u] = 10,
            [37774u] = 6,
            [39322u] = 10, [39323u] = 10, [39324u] = 10, [39325u] = 10,
        };
        foreach (var (aid, extra) in expectedExtra)
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid) is { } r && r.ExtraCastTime100ms == extra,
                $"Lumina Action {aid} ExtraCastTime100ms == {extra}");

        foreach (var def in new[] { DawntrailExtremeCatalog.Ex1Valigarmanda, DawntrailExtremeCatalog.Ex2ZoraalJa })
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

    // ==================== Ex1Valigarmanda ====================
    private static double AdvanceEx1ToFork(CastrumFixture f, ulong bossId, double t)
    {
        Dictionary<uint, uint> casts = new()
        {
            [0x0u] = 36850u, [0x1000u] = 38340u, [0x10000u] = 36839u, [0x30000u] = 36807u,
            [0x50000u] = 36876u, [0x62000u] = 36807u, [0x80000u] = 36825u, [0x90000u] = 38546u,
            [0xA0000u] = 36872u,
        };
        var guard = 0;
        while (f.Native.EndwalkerExtremeTimeline!.CurrentId != 0xB0000u && ++guard < 200)
        {
            var cur = f.Native.EndwalkerExtremeTimeline.CurrentId;
            if (cur == 0x90010u)
            {
                t += 1.0;
                f.Change(bossId, a => a with { Targetable = false });
                f.Frame(t);
            }
            else if (cur == 0x90100u)
            {
                t += 1.0;
                f.Change(bossId, a => a with { Targetable = true });
                f.Frame(t);
            }
            else if (casts.TryGetValue(cur, out var aid))
            {
                t += 1.0;
                f.Change(bossId, a => a with { Cast = f.Spell(aid, t, 5f, f.Center, bossId) });
                f.Frame(t);
                t += 1.0;
                f.Change(bossId, a => a with { Cast = null });
                f.Frame(t);
            }
            else
            {
                t += 15.0;
                f.Tick(t);
            }
        }
        return t;
    }

    private static void Ex1ValigarmandaColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex1Valigarmanda, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex1Valigarmanda inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex1Valigarmanda active on combat");
        Check(f.Native.EwExHas("Spikesicle"), "Ex1Valigarmanda P0 starts in Spikesicle state");

        var t = AdvanceEx1ToFork(f, 1u, 0.2);
        Check(f.Native.EndwalkerExtremeTimeline!.CurrentId == 0xB0000u && f.Source!.StateMachine.ActiveState?.ID == 0xB0000u,
            $"Ex1Valigarmanda reached fork state 0xB0000 (native={f.Native.EndwalkerExtremeTimeline!.CurrentId:X} source={f.Source!.StateMachine.ActiveState?.ID:X})");

        f.Change(1, a => a with { Cast = f.Spell(36817u, t + 0.1, 6.0f, f.Center, 1) });
        f.Frame(t + 0.2);
        Check(f.Native.EndwalkerExtremePhase == 1
            && f.Native.EndwalkerExtremeTimeline!.CurrentId == 0x1000001u
            && f.Source!.StateMachine.ActiveState?.ID == 0x1000001u,
            $"Ex1Valigarmanda forked SkyruinIce -> Phase 1 (native={f.Native.EndwalkerExtremeTimeline!.CurrentId:X} source={f.Source!.StateMachine.ActiveState?.ID:X})");

        // Wipe reset
        f.Frame(t + 1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Ex1Valigarmanda deactivated and phase reset on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(t + 1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x4118u, f.Center) with { InCombat = true });
        t += 1.5;
        f.Frame(t);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Native.EwExHas("Spikesicle"),
            "Ex1Valigarmanda reactivated in P0 after wipe");

        t = AdvanceEx1ToFork(f, 2u, t);
        Check(f.Native.EndwalkerExtremeTimeline!.CurrentId == 0xB0000u && f.Source!.StateMachine.ActiveState?.ID == 0xB0000u,
            $"Ex1Valigarmanda reached fork state 0xB0000 after wipe (native={f.Native.EndwalkerExtremeTimeline!.CurrentId:X} source={f.Source!.StateMachine.ActiveState?.ID:X})");
        f.Change(2, a => a with { Cast = f.Spell(38339u, t + 0.1, 6.0f, f.Center, 2) });
        f.Frame(t + 0.2);
        Check(f.Native.EndwalkerExtremePhase == 2
            && f.Native.EndwalkerExtremeTimeline!.CurrentId == 0x2000001u
            && f.Source!.StateMachine.ActiveState?.ID == 0x2000001u,
            $"Ex1Valigarmanda forked SkyruinThunder -> Phase 2 (native={f.Native.EndwalkerExtremeTimeline!.CurrentId:X} source={f.Source!.StateMachine.ActiveState?.ID:X})");
    }

    private static void Ex1ValigarmandaFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex1Valigarmanda);
        f.Frame(0.1);
        DeactivateEwExSource(f, "Spikesicle");

        // 1. Spikesicle + SphereShatter
        ActivateEwExSource(f, "Spikesicle");
        ActivateEwExSource(f, "SphereShatter");
        AfMap(f, 0.2, 4, 0x00020004u);
        AfMap(f, 0.3, 7, 0x00020004u);
        AfMap(f, 0.4, 12, 0x00020004u);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4492u, f.Center + new Vector3(-5f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4492u, f.Center + new Vector3(5f, 0f, -3f)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x4492u, f.Center + new Vector3(0f, 0f, 6f)));
        f.Frame(0.5);
        f.EffectAt(0.6, 36853u, 1, 100, f.Center);
        f.EffectAt(0.7, 39261u, 30, 100, f.Center);
        f.Frame(0.8);
        DeactivateEwExSource(f, "Spikesicle");
        DeactivateEwExSource(f, "SphereShatter");

        // 2. Stance + CharringCataclysm + ChillingCataclysm + NorthernCross + VolcanicDrop
        ActivateEwExSource(f, "Stance");
        ActivateEwExSource(f, "CharringCataclysm");
        f.Change(20, a => a with { Cast = f.Spell(36808u, 1.0, 7.3f, f.Center, 20) with { Rotation = 0f } });
        f.Frame(1.1);
        f.EffectAt(1.2, 36808u, 20, 100, f.Center);
        f.EffectAt(1.3, 36804u, 20, 100, f.Center);
        f.Frame(1.4);
        DeactivateEwExSource(f, "Stance");
        DeactivateEwExSource(f, "CharringCataclysm");

        ActivateEwExSource(f, "ChillingCataclysm");
        ActivateEwExSource(f, "NorthernCross");
        f.Actors.Add(Cll1Fixture.Actor(33, 0x411Bu, f.Center + new Vector3(4f, 0f, -4f)));
        AfMap(f, 1.6, 0x03, 0x00200010u); // hidden while ChillingCataclysm has active AOEs
        f.Frame(1.7);
        DeactivateEwExSource(f, "NorthernCross");
        DeactivateEwExSource(f, "ChillingCataclysm");
        ActivateEwExSource(f, "NorthernCross"); // fresh NorthernCross without active ChillingCataclysm reveals AOE
        AfMap(f, 1.8, 0x03, 0x00200010u);
        f.EffectAt(1.9, 36827u, 20, 100, f.Center);
        f.Frame(2.0);
        DeactivateEwExSource(f, "NorthernCross");

        ActivateEwExSource(f, "VolcanicDrop");
        AfMap(f, 2.1, 0x0E, 0x00200010u);
        f.Frame(2.2);
        f.EffectAt(2.3, 36838u, 20, 100, f.Center);
        f.Frame(2.4);
        DeactivateEwExSource(f, "VolcanicDrop");

        // 3. MountainFire + MountainFireCone
        ActivateEwExSource(f, "MountainFire");
        ActivateEwExSource(f, "MountainFireCone");
        f.Change(20, a => a with { Position = f.Center, Cast = f.Spell(36889u, 2.5, 3.5f, f.Center, 20) });
        f.Change(100, a => a with { Position = f.Center }); // Tank inside tower (cone hidden)
        f.Frame(2.6);
        f.Change(20, a => a with { Cast = null });
        f.EffectAt(2.7, 36889u, 20, 100, f.Center, 100); // tank 100 soaked hit 1
        f.EffectAt(2.8, 36890u, 20, 100, f.Center);
        f.Change(20, a => a with { Position = f.Center + new Vector3(5f, 0f, 0f), Cast = f.Spell(36889u, 2.8, 3.5f, f.Center + new Vector3(5f, 0f, 0f), 20) });
        f.Frame(2.9); // tank 100 now forbidden (cone visible)
        f.Change(100, a => a with { Position = f.Center - new Vector3(5f, 0f, 0f) });
        DeactivateEwExSource(f, "MountainFire");
        DeactivateEwExSource(f, "MountainFireCone");

        // 4. FireScourgeOfFire + Voidzone + FireScourgeOfIce + IceScourgeOfFireIce
        ActivateEwExSource(f, "FireScourgeOfFire");
        ActivateEwExSource(f, "FireScourgeOfFireVoidzone");
        AfIcon(f, 3.0, 508u, 102u);
        f.Change(102, a => a with { Position = f.Center + new Vector3(2f, 0f, 2f) });
        f.Frame(3.1);
        f.EffectAt(3.2, 36847u, 20, 102u, f.Center + new Vector3(2f, 0f, 2f));
        f.Frame(3.3);
        f.Actors.Add(Cll1Fixture.Actor(34, 0x1E8D9Bu, f.Center + new Vector3(2f, 0f, 2f)) with { EventState = 1 });
        f.Frame(3.4);
        DeactivateEwExSource(f, "FireScourgeOfFire");
        DeactivateEwExSource(f, "FireScourgeOfFireVoidzone");

        ActivateEwExSource(f, "FireScourgeOfIce");
        AfIcon(f, 3.5, 509u, 100u);
        EwExStatus(f, 3.6, 100u, 3523u, 0, 2f, true);
        f.Frame(3.7);
        EwExStatus(f, 3.8, 100u, 3523u, 0, 2f, false);
        DeactivateEwExSource(f, "FireScourgeOfIce");

        ActivateEwExSource(f, "IceScourgeOfFireIce");
        AfIcon(f, 3.9, 508u, 101u);
        AfIcon(f, 3.9, 509u, 100u);
        f.Frame(4.0);
        f.EffectAt(4.1, 36846u, 20, 101u, f.Center);
        f.EffectAt(4.1, 36844u, 20, 100u, f.Center);
        f.Frame(4.2);
        DeactivateEwExSource(f, "IceScourgeOfFireIce");

        // 5. ThunderPlatform + ThunderScourgeOfIceThunder + HailOfFeathers + BlightedBolt + IceTalon
        ActivateEwExSource(f, "ThunderPlatform");
        ActivateEwExSource(f, "ThunderScourgeOfIceThunder");
        AfIcon(f, 4.3, 509u, 100u);
        AfIcon(f, 4.3, 507u, 101u);
        EwExStatus(f, 4.4, 100u, 3974u, 0xD7, 10f, true);
        f.EffectAt(4.5, 36841u, 20, 100u, f.Center);
        f.Frame(4.6);
        DeactivateEwExSource(f, "ThunderScourgeOfIceThunder");
        DeactivateEwExSource(f, "ThunderPlatform");

        ActivateEwExSource(f, "HailOfFeathers");
        for (uint i = 0; i < 6; ++i)
        {
            var id = 40u + i;
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233Cu, f.Center + new Vector3(i * 2f - 5f, 0f, 0f))
                with { Cast = f.Spell(36893u + i, 4.7, 6f + i * 3f, f.Center + new Vector3(i * 2f - 5f, 0f, 0f), id) });
        }
        f.Frame(4.8);
        for (uint i = 0; i < 6; ++i)
            f.Change(40u + i, a => a with { Cast = null });
        DeactivateEwExSource(f, "HailOfFeathers");

        ActivateEwExSource(f, "ThunderPlatform");
        ActivateEwExSource(f, "BlightedBolt");
        for (uint i = 0; i < 6; ++i)
        {
            var fid = 50u + i;
            f.Actors.Add(Cll1Fixture.Actor(fid, 0x4119u, f.Center + new Vector3(i * 3f - 7.5f, 0f, -5f)));
            f.Change(40u + i, a => a with { Cast = f.Spell(36833u, 5.0, 5.8f, f.Center, fid) });
        }
        f.Frame(5.1); // 6 living feathers -> "Kill a feather!"
        f.Change(50u, a => a with { Dead = true });
        f.Frame(5.2); // 1 dead -> AOE circles shown for remaining 5
        for (uint i = 0; i < 6; ++i)
            f.Change(40u + i, a => a with { Cast = null });
        DeactivateEwExSource(f, "BlightedBolt");
        DeactivateEwExSource(f, "ThunderPlatform");

        ActivateEwExSource(f, "IceTalon");
        AfIcon(f, 5.3, 344u, 100u);
        f.Frame(5.4);
        f.EffectAt(5.5, 36859u, 1, 100u, f.Center);
        DeactivateEwExSource(f, "IceTalon");

        // 6. RuinfallTower + RuinfallKnockback + CalamitousCry
        ActivateEwExSource(f, "RuinfallTower");
        ActivateEwExSource(f, "RuinfallKnockback");
        f.Change(20, a => a with { Cast = f.Spell(36861u, 5.6, 5.6f, f.Center, 20) });
        f.Change(40u, a => a with { Cast = f.Spell(36863u, 5.6, 8.0f, f.Center, 40u) with { Rotation = 0f } });
        f.Frame(5.7);
        EwExStatus(f, 5.8, 100u, 160u, 0, 6f, true); // Surecast immune
        f.Change(20, a => a with { Cast = null });
        f.Change(40u, a => a with { Cast = null });
        DeactivateEwExSource(f, "RuinfallTower");
        DeactivateEwExSource(f, "RuinfallKnockback");

        ActivateEwExSource(f, "Beacons");
        f.Actors.Add(Cll1Fixture.Actor(60u, 0x438Du, f.Center + new Vector3(0f, 0f, 5f)));
        ActivateEwExSource(f, "CalamitousCry");
        f.EffectAt(6.0, 34722u, 20, 105u, f.Center);
        f.Frame(6.1);
        f.EffectAt(6.2, 36869u, 20, 105u, f.Center);
        DeactivateEwExSource(f, "CalamitousCry");
        DeactivateEwExSource(f, "Beacons");

        // TargetPriority: IceBoulderJail (0x411A) = 2, Boss (0x4118) = 1
        var jail = Cll1Fixture.Actor(61u, 0x411Au, f.Center);
        Check(f.Native.TargetPriority(jail) == 2 && f.Native.TargetPriority(f.Actors.First(a => a.Id == 1)) == 1,
            "Ex1Valigarmanda TargetPriority 0x411A==2, Boss==1");
    }

    // ==================== Ex2ZoraalJa ====================
    private static void Ex2ZoraalJaColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex2ZoraalJa, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex2ZoraalJa inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex2ZoraalJa active on combat");

        ActivateEwExSource(f, "DawnOfAnAgeArenaChange");
        f.Change(1, a => a with { Cast = f.Spell(37783u, 0.3, 7f, f.Center, 1) });
        f.Frame(0.4);
        f.Change(1, a => a with { Cast = null });
        AfMap(f, 0.5, 0x0B, 0x00200010u);
        f.Frame(0.6);
        Check(f.Native.SampleRadius == 10f, "Ex2ZoraalJa SampleRadius shrunk to 10f");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && f.Native.SampleRadius == 20f && f.Native.Center == f.Center,
            "Ex2ZoraalJa bounds and center reset on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x42B5u, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active && f.Native.SampleRadius == 20f, "Ex2ZoraalJa reactivated cleanly");
    }

    private static void Ex2ZoraalJaFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex2ZoraalJa);
        f.Frame(0.1);

        // 1. ForwardBackwardHalf + HalfFull
        ActivateEwExSource(f, "ForwardBackwardHalf");
        f.Change(1, a => a with { Cast = f.Spell(37756u, 0.2, 8f, f.Center, 1) with { Rotation = 0f } });
        f.Frame(0.3);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(0.4, 37760u, 20, 100, f.Center);
        DeactivateEwExSource(f, "ForwardBackwardHalf");

        ActivateEwExSource(f, "HalfFull");
        f.Change(1, a => a with { Cast = f.Spell(37737u, 0.5, 6f, f.Center, 1) with { Rotation = 0.5f } });
        f.Frame(0.6);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(0.7, 37790u, 20, 100, f.Center);
        DeactivateEwExSource(f, "HalfFull");

        // 2. DawnOfAnAgeArenaChange (custom hollow diamond SDF check)
        ActivateEwExSource(f, "DawnOfAnAgeArenaChange");
        f.Change(1, a => a with { Cast = f.Spell(37783u, 0.8, 7f, f.Center, 1) });
        f.Frame(0.9);
        f.Change(1, a => a with { Cast = null });
        AfMap(f, 1.0, 0x0B, 0x00200010u);
        f.Frame(1.1);
        DeactivateEwExSource(f, "DawnOfAnAgeArenaChange");

        // 3. RegicidalRage (tank tethers)
        ActivateEwExSource(f, "RegicidalRage");
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)89, 1u)], Position = f.Center + new Vector3(-5f, 0f, 0f) });
        AfTether(f, 1.15, 100u, 89u, 1u);
        f.Change(101u, a => a with { Tethers = [new ReplayTether((ushort)89, 1u)], Position = f.Center + new Vector3(5f, 0f, 0f) });
        AfTether(f, 1.2, 101u, 89u, 1u);
        f.Change(100u, a => a with { Tethers = [] });
        f.Change(101u, a => a with { Tethers = [] });
        f.Frame(1.25);
        f.EffectAt(1.3, 39228u, 20, 100, f.Center);
        DeactivateEwExSource(f, "RegicidalRage");

        // 4. ForgedTrack + ForgedTrackKnockback
        ActivateEwExSource(f, "ForgedTrack");
        ActivateEwExSource(f, "ForgedTrackKnockback");
        AfMap(f, 1.4, 2, 0x00800040u);
        AfMap(f, 1.4, 5, 0x00020001u);
        f.Actors.Add(Cll1Fixture.Actor(41u, 0x42ABu, f.Center + new Vector3(-2.5f, 0f, -15f))
            with { Cast = f.Spell(37788u, 1.5, 10.9f, f.Center, 41u) with { Rotation = 0f } });
        f.Actors.Add(Cll1Fixture.Actor(42u, 0x42ABu, f.Center + new Vector3(7.5f, 0f, 15f))
            with { Cast = f.Spell(37788u, 1.5, 10.9f, f.Center, 42u) with { Rotation = MathF.PI } });
        f.Frame(1.6);
        f.Change(41u, a => a with { Cast = null });
        f.Change(42u, a => a with { Cast = null });
        f.EffectAt(1.7, 37789u, 20, 100, f.Center);
        f.EffectAt(1.7, 37763u, 20, 100, f.Center);
        f.EffectAt(1.7, 37766u, 20, 100, f.Center);
        f.EffectAt(1.7, 37767u, 20, 100, f.Center);
        DeactivateEwExSource(f, "ForgedTrackKnockback");
        DeactivateEwExSource(f, "ForgedTrack");

        // 5. DrumOfVollokPlatforms -> NWPlatformBounds + DrumOfVollok + DrumOfVollokKnockback + ChasmOfVollokFangLarge + ChasmOfVollokPlayer + AeroIII + DutysEdge + BurningChains
        ActivateEwExSource(f, "DrumOfVollokPlatforms");
        AfMap(f, 1.8, 0x0B, 0x00800040u);
        f.Frame(1.9);
        DeactivateEwExSource(f, "DrumOfVollokPlatforms");

        ActivateEwExSource(f, "DrumOfVollok");
        ActivateEwExSource(f, "DrumOfVollokKnockback");
        f.Change(20, a => a with { Cast = f.Spell(37775u, 2.0, 8f, f.Center, 101u) });
        f.Change(100, a => a with { Position = f.Center + new Vector3(1f, 0f, 0f) });
        f.Change(101, a => a with { Position = f.Center });
        f.Frame(2.1);
        f.Change(20, a => a with { Cast = null });
        DeactivateEwExSource(f, "DrumOfVollok");
        DeactivateEwExSource(f, "DrumOfVollokKnockback");

        ActivateEwExSource(f, "ChasmOfVollokFangLarge");
        var chasmPlayer = ActivateEwExSource(f, "ChasmOfVollokPlayer");
        chasmPlayer.GetType().GetField("Active")!.SetValue(chasmPlayer, true);
        f.Native.DtEx2SetChasmPlayerActive(true);
        f.Actors.Add(Cll1Fixture.Actor(43u, 0x42B8u, f.Center + new Vector3(5f, 0f, 5f))
            with { Cast = f.Spell(37779u, 2.2, 8f, f.Center + new Vector3(5f, 0f, 5f), 43u) with { Rotation = 0f } });
        AfIcon(f, 2.2, 185u, 102u);
        f.Frame(2.3);
        f.Change(43u, a => a with { Cast = null });
        DeactivateEwExSource(f, "ChasmOfVollokFangLarge");
        DeactivateEwExSource(f, "ChasmOfVollokPlayer");

        ActivateEwExSource(f, "AeroIII");
        f.Actors.Add(Cll1Fixture.Actor(44u, 0x42BEu, f.Center + new Vector3(1f, 0f, 0f)));
        f.Frame(2.4);
        DeactivateEwExSource(f, "AeroIII");

        ActivateEwExSource(f, "DutysEdge");
        f.EffectAt(2.5, 35567u, 20, 103u, f.Center);
        f.Frame(2.6);
        for (var i = 0; i < 4; ++i)
            f.EffectAt(2.7 + i * 0.1, 38055u, 20, 103u, f.Center);
        DeactivateEwExSource(f, "DutysEdge");

        ActivateEwExSource(f, "BurningChains");
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)128, 104u)] });
        AfTether(f, 3.1, 100u, 128u, 104u);
        f.Change(100u, a => a with { Tethers = [] });
        DeactivateEwExSource(f, "BurningChains");

        // Reset bounds for normal-arena checks
        f.Source!.Arena.Center = new(100f, 100f);
        var defaultBounds = f.Source.GetType().BaseType!.GetField("DefaultBounds")!.GetValue(f.Source)!;
        f.Source.Arena.Bounds = (ArenaBounds)defaultBounds;
        f.Native.DtEx2ResetArena(true);

        // 6. ProjectionOfTriumph + ProjectionOfTurmoil + BitterWhirlwind
        ActivateEwExSource(f, "ProjectionOfTriumph");
        f.Actors.Add(Cll1Fixture.Actor(45u, 0x4156u, f.Center) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(46u, 0x4157u, f.Center) with { Rotation = MathF.PI * 0.5f });
        f.Frame(3.2);
        f.EffectAt(3.3, 37771u, 45u, 100u, f.Center);
        DeactivateEwExSource(f, "ProjectionOfTriumph");

        ActivateEwExSource(f, "ProjectionOfTurmoil");
        f.Actors.Add(Cll1Fixture.Actor(47u, 0x42BDu, f.Center + new Vector3(0f, 0f, -5f)));
        EwExStatus(f, 3.4, 102u, 4047u, 0, 10f, true);
        f.Frame(3.5);
        EwExStatus(f, 3.6, 102u, 4047u, 0, 10f, false);
        DeactivateEwExSource(f, "ProjectionOfTurmoil");

        ActivateEwExSource(f, "BitterWhirlwind");
        f.Change(1, a => a with { TargetId = 100u, Cast = f.Spell(39229u, 3.7, 5f, f.Center, 1) });
        f.Change(20, a => a with { Cast = f.Spell(39230u, 3.7, 5f, f.Center, 100u) });
        f.Frame(3.8);
        f.Change(1, a => a with { TargetId = 101u, Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.EffectAt(3.9, 39230u, 20, 100u, f.Center);
        f.Frame(4.0);
        DeactivateEwExSource(f, "BitterWhirlwind");
    }
}
