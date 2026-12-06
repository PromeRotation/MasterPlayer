using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunAllianceFinish(Action<string, Action> run)
    {
        run("AllianceFinish A32Llymlaen full mechanics arena corridor kb exaflare stack spread parity", LlymlaenFullTest);
        run("AllianceFinish A32Llymlaen cold activation and reset", LlymlaenColdReset);
        run("AllianceFinish A33Oschon P1 and P2 transition knockback exaflare stack bait parity", OschonFullTest);
        run("AllianceFinish A33Oschon cold activation and phase2 reset", OschonColdReset);
        run("AllianceFinish A34Eulogia arena quintessence fans hydro hieroglyph trident exaflare kb parity", EulogiaFullTest);
        run("AllianceFinish A34Eulogia cold activation and reset", EulogiaColdReset);
        run("AllianceFinish A33RedGirl P0 wipe point baits diffuse P1 intermission priority P2 childsplay parity", RedGirlFullTest);
        run("AllianceFinish A33RedGirl cold activation phase transitions and reset", RedGirlColdReset);
    }

    private static CastrumFixture AllianceFinishFixture(BozjaDefinition def, bool combat = true)
    {
        var cfc = def.Key == "A33RedGirl" ? (ushort)779 : (ushort)962;
        var f = new CastrumFixture(combat, alliance: def) { ContentFinderOverride = cfc };
        for (var slot = 0; slot < 8; ++slot)
            f.Change((ulong)(100 + slot), a => a with { Position = f.Center + new Vector3((slot - 3.5f) * 2.5f, 0f, 5f) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, f.Center + new Vector3(-3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, f.Center + new Vector3(3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center + new Vector3(0f, 0f, -3f)));
        return f;
    }

    private static BossComponent ActivateAllianceFinishSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateAllianceFinishRule(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void DeactivateAllianceFinishSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.DeactivateAllianceFinishRule(name);
    }

    private static void AfMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

    private static void AfIcon(CastrumFixture f, double at, uint icon, ulong target, ulong source = 0)
        => f.Frame(at, packet: new MechanicEventIcon(icon, source == 0 ? target : source, target),
            native: () => f.Region.Icon(source == 0 ? target : source, icon, target));

    private static void AfTether(CastrumFixture f, double at, ulong source, uint id, ulong target)
        => f.Frame(at, packet: new MechanicEventTether(source, id, target),
            native: () => f.Region.Tether(source, id, target));

    private static void AfStart(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5f, Vector3? point = null, float rot = 0f, ulong target = 100)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point ?? f.Center, target) with { Rotation = rot } });
        f.Frame(at);
    }

    private static void SetImmuneStatus(CastrumFixture f, double at, ulong actorId, uint sid, double duration, bool gain)
    {
        f.Change(actorId, a =>
        {
            var list = a.Statuses.Where(s => s.Id != sid).ToList();
            if (gain)
                list.Add(new(sid, 0, 1, START.AddSeconds(at + duration)) { SlotIndex = 0 });
            return a with { Statuses = list.ToArray() };
        });
        f.Frame(at);
    }

    // ==================== A32 Llymlaen ====================
    private static void LlymlaenColdReset()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Llymlaen, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Llymlaen inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Llymlaen active on combat");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "Llymlaen completes cleanly");
    }

    private static void LlymlaenFullTest()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Llymlaen);
        var c = f.Center;
        f.Frame(0);
        for (var x = c.X - 24f; x <= c.X + 24f; x += 4f)
            for (var z = c.Z - 34f; z <= c.Z + 34f; z += 4f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Llymlaen default bounds parity at {x},{z}");

        // DireStraits + NavigatorsTrident + SurgingWaveCorridor + FrothingSea + SerpentsTide
        ActivateAllianceFinishSource(f, "DireStraits");
        AfStart(f, 2, 36045u, actor: 1, total: 6.5f, point: c, rot: 0f);
        AfStart(f, 3, 36046u, actor: 20, total: 8.3f, point: c, rot: MathF.PI);
        f.EffectAt(8.6, 34831u, 1, 100, c);
        BomberFinish(f, 8.7, actor: 1);
        f.EffectAt(11.4, 34832u, 20, 100, c);
        BomberFinish(f, 11.5, actor: 20);
        DeactivateAllianceFinishSource(f, "DireStraits");

        ActivateAllianceFinishSource(f, "NavigatorsTridentAOE");
        ActivateAllianceFinishSource(f, "NavigatorsTridentKnockback");
        ActivateAllianceFinishSource(f, "SurgingWaveFrothingSea");
        ActivateAllianceFinishSource(f, "SerpentsTide");
        f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, 12f) });
        AfStart(f, 12, 34833u, actor: 20, total: 7f, point: c, rot: 0f);
        AfStart(f, 13, 34853u, actor: 21, total: 5f, point: c + new Vector3(-20f, 0f, 25f), rot: MathF.PI * 0.5f);
        f.Frame(14);
        f.Effect(19.1, 34833u, source: 20);
        BomberFinish(f, 19.2, actor: 20);
        f.Effect(19.5, 34854u, source: 21);
        BomberFinish(f, 19.6, actor: 21);
        DeactivateAllianceFinishSource(f, "NavigatorsTridentAOE");
        DeactivateAllianceFinishSource(f, "NavigatorsTridentKnockback");
        DeactivateAllianceFinishSource(f, "SerpentsTide");

        // Corridor East + West bounds parity + SurgingWaveShockwave + FrothingSea + SeaFoam
        ActivateAllianceFinishSource(f, "SurgingWaveCorridor");
        ActivateAllianceFinishSource(f, "SurgingWaveAOE");
        ActivateAllianceFinishSource(f, "SurgingWaveShockwave");
        ActivateAllianceFinishSource(f, "SurgingWaveSeaFoam");
        AfMap(f, 20.0, 0x49, 0x08000400u); // East corridor + FrothingSea from east (-90 deg)
        ((BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen)f.Source!).Arena.Bounds = BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen.EastCorridorBounds;
        ((BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen)f.Source!).Arena.Center = BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen.EastCorridorBounds.Center;
        f.Native.EnterLlymlaenCorridor();
        f.Frame(20.5);
        for (var x = -22f; x <= 82f; x += 6f)
            for (var z = -932f; z <= -868f; z += 6f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Llymlaen EastCorridor parity at {x},{z}");

        f.Actors.Add(Cll1Fixture.Actor(40, 0x4029u, new(20f, 0f, -900f)));
        f.Change(100, a => a with { Position = new(10f, 0f, -900f) });
        AfStart(f, 21.0, 34835u, actor: 20, total: 3f, point: new(15f, 0f, -902f));
        AfStart(f, 21.1, 34836u, actor: 21, total: 3.5f, point: new(0f, 0f, -900f));
        f.Frame(22.0);
        // Check with Wind immunity active vs inactive
        SetImmuneStatus(f, 22.5, 100, 160u, 6d, true);
        f.Frame(23.0);
        SetImmuneStatus(f, 23.5, 100, 160u, 0d, false);
        f.Effect(24.1, 34835u, source: 20); BomberFinish(f, 24.2, actor: 20);
        f.Effect(24.7, 34836u, source: 21); BomberFinish(f, 24.8, actor: 21);
        f.Effect(25.0, 34826u, source: 22);
        f.Frame(25.5);
        f.Actors.RemoveAll(a => a.Id == 40);
        ((BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen)f.Source!).Arena.Bounds = BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen.DefaultBounds;
        ((BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen)f.Source!).Arena.Center = BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen.DefaultCenter;
        f.Native.ExitLlymlaenCorridor();
        DeactivateAllianceFinishSource(f, "SurgingWaveCorridor");
        DeactivateAllianceFinishSource(f, "SurgingWaveAOE");
        DeactivateAllianceFinishSource(f, "SurgingWaveShockwave");
        DeactivateAllianceFinishSource(f, "SurgingWaveSeaFoam");
        DeactivateAllianceFinishSource(f, "SurgingWaveFrothingSea");

        // WindRose + SeafoamSpiral + ToTheLast + TorrentialTrident + Stormwhorl + Stormwinds + DeepDiveNormal + Maelstrom + Strait
        ActivateAllianceFinishSource(f, "WindRose");
        ActivateAllianceFinishSource(f, "SeafoamSpiral");
        AfStart(f, 27.0, 34828u, actor: 1, total: 5f, point: c);
        AfStart(f, 27.2, 34829u, actor: 20, total: 5f, point: c);
        f.Frame(28.0);
        BomberFinish(f, 32.3, actor: 1); BomberFinish(f, 32.4, actor: 20);
        DeactivateAllianceFinishSource(f, "WindRose");
        DeactivateAllianceFinishSource(f, "SeafoamSpiral");

        ActivateAllianceFinishSource(f, "ToTheLast");
        AfStart(f, 34.0, 34838u, actor: 20, total: 5f, point: c + new Vector3(-5f, 0f, -30f), rot: MathF.PI * 0.5f);
        AfStart(f, 34.1, 34838u, actor: 21, total: 5f, point: c + new Vector3(5f, 0f, -30f), rot: -MathF.PI * 0.5f);
        f.Frame(35.0);
        f.Effect(39.1, 34840u, source: 20); BomberFinish(f, 39.2, actor: 20);
        f.Effect(41.0, 34840u, source: 21); BomberFinish(f, 41.1, actor: 21);
        DeactivateAllianceFinishSource(f, "ToTheLast");

        ActivateAllianceFinishSource(f, "DeepDiveNormal");
        AfStart(f, 43.0, 34841u, actor: 1, total: 5f, point: c, target: 100);
        f.Frame(44.0);
        f.EffectAt(48.1, 34841u, 1, 100, c);
        BomberFinish(f, 48.2, actor: 1);
        DeactivateAllianceFinishSource(f, "DeepDiveNormal");

        ActivateAllianceFinishSource(f, "Stormwhorl");
        ActivateAllianceFinishSource(f, "Stormwinds");
        AfStart(f, 50.0, 34846u, actor: 20, total: 4f, point: c + new Vector3(4f, 0f, 4f));
        AfStart(f, 50.1, 34847u, actor: 21, total: 5f, point: c, target: 100);
        AfStart(f, 50.1, 34847u, actor: 22, total: 5f, point: c, target: 101);
        f.Frame(51.0);
        BomberFinish(f, 54.2, actor: 20);
        f.EffectAt(55.2, 34847u, 21, 100, c); BomberFinish(f, 55.3, actor: 21);
        f.EffectAt(55.3, 34847u, 22, 101, c); BomberFinish(f, 55.4, actor: 22);
        DeactivateAllianceFinishSource(f, "Stormwhorl");
        DeactivateAllianceFinishSource(f, "Stormwinds");

        ActivateAllianceFinishSource(f, "TorrentialTridentAOE");
        f.EffectAt(57.0, 34843u, 20, 100, c + new Vector3(-8f, 0f, 0f));
        f.EffectAt(57.5, 34843u, 21, 100, c + new Vector3(8f, 0f, 0f));
        f.Frame(58.0);
        f.Effect(65.0, 34844u, source: 20);
        f.Effect(66.0, 34844u, source: 21);
        DeactivateAllianceFinishSource(f, "TorrentialTridentAOE");

        ActivateAllianceFinishSource(f, "Strait");
        AfStart(f, 67.0, 34897u, actor: 1, total: 6f, point: c, rot: 0f);
        f.Frame(68.0);
        BomberFinish(f, 73.2, actor: 1);
        DeactivateAllianceFinishSource(f, "Strait");
    }

    // ==================== A33 Oschon ====================
    private static void OschonColdReset()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Oschon, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Oschon inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Oschon active on combat");
        Check(f.Native.AllianceFinishTimeline?.StateId == f.Source.StateMachine.ActiveState?.ID, "Oschon P1 state parity");

        // Transition P1 -> P2 on LoftyPeaks cast
        AfStart(f, 1.0, 35239u, actor: 1, total: 5f, point: f.Center);
        Check(f.Native.AllianceFinishPhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "Oschon P1->P2 phase parity");

        // Spawn P2 boss while P1 still exists so BossP2 caches, then remove P1 and complete on P2 HP <= 1
        f.Actors.Add(Cll1Fixture.Actor(90, 0x406Fu, f.Center) with { Targetable = true, InCombat = true, Hp = 50000 });
        f.Frame(1.5);
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(2.0);
        Check(f.Native.Active && !f.Native.Completed, "Oschon remains active while P2 alive");
        f.Change(90, a => a with { Hp = 1 });
        f.Frame(2.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "Oschon completes on P2 HP <= 1");
    }

    private static void OschonFullTest()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Oschon);
        var c = f.Center;
        f.Frame(0);

        // P1: TrekShot, SwingingDraw, FlintedFoehn, SoaringMinuet, Arrow, Downhill + ClimbingShot KB
        ActivateAllianceFinishSource(f, "P1TrekShotN");
        ActivateAllianceFinishSource(f, "P1SwingingDraw");
        ActivateAllianceFinishSource(f, "P1FlintedFoehn");
        ActivateAllianceFinishSource(f, "P1SoaringMinuet1");
        ActivateAllianceFinishSource(f, "P1Arrow");
        ActivateAllianceFinishSource(f, "P1Downhill");
        ActivateAllianceFinishSource(f, "P1ClimbingShot");

        AfStart(f, 1.0, 35215u, actor: 20, total: 5f, point: c, rot: 0f);
        AfStart(f, 1.1, 35210u, actor: 21, total: 6.2f, point: c + new Vector3(0f, 0f, -20f), rot: 0f);
        f.Change(21, a => a with { Position = c + new Vector3(0f, 0f, -20f) });
        AfIcon(f, 1.5, 316u, 100);
        AfStart(f, 1.6, 36110u, actor: 1, total: 5f, point: c, rot: MathF.PI);
        AfStart(f, 1.7, 35229u, actor: 22, total: 4f, point: c, target: 100);
        AfStart(f, 1.8, 35233u, actor: 23, total: 4f, point: c + new Vector3(12f, 0f, 0f));
        AfStart(f, 1.9, 35216u, actor: 1, total: 5f, point: c);
        f.Change(100, a => a with { Position = c + new Vector3(8f, 0f, 0f) }); // KB goes right into Downhill or off edge
        f.Frame(2.5);
        BomberFinish(f, 6.2, actor: 20);
        BomberFinish(f, 6.7, actor: 22);
        BomberFinish(f, 6.8, actor: 23);
        BomberFinish(f, 6.9, actor: 1);
        DeactivateAllianceFinishSource(f, "P1TrekShotN");
        DeactivateAllianceFinishSource(f, "P1SwingingDraw");
        DeactivateAllianceFinishSource(f, "P1FlintedFoehn");
        DeactivateAllianceFinishSource(f, "P1SoaringMinuet1");
        DeactivateAllianceFinishSource(f, "P1Arrow");
        DeactivateAllianceFinishSource(f, "P1Downhill");
        DeactivateAllianceFinishSource(f, "P1ClimbingShot");
        AfStart(f, 7.0, 35239u, actor: 1, total: 5f, point: c); // LoftyPeaks -> P2 transition
        f.Actors.Add(Cll1Fixture.Actor(90, 0x406Fu, c) with { Targetable = true, InCombat = true, Hp = 100000 });
        f.Frame(8.0);
        Check(f.Native.AllianceFinishPhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1, "Oschon transitioned to P2");

        // P2: Arena shrink + PitonPull + Altitude + FlintedFoehn + WanderingShot + Arrow + ArrowTrail + WanderingVolley
        ((BossMod.Endwalker.Alliance.A33Oschon.A33Oschon)f.Source!).Arena.Bounds = new ArenaBoundsSquare(20f);
        f.Native.ShrinkOschonP2Arena();
        f.Frame(8.5);
        for (var x = -24f; x <= 24f; x += 4f)
            for (var z = 726f; z <= 774f; z += 4f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Oschon P2 shrunk bounds parity at {x},{z}");

        ActivateAllianceFinishSource(f, "P2PitonPull");
        ActivateAllianceFinishSource(f, "P2Altitude");
        ActivateAllianceFinishSource(f, "P2FlintedFoehn");
        ActivateAllianceFinishSource(f, "P2WanderingShot");
        ActivateAllianceFinishSource(f, "P2Arrow");
        ActivateAllianceFinishSource(f, "P2ArrowTrail");
        ActivateAllianceFinishSource(f, "P2WanderingVolleyDownhill");
        ActivateAllianceFinishSource(f, "P2WanderingVolleyAOE");
        ActivateAllianceFinishSource(f, "P2WanderingVolleyKnockback");

        AfStart(f, 9.0, 35243u, actor: 20, total: 5f, point: c + new Vector3(10f, 0f, 10f));
        AfStart(f, 9.1, 35249u, actor: 21, total: 4f, point: c + new Vector3(-5f, 0f, 0f));
        AfIcon(f, 9.2, 316u, 101);
        AfStart(f, 9.3, 36086u, actor: 90, total: 5f, point: new(0f, 0f, 740f));
        AfStart(f, 9.4, 35230u, actor: 22, total: 4f, point: c, target: 100);
        f.Change(23, a => a with { Position = new(-10f, 0f, 735f) });
        AfStart(f, 9.5, 35251u, actor: 23, total: 1.5f, point: new(-10f, 0f, 735f));
        f.Frame(10.0);
        f.EffectAt(11.5, 35252u, 23, 100, new(-10f, 0f, 740f));
        BomberFinish(f, 11.6, actor: 23);
        f.Frame(12.0);
        AfStart(f, 12.5, 35234u, actor: 20, total: 4f, point: c + new Vector3(15f, 0f, 0f));
        AfStart(f, 12.6, 35244u, actor: 90, total: 6f, point: c, rot: 0f);
        f.Change(100, a => a with { Position = c + new Vector3(6f, 0f, 0f) });
        f.Frame(13.5);
        BomberFinish(f, 18.8, actor: 90);
    }

    // ==================== A34 Eulogia ====================
    private static void EulogiaColdReset()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Eulogia, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Eulogia inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Eulogia active on combat");
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "Eulogia completes cleanly");
    }

    private static void EulogiaFullTest()
    {
        using var f = AllianceFinishFixture(ThaleiaCatalog.Eulogia);
        var c = f.Center;
        f.Frame(0);

        // ArenaChanges (Whorl small + Hieroglyphika square + Big restore)
        AfMap(f, 1.0, 0x1B, 0x00100001u);
        f.Frame(1.2);
        for (var x = c.X - 35f; x <= c.X + 35f; x += 7f)
            for (var z = c.Z - 35f; z <= c.Z + 35f; z += 7f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Eulogia small bounds parity at {x},{z}");

        AfStart(f, 2.0, 35395u, actor: 1, total: 5f, point: c);
        f.Frame(3.0);
        BomberFinish(f, 7.2, actor: 1);
        for (var x = c.X - 28f; x <= c.X + 28f; x += 7f)
            for (var z = c.Z - 28f; z <= c.Z + 28f; z += 7f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Eulogia square bounds parity at {x},{z}");

        AfMap(f, 8.0, 0x1B, 0x00080004u);
        f.Frame(8.2);

        // Quintessence + Sunbeam + DestructiveBolt + HandOfTheDestroyer + SoaringMinuet
        ActivateAllianceFinishSource(f, "Quintessence");
        AfMap(f, 9.0, 0x4C, 0x00020001u);
        AfStart(f, 9.2, 35338u, actor: 1, total: 7f, point: c);
        AfMap(f, 9.4, 0x50, 0x00020001u);
        AfStart(f, 9.5, 35339u, actor: 1, total: 7f, point: c);
        AfStart(f, 9.7, 35346u, actor: 1, total: 7f, point: c);
        f.Frame(10.5);
        AfStart(f, 17.0, 35354u, actor: 20, total: 4.8f, point: c);
        BomberFinish(f, 22.0, actor: 20);
        DeactivateAllianceFinishSource(f, "Quintessence");

        ActivateAllianceFinishSource(f, "Sunbeam");
        ActivateAllianceFinishSource(f, "DestructiveBolt");
        AfStart(f, 23.0, 35329u, actor: 20, total: 5f, point: c, target: 100);
        AfStart(f, 23.1, 36093u, actor: 21, total: 5f, point: c, target: 101);
        f.Frame(24.0);
        BomberFinish(f, 28.2, actor: 20);
        BomberFinish(f, 28.3, actor: 21);
        DeactivateAllianceFinishSource(f, "Sunbeam");
        DeactivateAllianceFinishSource(f, "DestructiveBolt");

        // LovesLight + SolarFans + RadiantRhythm + RadiantFlourish
        ActivateAllianceFinishSource(f, "LovesLight");
        ActivateAllianceFinishSource(f, "SolarFans");
        ActivateAllianceFinishSource(f, "RadiantRhythm");
        ActivateAllianceFinishSource(f, "RadiantFlourish");
        AfStart(f, 29.0, 35379u, actor: 20, total: 6f, point: c, rot: 0f);
        AfStart(f, 29.1, 35380u, actor: 21, total: 8f, point: c, rot: MathF.PI * 0.5f);
        f.Change(22, a => a with { Position = c + new Vector3(-25f, 0f, 0f) });
        AfStart(f, 29.2, 35388u, actor: 22, total: 4f, point: c + new Vector3(25f, 0f, 0f));
        f.Frame(30.5);
        BomberFinish(f, 33.4, actor: 22);
        BomberFinish(f, 35.1, actor: 20);
        f.Effect(36.0, 35393u, source: 22);
        BomberFinish(f, 37.2, actor: 21);
        DeactivateAllianceFinishSource(f, "LovesLight");
        DeactivateAllianceFinishSource(f, "SolarFans");
        DeactivateAllianceFinishSource(f, "RadiantRhythm");
        DeactivateAllianceFinishSource(f, "RadiantFlourish");

        // Hydrostasis + Hieroglyphika + MatronsBreath + TorrentialTrident + Byregot + Thousandfold + AsAboveSoBelow + ClimbingShot
        ActivateAllianceFinishSource(f, "Hydrostasis");
        f.Change(20, a => a with { Position = c + new Vector3(10f, 0f, 0f) });
        f.Change(21, a => a with { Position = c + new Vector3(-10f, 0f, 0f) });
        f.Change(22, a => a with { Position = c + new Vector3(0f, 0f, 10f) });
        AfStart(f, 38.0, 35384u, actor: 20, total: 7f);
        AfStart(f, 38.1, 35385u, actor: 21, total: 10f);
        AfStart(f, 38.2, 35386u, actor: 22, total: 13f);
        f.Frame(39.0);
        SetImmuneStatus(f, 40.0, 100, 160u, 8d, true);
        f.Frame(40.5);
        SetImmuneStatus(f, 41.0, 100, 160u, 0d, false);
        BomberFinish(f, 45.2, actor: 20); BomberFinish(f, 48.3, actor: 21); BomberFinish(f, 51.4, actor: 22);
        DeactivateAllianceFinishSource(f, "Hydrostasis");

        ActivateAllianceFinishSource(f, "Hieroglyphika");
        AfIcon(f, 52.0, 487u, 1);
        f.Frame(52.5);
        f.Effect(55.0, 35396u, source: 20);
        DeactivateAllianceFinishSource(f, "Hieroglyphika");

        ActivateAllianceFinishSource(f, "MatronsBreath");
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB845u, c + new Vector3(-10f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(42, 0x1EB843u, c));
        f.Frame(56.0);
        f.Effect(58.0, 35404u, source: 20);
        f.Actors.RemoveAll(a => a.Id is 41 or 42);
        DeactivateAllianceFinishSource(f, "MatronsBreath");

        ActivateAllianceFinishSource(f, "AsAboveSoBelow");
        ActivateAllianceFinishSource(f, "ClimbingShot");
        f.Change(20, a => a with { Position = c });
        AfStart(f, 60.0, 36096u, actor: 20, total: 5f, point: c, rot: 0f);
        AfStart(f, 60.1, 36106u, actor: 1, total: 6f, point: c);
        f.Frame(61.0);
        f.Effect(65.1, 36096u, source: 20);
        f.Effect(66.2, 35429u, source: 1);
        DeactivateAllianceFinishSource(f, "AsAboveSoBelow");
        DeactivateAllianceFinishSource(f, "ClimbingShot");
    }

    // ==================== A33 RedGirl ====================
    private static void RedGirlColdReset()
    {
        using var f = AllianceFinishFixture(RedGirlCatalog.Definition, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "RedGirl inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.AllianceFinishPhase == 0 && f.Source!.StateMachine.ActivePhaseIndex == 0, "RedGirl P0 active");

        // P0 -> P1 when RedSphere spawns (UpdateModule caches RedSphere on frame 1, transitions on frame 2)
        f.Actors.Add(Cll1Fixture.Actor(80, 0x32E9u, new(0f, 0f, 900f)) with { Targetable = true, InCombat = true });
        f.Frame(1.0);
        f.Frame(1.1);
        Check(f.Native.AllianceFinishPhase == 1 && f.Source.StateMachine.ActivePhaseIndex == 1, "RedGirl P0 -> P1 transition");

        // P1 -> P2 when BossP2 targetable
        f.Actors.Add(Cll1Fixture.Actor(90, 0x32BDu, f.Center) with { Targetable = true, InCombat = true, Hp = 100000 });
        f.Frame(2.0);
        f.Frame(2.1);
        Check(f.Native.AllianceFinishPhase == 2 && f.Source.StateMachine.ActivePhaseIndex == 2, "RedGirl P1 -> P2 transition");

        // Complete when BossP2 HP <= 1
        f.Change(90, a => a with { Hp = 1 });
        f.Frame(3.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "RedGirl completes cleanly");
    }

    private static void RedGirlFullTest()
    {
        using var f = AllianceFinishFixture(RedGirlCatalog.Definition);
        var c = f.Center;
        f.Frame(0);

        // P0: ArenaChanges (transition + inner hole + walls), WipeBlackWhite (single & dual), PointBlackWhite, Shock/Manipulate baits, DiffuseEnergy
        AfMap(f, 1.0, 0x1C, 0x00020001u); // transition warning
        f.Frame(4.2); // transition resolves -> DefaultArena with InnerSquare hole
        AfMap(f, 4.5, 0x1D, 0x00020001u); // Black wall
        AfMap(f, 4.6, 0x1E, 0x00800040u); // White wall
        f.Frame(5.0);
        for (var x = 824f; x <= 866f; x += 5.5f)
            for (var z = -872f; z <= -830f; z += 5.5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"RedGirl Default+Walls bounds parity at {x},{z}");

        // WipeBlackWhite (1 meteor then wall MapEffect -> 2 meteors then wall MapEffect)
        f.Change(20, a => a with { Position = new(835f, 0f, -873f) });
        AfStart(f, 6.0, 24588u, actor: 20, total: 10f);
        AfMap(f, 6.1, 0x1F, 0x00800040u); // White wall -> triggers 1-meteor WipeAOE
        f.Change(21, a => a with { Position = new(850f, 0f, -870f) });
        AfStart(f, 6.2, 24589u, actor: 21, total: 10f);
        AfMap(f, 6.3, 0x2F, 0x00020001u); // Black horizontal wall overlapping 0x1F strip -> 2-meteor intersection
        f.Frame(6.5);
        BomberFinish(f, 16.3, actor: 20); BomberFinish(f, 16.4, actor: 21);

        // PointBlackWhite (RenderFlags change -> 0)
        f.Actors.Add(Cll1Fixture.Actor(45, 0x32E4u, new(840f, 0f, -873f)) with { Rotation = MathF.PI * 0.5f, RenderFlags = 1 });
        f.Frame(17.0);
        f.Change(45, a => a with { RenderFlags = 0 });
        f.Frame(17.5);
        f.Effect(18.5, 24608u, source: 45);
        f.Actors.RemoveAll(a => a.Id == 45);

        // ShockWhiteBaitSlow, ShockBlackBait, ManipulateEnergy, CrueltyP1, GenerateBarrier1
        AfIcon(f, 19.0, 262u, 100);
        AfIcon(f, 19.1, 263u, 101);
        AfIcon(f, 19.2, 218u, 102);
        AfStart(f, 19.3, 24594u, actor: 1, total: 5f);
        AfStart(f, 19.4, 24584u, actor: 20, total: 4f, point: c, rot: 0f);
        f.Frame(20.0);
        f.EffectAt(21.0, 24591u, 1, 100, c);
        f.EffectAt(21.1, 24593u, 1, 101, c);
        f.EffectAt(21.2, 24602u, 1, 102, c);
        BomberFinish(f, 23.6, actor: 20);
        f.Effect(24.4, 24596u, source: 20);
        BomberFinish(f, 24.5, actor: 1);

        // P1 Intermission: spawn RedSphere first, tick once to enter Phase 1, then spawn the 8 walls
        f.Actors.Add(Cll1Fixture.Actor(80, 0x32E9u, new(0f, 0f, 900f)) with { Targetable = true, InCombat = true });
        f.Frame(25.4);
        f.Frame(25.5);
        for (var i = 0; i < 8; ++i)
            f.Actors.Add(Cll1Fixture.Actor(200 + (ulong)i, (i % 2 == 0) ? 0x32EBu : 0x32ECu, new(-6f + (i % 2) * 12f, 0f, 886f + i * 3f)));
        f.Actors.Add(Cll1Fixture.Actor(210, 0x32E7u, new(0f, 0f, 905f)) with { Targetable = true, InCombat = true });
        f.Change(100, a => a with { Position = new(0f, 0f, 900f) });
        f.Frame(26.0);
        for (var x = -24f; x <= 24f; x += 6f)
            for (var z = 854f; z <= 946f; z += 8f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"RedGirl Intermission VirusArena1 bounds parity at {x},{z}");
        AfStart(f, 26.5, 24973u, actor: 80, total: 6f, point: new(0f, 0f, 900f));
        Check(f.Native.RedGirlTargetPriority(f.Native.Actors[100], f.Native.Actors[210].Actor) == 2,
            "RedGirl intermission Pylon priority 2");
        f.Change(200, a => a with { Hp = 0, Dead = true });
        f.Frame(27.0); // test wall removal with Offset(-0.5f)
        for (var x = -24f; x <= 24f; x += 6f)
            for (var z = 854f; z <= 946f; z += 8f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"RedGirl Intermission post-wall-death Offset(-0.5f) bounds parity at {x},{z}");
        BomberFinish(f, 32.6, actor: 80);

        // P2: BossP2 -> DiffuseEnergy tethered + Explosion + ChildsPlay
        f.Actors.Add(Cll1Fixture.Actor(90, 0x32BDu, c) with { Targetable = true, InCombat = true, Hp = 100000 });
        f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, 5f) });
        f.Actors.Add(Cll1Fixture.Actor(46, 0x32BCu, c + new Vector3(10f, 0f, 0f)));
        f.Frame(33.9);
        f.Frame(34.0);

        AfStart(f, 35.0, 24614u, actor: 20, total: 15f, point: c + new Vector3(0f, 0f, -10f));
        AfTether(f, 35.1, 46, 149u, 90);
        AfTether(f, 35.1, 100, 149u, 90);
        AfStart(f, 35.2, 24612u, actor: 90, total: 10f);
        AfIcon(f, 35.4, 167u, 46);
        f.Frame(36.0);
        // Advance time into Explosion 5s risky window
        f.Frame(46.0);
        SetImmuneStatus(f, 46.5, 100, 1681u, 6d, true);
        f.Frame(47.0);
        SetImmuneStatus(f, 47.5, 100, 1681u, 0d, false);
        BomberFinish(f, 50.5, actor: 20);
        BomberFinish(f, 50.6, actor: 90);
    }
}
