using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunBozjaDuelsP2(Action<string, Action> run)
    {
        run("Bozja native Duel1Gabriel timeline MagitekCannonChase Voidzone MagitekMissile", Duel1GabrielCannonAndMissile);
        run("Bozja native Duel1Gabriel DynamicSensoryJammer EnhancedMobility Weakpoint Burst CruiseMissile", Duel1GabrielJammerMobilityCruise);
        run("Bozja native Duel4Dabog timeline LSlash RCometLCutter LLCRRayLCutter RLCRCometLCutter", Duel4DabogOpeningPhases);
        run("Bozja native Duel4Dabog CellDivision LWaveRBlaster ArmUnit RLCRRay RightArmRayBuffed Voidzone", Duel4DabogRayAndDivisions);
        run("Bozja native Duel5Menenius arena Tankbusters Mines GigaTempest GunberdShot", Duel5MeneniusMinesTempestGunberd);
        run("Bozja native Duel5Menenius MagitekImpetus Ruination ProactiveMunition ReactiveMunition SenseWeakness", Duel5MeneniusMarchRuinationMunitions);
    }

    private static CastrumFixture DuelP2Fixture(BozjaDefinition def, bool combat = true)
        => new(combat, alliance: def) { ContentFinderOverride = def.Territory == 975 ? (ushort)778 : (ushort)735 };

    private static void AssertRawAndArenaZonesParity(CastrumFixture f, string label,
        float minX, float maxX, float minZ, float maxZ, float stepX = 2.3f, float stepZ = 2.7f)
    {
        var sourceAi = new AIHints();
        foreach (var c in f.Source!.Components)
            c.AddAIHints(0, f.Viewer, default, sourceAi);
        var nativeZones = f.Native.NavigationForHost(f.NativeViewer).Where(z => !z.Obstacle && !z.Goal).ToArray();
        var nonJoinConverted = nativeZones.Where(z => z.Join == null)
            .SelectMany(z => f.Native.ConvertNavigation(z, f.Native.Center, f.Native.SampleRadius))
            .ToArray();
        var hasJoin = nativeZones.Any(z => z.Join != null);
        for (var x = minX; x <= maxX; x += stepX)
            for (var z = minZ; z <= maxZ; z += stepZ)
            {
                var p = new Vector3(x, 0f, z);
                var srcForbidden = sourceAi.ForbiddenZones.Any(fz => fz.shapeDistance.Contains(new(x, z)));
                var rawForbidden = nativeZones.Any(nz => nz.Distance(x, z) <= 0f);
                Check(srcForbidden == rawForbidden, $"{label} raw SDF parity {x:R},{z:R} (src={srcForbidden}, raw={rawForbidden})");
                if (!hasJoin && f.Native.Arena.Contains(p, 0f))
                {
                    var natForbidden = nonJoinConverted.Any(nz => nz.Contains(p));
                    Check(srcForbidden == natForbidden, $"{label} in-arena parity {x:R},{z:R} (src={srcForbidden}, nat={natForbidden})");
                }
            }
    }

    private static void AssertSourceNativeObstaclesParity(CastrumFixture f, string label,
        float minX, float maxX, float minZ, float maxZ)
    {
        var sourceAi = new AIHints();
        foreach (var c in f.Source!.Components) c.AddAIHints(0, f.Viewer, default, sourceAi);
        var nativeObs = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Obstacle)
            .SelectMany(z => f.Native.ConvertNavigation(z, f.Native.Center, f.Native.SampleRadius)).ToArray();
        Check(sourceAi.TemporaryObstacles.Count == nativeObs.Length,
            $"{label} obstacle count src={sourceAi.TemporaryObstacles.Count} nat={nativeObs.Length}");
        for (var x = minX; x <= maxX; x += 2.3f)
            for (var z = minZ; z <= maxZ; z += 2.7f)
            {
                var p = new Vector3(x, 0f, z);
                var s = sourceAi.TemporaryObstacles.Any(o => o.Contains(new(x, z)));
                var n = nativeObs.Any(o => o.Contains(p));
                Check(s == n, $"{label} obstacle parity {x:R},{z:R} (src={s}, nat={n})");
            }
    }

    private static void Duel1GabrielCannonAndMissile()
    {
        using var f = DuelP2Fixture(Duel1GabrielCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 8f) });
        f.Frame(0);

        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Duel1 center");
        for (var x = 614f; x <= 648f; x += 2.3f)
            for (var z = 670f; z <= 704f; z += 2.7f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Duel1 circle bounds {x:R},{z:R}");

        // MagitekMissile 0x2DB8 capsule voidzone + obstacle (DeathPhase permanent)
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2DB8u, f.Center + new Vector3(-4f, 0f, -4f)) with { Rotation = 0.5f });
        f.Frame(1);
        AssertZonesParity(f, "Duel1 MagitekMissile capsules", _ => true, 616f, 646f, 672f, 702f);
        AssertSourceNativeObstaclesParity(f, "Duel1 MagitekMissile obstacle", 616f, 646f, 672f, 702f);
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Frame(2);

        // MagitekCannon (8.2s) -> 20108 (2s) -> Icon 197 -> 20109 -> 4x 20110 -> reset
        BomberStart(f, 8.2, 20108u, actor: 1, total: 2f, point: f.Center);
        f.Frame(9);
        f.Effect(10.2, 20108u, source: 1); BomberFinish(f, 10.3, actor: 1);
        Check(f.Native.DuelHas("MagitekCannonChase"), "Duel1 MagitekCannonChase active after 20108");

        f.Frame(11, packet: new MechanicEventIcon(197u, 100, 100), native: () => f.Region.Icon(100, 197u, 100));
        AssertZonesParity(f, "Duel1 MagitekCannonChase prey circle", _ => true, 616f, 646f, 672f, 702f);

        var cannonPos = f.Center + new Vector3(1f, 0f, 6f);
        BomberStart(f, 12, 20109u, actor: 1, total: 2f, point: cannonPos);
        AssertZonesParity(f, "Duel1 MagitekCannonFirst cast + chaser", _ => true, 616f, 646f, 672f, 702f);
        f.EffectAt(14, 20109u, 1, 0, cannonPos); BomberFinish(f, 14.1, actor: 1);
        AssertZonesParity(f, "Duel1 MagitekCannonFirst event pred + chaser", _ => true, 616f, 646f, 672f, 702f);
        f.Actors.Add(Cll1Fixture.Actor(25, 0x1EB054u, cannonPos));
        f.Frame(14.5);
        AssertZonesParity(f, "Duel1 MagitekCannonVoidzone spawned pruned", _ => true, 616f, 646f, 672f, 702f);

        for (var step = 2; step <= 5; ++step)
        {
            var t = 14.5 + (step - 1) * 3.2;
            var p = f.Center + new Vector3(step, 0f, 4f);
            f.Change(100, a => a with { Position = p + new Vector3(0.5f, 0f, 0.5f) });
            BomberStart(f, t, 20110u, actor: 1, total: 2f, point: p);
            f.EffectAt(t + 2.0, 20110u, 1, 0, p); BomberFinish(f, t + 2.1, actor: 1);
        }
        Check(!f.Native.DuelHas("MagitekCannonChase") && f.Native.DuelCount("MagitekCannonVoidzone") == 0,
            "Duel1 MagitekCannon 5 casts deactivate chase and reset Voidzone NumCasts");
    }

    private static void Duel1GabrielJammerMobilityCruise()
    {
        using var f = DuelP2Fixture(Duel1GabrielCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 5f) });
        f.Frame(0);

        // Advance past first MagitekCannon via overdue (~10.2 + 7.1+1 + 4*(3.3+1) ~= 36s) or exact events:
        BomberStart(f, 8.2, 20108u, actor: 1, total: 2f, point: f.Center);
        f.Effect(10.2, 20108u, source: 1); BomberFinish(f, 10.3, actor: 1);
        for (var i = 1; i <= 5; ++i)
        {
            var aid = i == 1 ? 20109u : 20110u;
            var t = 11.0 + (i - 1) * 3.0;
            BomberStart(f, t, aid, actor: 1, total: 2f, point: f.Center);
            f.EffectAt(t + 2.0, aid, 1, 0, f.Center); BomberFinish(f, t + 2.1, actor: 1);
        }

        // DynamicSensoryJammer activates on enter; SID 1269 (5s) -> >3s (no text hint, Pyretic special mode), then <=3s (text hint!), then lose -> MissileLauncher
        f.Frame(26);
        Check(f.Native.DuelHas("DynamicSensoryJammer"), "Duel1 DynamicSensoryJammer entered");
        SetActorStatus(f, 27, 100, 1269u, duration: 5, gain: true);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!"), "Duel1 Jammer no hint while >3s left");
        Check(f.Native.DuelSpecialMode(f.NativeViewer)?.Mode == "Pyretic", "Duel1 Jammer Pyretic special mode");
        f.Frame(29.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!"), "Duel1 Jammer hint within 3s");
        Check(f.Native.DuelHas("MissileLauncher"), "Duel1 MissileLauncher activated on exit of Jammer start");
        SetActorStatus(f, 32.1, 100, 1269u, gain: false);
        Check(!f.Native.DuelHas("DynamicSensoryJammer"), "Duel1 DynamicSensoryJammer deactivated");

        BomberStart(f, 32.5, 20115u, actor: 1, total: 2f, point: f.Center);
        AssertZonesParity(f, "Duel1 MissileLauncher aoe", _ => true, 616f, 646f, 672f, 702f);
        f.Effect(34.5, 20115u, source: 1); BomberFinish(f, 34.6, actor: 1);
        Check(!f.Native.DuelHas("MissileLauncher"), "Duel1 MissileLauncher deactivated");

        // Solo EnhancedMobility (20111 -> KB)
        f.Frame(35);
        Check(f.Native.DuelHas("EnhancedMobility"), "Duel1 solo EnhancedMobility active");
        f.Change(1, a => a with { Position = f.Center + new Vector3(0f, 0f, -6f) });
        BomberStart(f, 35.5, 20111u, actor: 1, total: 4f, point: f.Center + new Vector3(0f, 0f, -6f), target: 100);
        AssertRawAndArenaZonesParity(f, "Duel1 EnhancedMobility solo SDInvertedRect", 616f, 646f, 672f, 702f);
        SetActorStatus(f, 36, 100, 160u, duration: 6, gain: true);
        AssertZonesParity(f, "Duel1 EnhancedMobility Surecast immune", _ => true, 616f, 646f, 672f, 702f);
        SetActorStatus(f, 36.5, 100, 160u, gain: false);
        f.Effect(39.5, 20111u, source: 1); BomberFinish(f, 39.6, actor: 1);

        // Next MagitekCannon + IntegratedScanner 2x -> EnhancedMobilityWeakpoint + Burst + 20111
        BomberStart(f, 40, 20108u, actor: 1, total: 2f, point: f.Center);
        f.Effect(42, 20108u, source: 1); BomberFinish(f, 42.1, actor: 1);
        for (var i = 1; i <= 5; ++i)
        {
            var aid = i == 1 ? 20109u : 20110u;
            var t = 42.5 + (i - 1) * 3.0;
            BomberStart(f, t, aid, actor: 1, total: 2f, point: f.Center);
            f.EffectAt(t + 2.0, aid, 1, 0, f.Center); BomberFinish(f, t + 2.1, actor: 1);
        }
        BomberStart(f, 58, 20113u, actor: 1, total: 4f, point: f.Center);
        f.Effect(62, 20113u, source: 1); BomberFinish(f, 62.1, actor: 1);
        Check(f.Native.DuelHas("EnhancedMobilityWeakpoint") && f.Native.DuelHas("Burst"), "Duel1 Scanner 2x activates Weakpoint & Burst");
        SetActorStatus(f, 62.5, 100, 1708u, duration: 20, gain: true);
        var towerPos = f.Center + new Vector3(4f, 0f, 0f);
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, towerPos));
        f.Frame(63);
        BomberStart(f, 63.2, 21480u, actor: 22, total: 5.5f, point: towerPos);
        BomberStart(f, 63.5, 20111u, actor: 1, total: 4f, point: f.Center + new Vector3(0f, 0f, -6f), target: 100);
        f.Change(100, a => a with { Position = towerPos, Rotation = 0f });
        f.Frame(64);
        Check(f.Native.EyesFor(f.NativeViewer).Count() == 1, "Duel1 EnhancedMobilityWeakpoint eye active");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Face open weakpoint to eye!"), "Duel1 Weakpoint danger hint");
        AssertRawAndArenaZonesParity(f, "Duel1 Burst + EnhancedMobility tower", 616f, 646f, 672f, 702f);
        f.Effect(67.5, 20111u, source: 1); BomberFinish(f, 67.6, actor: 1);
        f.Effect(68.7, 21480u, source: 22); BomberFinish(f, 68.8, actor: 22);
        // Second KB+Tower
        BomberStart(f, 70, 21480u, actor: 22, total: 5.5f, point: towerPos);
        BomberStart(f, 70.2, 20111u, actor: 1, total: 4f, point: f.Center, target: 100);
        f.Effect(74.2, 20111u, source: 1); BomberFinish(f, 74.3, actor: 1);
        f.Effect(75.5, 21480u, source: 22); BomberFinish(f, 75.6, actor: 22);

        // CruiseMissile (Prey 1253 -> 21398 proximity aoe)
        Check(f.Native.DuelHas("InfraredHomingMissileBait"), "Duel1 CruiseMissile bait active");
        SetActorStatus(f, 76, 100, 1253u, duration: 5, gain: true);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Bait away!"), "Duel1 Prey hint");
        AssertZonesParity(f, "Duel1 InfraredHomingMissileBait forbidden", _ => true, 616f, 646f, 672f, 702f);
        BomberStart(f, 80, 21398u, actor: 22, total: 6f, point: f.Center + new Vector3(12f, 0f, 0f));
        Check(f.Native.DuelHas("InfraredHomingMissile") && !f.Native.DuelHas("InfraredHomingMissileBait"),
            "Duel1 CruiseMissile swapped Bait for AOE");
        AssertZonesParity(f, "Duel1 InfraredHomingMissile aoe", _ => true, 616f, 646f, 672f, 702f);
        f.Effect(86, 21398u, source: 22); BomberFinish(f, 86.1, actor: 22);
        Check(!f.Native.DuelHas("InfraredHomingMissile"), "Duel1 CruiseMissile cleared");
    }

    private static void Duel4DabogOpeningPhases()
    {
        using var f = DuelP2Fixture(Duel4DabogCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 6f) });
        f.Frame(0);

        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Duel4 center");
        for (var x = 228f; x <= 272f; x += 2.3f)
            for (var z = 688f; z <= 732f; z += 2.7f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Duel4 circle bounds {x:R},{z:R}");

        // LSlash 24267 (180-deg cone, radius 10)
        BomberStart(f, 10.2, 24267u, actor: 1, total: 3f, point: f.Center);
        Check(f.Native.DuelHas("LeftArmSlash"), "Duel4 LeftArmSlash active");
        AssertZonesParity(f, "Duel4 LeftArmSlash cone", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(13.2, 24267u, source: 1); BomberFinish(f, 13.3, actor: 1);

        // RCometLCutter: 24257 (5s) -> 24251 Start (activates RightArmCometShort) -> 24258 tower
        BomberStart(f, 19.7, 24257u, actor: 1, total: 5f, point: f.Center);
        f.Effect(24.7, 24257u, source: 1); BomberFinish(f, 24.8, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233Cu, f.Center));
        f.Frame(25);
        BomberStart(f, 30.8, 24251u, actor: 1, total: 5f, point: f.Center);
        Check(f.Native.DuelHas("RightArmCometShort"), "Duel4 RightArmCometShort active on 24251 start");
        var towerLoc = f.Center + new Vector3(8f, 0f, 0f);
        BomberStart(f, 31.0, 24258u, actor: 20, total: 2f, point: towerLoc);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the tower!"), "Duel4 RightArmComet soak hint");
        f.Change(100, a => a with { Position = towerLoc + new Vector3(1f, 0f, 0f) });
        f.Frame(31.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "About to be knocked into danger!"), "Duel4 RightArmComet KB hint");
        f.Effect(33.0, 24258u, source: 20); BomberFinish(f, 33.1, actor: 20);
        Check(f.Native.DuelHas("LeftArmMetalCutterAOE") && !f.Native.DuelHas("RightArmCometShort"),
            "Duel4 LeftArmMetalCutterAOE active after Comet");

        // Cones 1 + Boss KB short 24255
        BomberStart(f, 33.5, 24253u, actor: 31, total: 2.3f, point: f.Center);
        f.Effect(35.8, 24251u, source: 1); BomberFinish(f, 35.9, actor: 1);
        Check(f.Native.DuelHas("LeftArmMetalCutterKnockbackShort"), "Duel4 CutterKB short active on 24251 finish");
        AssertZonesParity(f, "Duel4 LeftArmMetalCutter first cones", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(36.3, 24255u, source: 31);
        f.Effect(36.5, 24253u, source: 31); BomberFinish(f, 36.6, actor: 31);
        AssertZonesParity(f, "Duel4 LeftArmMetalCutter flipped cones 2", _ => true, 232f, 268f, 692f, 728f);
        BomberStart(f, 40.5, 24254u, actor: 31, total: 1f, point: f.Center);
        f.Effect(41.5, 24254u, source: 31); BomberFinish(f, 41.6, actor: 31);
        Check(!f.Native.DuelHas("LeftArmMetalCutterAOE"), "Duel4 LeftArmMetalCutterAOE cleared");

        // LLCRRayLCutter: 24249 -> 24270 (RightArmRayNormal) -> 24251 (LeftArmMetalCutterKnockbackLong + AOE) -> 24271 Circles
        BomberStart(f, 55, 24249u, actor: 1, total: 4f, point: f.Center);
        f.Effect(59, 24249u, source: 1); BomberFinish(f, 59.1, actor: 1);
        BomberStart(f, 62, 24270u, actor: 1, total: 4f, point: f.Center);
        f.Effect(66, 24270u, source: 1); BomberFinish(f, 66.1, actor: 1);
        Check(f.Native.DuelHas("RightArmRayNormal"), "Duel4 RightArmRayNormal active");
        BomberStart(f, 67, 24271u, actor: 20, total: 6.5f, point: f.Center + new Vector3(-5f, 0f, 0f));
        BomberStart(f, 69.5, 24251u, actor: 1, total: 5f, point: f.Center);
        f.Effect(74.5, 24251u, source: 1); BomberFinish(f, 74.6, actor: 1);
        AssertZonesParity(f, "Duel4 RightArmRayNormal overlapping Cutter", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(75.0, 24256u, source: 31);
        BomberStart(f, 75.1, 24253u, actor: 31, total: 0.4f, point: f.Center);
        f.Effect(75.5, 24253u, source: 31); BomberFinish(f, 75.6, actor: 31);
        f.Effect(77.5, 24271u, source: 20); BomberFinish(f, 77.6, actor: 20);
        BomberStart(f, 79, 24254u, actor: 31, total: 1f, point: f.Center);
        f.Effect(80, 24254u, source: 31); BomberFinish(f, 80.1, actor: 31);
    }

    private static void Duel4DabogRayAndDivisions()
    {
        using var f = DuelP2Fixture(Duel4DabogCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 6f) });
        f.Frame(0);

        // Drive timeline cleanly through opening phases to CellDivision (0x100000) and RLCRRay (0x140000):
        double t = 0;
        var currentCast = 0u;
        void DriveUntil(Func<bool> stop, Func<uint, uint>? castPick = null)
        {
            for (var guard = 0; guard < 200 && !stop(); ++guard)
            {
                var s = f.Source!.StateMachine.ActiveState!;
                Check(f.Native.DuelTimeline!.StateId == s.ID,
                    $"Timeline state mismatch at t={t:F2}: src={s.ID:X} nat={f.Native.DuelTimeline.StateId:X}");
                if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
                {
                    var group = s.ID & 0xFFFF0000u;
                    var low = s.ID & 0xFFFFu;
                    var aid = castPick?.Invoke(s.ID) ?? (group, low) switch
                    {
                        (_, 0) when f.Native.IsDuel4Dabog => group is 0 or 0x130000u or 0x160000u or 0x230000u or 0x260000u ? 24267u
                            : group is 0x10000u ? 24257u
                            : group is 0x20000u or 0x120000u ? 24249u
                            : group is 0x30000u or 0x140000u or 0x150000u ? 24250u
                            : group is 0x100000u or 0x200000u ? 24263u
                            : group is 0x110000u or 0x210000u ? 24268u
                            : 24267u,
                        (0x10000u, 0x100u) or (0x30000u, 0x100u) or (0x100000u, 0x11u) or (0x20000u, 0x20u) => 24251u,
                        (0x20000u, 0x10u) => 24270u,
                        (0x30000u, 0x10u) => 24257u,
                        (0x110000u, 0x100u) or (0x210000u, 0x100u) => 24266u,
                        (0x120000u, 0x10u) or (0x150000u, 0x10u) => 24261u,
                        (0x140000u, 0x10u) or (0x240000u, 0x10u) => 24272u,
                        _ => 24267u,
                    };
                    currentCast = aid;
                    t += 0.2;
                    BomberStart(f, t, aid, actor: 1, total: 4f, point: f.Center);
                    continue;
                }
                if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
                {
                    t += 0.2;
                    f.Effect(t, currentCast, source: 1);
                    BomberFinish(f, t + 0.1, actor: 1);
                    t += 0.1;
                    continue;
                }
                t += Math.Max(0.5, s.Duration + 1.1);
                f.Frame(t);
            }
            Check(stop(), $"Duel4 timed advance stopped before target state (cur={f.Source!.StateMachine.ActiveState!.ID:X})");
        }

        DriveUntil(() => f.Native.DuelHas("RightArmBlasterFragment"));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3262u, f.Center + new Vector3(-10f, 0f, 0f)));
        t += 0.1;
        f.Frame(t);
        BomberStart(f, t + 0.2, 24265u, actor: 30, total: 4f, point: f.Center + new Vector3(-10f, 0f, 0f));
        t += 0.2;
        AssertZonesParity(f, "Duel4 RightArmBlasterFragment", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(t + 4.0, 24265u, source: 30); BomberFinish(f, t + 4.1, actor: 30);
        t += 4.2;

        // Also check LWaveRBlaster (LeftArmWave 24269 + RightArmBlasterBoss 24266):
        DriveUntil(() => f.Source!.StateMachine.ActiveState!.ID == 0x110010u);
        BomberStart(f, t + 0.2, 24269u, actor: 20, total: 3f, point: f.Center + new Vector3(4f, 0f, 0f));
        t += 0.2;
        AssertZonesParity(f, "Duel4 LeftArmWave aoe", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(t + 3.0, 24269u, source: 20); BomberFinish(f, t + 3.1, actor: 20);
        t += 3.2;
        DriveUntil(() => f.Native.DuelHas("RightArmBlasterBoss"));
        BomberStart(f, t + 0.2, 24266u, actor: 1, total: 4f, point: f.Center);
        t += 0.2;
        AssertZonesParity(f, "Duel4 RightArmBlasterBoss", _ => true, 232f, 268f, 692f, 728f);
        f.Effect(t + 4.0, 24266u, source: 1); BomberFinish(f, t + 4.1, actor: 1);
        t += 4.2;

        DriveUntil(() => f.Native.DuelHas("RightArmRayBuffed"));

        // Spawn 4 AtomicSpheres (2 CCW = 157, 2 CW = 156) around arena edge (radius 14)
        var sPositions = new[]
        {
            f.Center + new Vector3(0f, 0f, -14f),
            f.Center + new Vector3(14f, 0f, 0f),
            f.Center + new Vector3(0f, 0f, 14f),
            f.Center + new Vector3(-14f, 0f, 0f),
        };
        var sIcons = new uint[] { 157u, 156u, 157u, 156u };
        for (var i = 0; i < 4; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x3263u, sPositions[i]));
        }
        t += 0.2;
        f.Frame(t);
        BomberStart(f, t + 0.1, 24273u, actor: 40, total: 10f, point: sPositions[0]);
        for (var i = 0; i < 4; ++i)
            f.Frame(t + 0.2 + i * 0.05, packet: new MechanicEventIcon(sIcons[i], 0, (ulong)(40 + i)),
                native: () => f.Region.Icon((ulong)(40 + i), sIcons[i], 0));
        Check(f.Native.DuelDabogRaySafeCircles().Any(), "Duel4 RightArmRayBuffed safe midpoint circles");
        AssertZonesParity(f, "Duel4 RightArmRayBuffed initial cross", _ => true, 232f, 268f, 692f, 728f);

        // First RightArmRayVoidzone 24275 -> activates RightArmRayVoidzone
        f.EffectAt(t + 9.0, 24275u, 40, 100, f.Center + new Vector3(0f, 0f, 6f));
        t += 9.1;
        f.Frame(t);
        Check(f.Native.DuelHas("RightArmRayVoidzone"), "Duel4 RightArmRayVoidzone activated on 24275");
        AssertZonesParity(f, "Duel4 RightArmRayVoidzone predicted", _ => true, 232f, 268f, 692f, 728f);
        f.Actors.Add(Cll1Fixture.Actor(45, 0x1EB1A4u, f.Center + new Vector3(0f, 0f, 6f)));
        f.Frame(t + 0.5);
        AssertZonesParity(f, "Duel4 RightArmRayVoidzone spawned 0x1EB1A4", _ => true, 232f, 268f, 692f, 728f);
    }

    private static void Duel5MeneniusMinesTempestGunberd()
    {
        using var f = DuelP2Fixture(Duel5MeneniusCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 8f) });
        f.Frame(0);

        Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Duel5 center");
        for (var x = -832f; x <= -788f; x += 2.3f)
            for (var z = 498f; z <= 542f; z += 2.7f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"Duel5 square bounds {x:R},{z:R}");

        // CallousCrossfire 23901 (at 13s) -> Tankbuster GlobalHint + PredictedDamage
        BomberStart(f, 13, 23901u, actor: 1, total: 4f, point: f.Center, target: 100);
        Check(f.Native.DuelHas("CallousCrossfire"), "Duel5 CallousCrossfire active");
        Check(f.Native.GlobalHints().Contains("Use Light Curtain / Reflect."), "Duel5 CallousCrossfire hint");
        f.Effect(17, 23901u, source: 1); BomberFinish(f, 17.1, actor: 1);
        Check(!f.Native.DuelHas("CallousCrossfire"), "Duel5 CallousCrossfire cleared");

        // BlueHiddenMines 23888 (spawn at caster pos) -> 23890 (clear)
        var minePos = f.Center + new Vector3(-5f, 0f, -5f);
        f.Change(20, a => a with { Position = minePos });
        f.Frame(18);
        f.Effect(19, 23888u, source: 20);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the mine!"), "Duel5 BlueHiddenMines soak hint");
        AssertRawAndArenaZonesParity(f, "Duel5 BlueHiddenMines join", -828f, -792f, 502f, 538f);
        Check(f.Native.DamageForHost(f.NativeViewer).Any(d => d.Type == "Raidwide"), "Duel5 BlueHiddenMines damage");
        f.Change(100, a => a with { Position = minePos });
        f.Frame(20);
        AssertRawAndArenaZonesParity(f, "Duel5 BlueHiddenMines soaking", -828f, -792f, 502f, 538f);
        f.Effect(21, 23890u, source: 20);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Soak the mine!"), "Duel5 BlueHiddenMines cleared");

        // RedHiddenMines 23889 (trigger r=3.6) -> 23892 (detonate r=8) -> 23873 (remove)
        var redPos = f.Center + new Vector3(6f, 0f, 6f);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233Cu, redPos));
        f.Frame(22);
        f.Effect(23, 23889u, source: 31);
        AssertZonesParity(f, "Duel5 RedHiddenMines armed 3.6", _ => true, -828f, -792f, 502f, 538f);
        BomberStart(f, 24, 23892u, actor: 1, total: 4f, point: f.Center);
        AssertZonesParity(f, "Duel5 RedHiddenMines detonating 8", _ => true, -828f, -792f, 502f, 538f);
        f.Effect(28, 23873u, source: 31);
        BomberFinish(f, 28.1, actor: 1);
        AssertZonesParity(f, "Duel5 RedHiddenMines cleared", _ => true, -828f, -792f, 502f, 538f);

        // GigaTempest: Small (X=-794, adv=-8 X) & Large (Z=536, adv=-8 Z) + verify upstream Z=504 (null) & X=-82 (+8 X) branches
        var smallStart = new Vector3(-794f, 0f, 520f);
        var largeStart = new Vector3(-810f, 0f, 536f);
        f.Actors.Add(Cll1Fixture.Actor(32, 0x233Cu, smallStart) with { Rotation = MathF.PI * 0.5f });
        f.Actors.Add(Cll1Fixture.Actor(33, 0x233Cu, largeStart) with { Rotation = 0f });
        f.Frame(30);
        f.Change(32, a => a with { Cast = f.Spell(23877u, 31, 5f, smallStart) with { Rotation = MathF.PI * 0.5f } });
        f.Change(33, a => a with { Cast = f.Spell(23876u, 31, 5f, largeStart) with { Rotation = 0f } });
        f.Frame(31);
        AssertZonesParity(f, "Duel5 GigaTempest start", _ => true, -828f, -792f, 502f, 538f);
        f.Effect(36.0, 23877u, source: 32);
        f.Effect(36.05, 23876u, source: 33);
        BomberFinish(f, 36.1, actor: 32);
        BomberFinish(f, 36.15, actor: 33);
        AssertZonesParity(f, "Duel5 GigaTempest step 1", _ => true, -828f, -792f, 502f, 538f);
        for (var step = 1; step < 5; ++step)
        {
            f.Change(32, a => a with { Position = smallStart + new Vector3(-step * 8f, 0f, 0f) });
            f.Change(33, a => a with { Position = largeStart + new Vector3(0f, 0f, -step * 8f) });
            f.Effect(36 + step * 0.9, 23879u, source: 32);
            f.Effect(36 + step * 0.9, 23878u, source: 33);
        }
        AssertZonesParity(f, "Duel5 GigaTempest cleared", _ => true, -828f, -792f, 502f, 538f);

        // Upstream quirk check 1: pos.Z == 504f emits 0 AOEs in upstream GigaTempest.cs:46
        var z504Pos = new Vector3(-810f, 0f, 504f);
        f.Actors.Add(Cll1Fixture.Actor(34, 0x233Cu, z504Pos) with { Rotation = 0f });
        f.Frame(40);
        f.Change(34, a => a with { Cast = f.Spell(23877u, 31, 2f, z504Pos) with { Rotation = 0f } });
        f.Frame(40.2);
        AssertZonesParity(f, "Duel5 GigaTempest Z=504 null branch", _ => true, -828f, -792f, 502f, 538f);
        f.Effect(41.0, 23877u, source: 34); BomberFinish(f, 41.1, actor: 34);

        // Upstream quirk check 2: pos.X == -82f emits +8 X exaflares in upstream GigaTempest.cs:47
        var x82Pos = new Vector3(-82f, 0f, 520f);
        f.Actors.Add(Cll1Fixture.Actor(35, 0x233Cu, x82Pos) with { Rotation = MathF.PI * 0.5f });
        f.Frame(41.5);
        f.Change(35, a => a with { Cast = f.Spell(23877u, 31, 2f, x82Pos) with { Rotation = MathF.PI * 0.5f } });
        f.Frame(41.7);
        AssertRawAndArenaZonesParity(f, "Duel5 GigaTempest X=-82 +8X branch", -96f, -40f, 504f, 536f);
        f.Effect(42.5, 23877u, source: 35); BomberFinish(f, 42.6, actor: 35);
        for (var step = 1; step < 5; ++step)
        {
            f.Change(35, a => a with { Position = x82Pos + new Vector3(step * 8f, 0f, 0f) });
            f.Effect(42.6 + step * 0.2, 23879u, source: 35);
        }
        AssertRawAndArenaZonesParity(f, "Duel5 GigaTempest X=-82 cleared", -96f, -40f, 504f, 536f);

        // GunberdShot: 23884 ("Dark Loaded") -> 23883 ("Windslicer Loaded") -> 23885 ("Knockback" + 10f KB line) -> 23886 ("Maintain Distance")
        BomberStart(f, 45, 23884u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Dark Loaded"), "Duel5 Dark Loaded global hint");
        f.Effect(49, 23884u, source: 1); BomberFinish(f, 49.1, actor: 1);
        BomberStart(f, 50, 23886u, actor: 1, total: 4f, point: f.Center, target: 100);
        Check(f.Native.GlobalHints().Contains("Maintain Distance"), "Duel5 Maintain Distance global hint");
        f.Effect(54, 23886u, source: 1); BomberFinish(f, 54.1, actor: 1);

        BomberStart(f, 55, 23883u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Windslicer Loaded"), "Duel5 Windslicer Loaded global hint");
        f.Effect(59, 23883u, source: 1); BomberFinish(f, 59.1, actor: 1);
        var windslicerRule = Duel5MeneniusCatalog.Definition.Rules.Single(r => r.Component == "GunberdShot");
        BomberStart(f, 60, 23885u, actor: 1, total: 4f, point: f.Center, target: 100);
        Check(f.Native.GlobalHints().Contains("Knockback"), "Duel5 Knockback global hint");
        Check(f.Native.DuelP2Movements(f.NativeViewer, windslicerRule).Any(), "Duel5 Windslicer KB movement");
        f.Effect(64, 23885u, source: 1); BomberFinish(f, 64.1, actor: 1);
        Check(!f.Native.GlobalHints().Contains("Knockback"), "Duel5 GunberdShot cleared");
    }

    private static void Duel5MeneniusMarchRuinationMunitions()
    {
        using var f = DuelP2Fixture(Duel5MeneniusCatalog.Definition);
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, 12f), Rotation = 0f });
        f.Frame(0);

        // MagitekImpetus: SID 1293 (Fwd, +Z, out of square bounds from +12 Z with +19.8 move!) + SID 1257 ForcedMarch
        var marchRule = Duel5MeneniusCatalog.Definition.Rules.Single(r => r.Component == "MagitekImpetus");
        SetActorStatus(f, 2, 100, 1293u, duration: 5, gain: true);
        Check(!f.Native.DuelP2Movements(f.NativeViewer, marchRule).Any(), "Duel5 MagitekImpetus respects 1s activationLimit");
        f.Frame(6.2);
        Check(f.Native.DuelP2Movements(f.NativeViewer, marchRule).Any(), "Duel5 MagitekImpetus movement within 1s");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Aim for safe spot!"), "Duel5 MagitekImpetus OOB hint");
        SetActorStatus(f, 6.5, 100, 1293u, gain: false);
        SetActorStatus(f, 6.6, 100, 1257u, duration: 3, gain: true);
        Check(f.Native.DuelP2Movements(f.NativeViewer, marchRule).Any(), "Duel5 MagitekImpetus active ForcedMarch");
        SetActorStatus(f, 9.7, 100, 1257u, gain: false);

        // ProactiveMunition: Icon 197 + 23897 -> 23898
        var chaserPos = f.Center + new Vector3(-4f, 0f, -4f);
        f.Change(20, a => a with { Position = chaserPos });
        f.Frame(10);
        f.Frame(11, packet: new MechanicEventIcon(197u, 100, 100), native: () => f.Region.Icon(100, 197u, 100));
        BomberStart(f, 11.5, 23897u, actor: 20, total: 5f, point: chaserPos);
        AssertZonesParity(f, "Duel5 ProactiveMunition start", _ => true, -828f, -792f, 502f, 538f);
        f.EffectAt(16.5, 23897u, 20, 100, chaserPos); BomberFinish(f, 16.6, actor: 20);
        for (var step = 1; step < 5; ++step)
        {
            var nextPos = f.Center + new Vector3(step, 0f, 10f);
            f.Change(100, a => a with { Position = nextPos });
            f.EffectAt(16.5 + step, 23898u, 20, 100, nextPos);
        }
        AssertZonesParity(f, "Duel5 ProactiveMunition cleared after 5", _ => true, -828f, -792f, 502f, 538f);

        // ReactiveMunition: SID 1072
        SetActorStatus(f, 22, 100, 1072u, duration: 3, gain: true);
        Check(f.Native.DuelSpecialMode(f.NativeViewer)?.Mode == "Pyretic", "Duel5 ReactiveMunition Pyretic special mode");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!"), "Duel5 ReactiveMunition Stay hint");
        SetActorStatus(f, 25, 100, 1072u, gain: false);

        // RuinationExaflare: 23881 -> 23882 x5
        f.Actors.Add(Cll1Fixture.Actor(25, 0x233Cu, f.Center + new Vector3(-8f, 0f, -8f)) with { Rotation = 0f });
        f.Frame(26);
        f.Change(25, a => a with { Cast = f.Spell(23881u, 27, 7f, f.Center + new Vector3(-8f, 0f, -8f)) with { Rotation = 0f } });
        f.Frame(27);
        AssertZonesParity(f, "Duel5 RuinationExaflare start", _ => true, -828f, -792f, 502f, 538f);
        f.Effect(34, 23881u, source: 25); BomberFinish(f, 34.1, actor: 25);
        for (var step = 1; step < 6; ++step)
        {
            f.Change(25, a => a with { Position = f.Center + new Vector3(-8f, 0f, -8f + step * 4f) });
            f.Effect(34 + step * 1.1, 23882u, source: 25);
        }
        AssertZonesParity(f, "Duel5 RuinationExaflare cleared after 6", _ => true, -828f, -792f, 502f, 538f);

        // Drive timeline to Ruination (0xA0000), SpiralScourge (0xB0000), and SenseWeakness (0x130000):
        var t = 42.0;
        var currentAid = 0u;
        for (var guard = 0; guard < 120 && !f.Native.DuelHas("SenseWeakness"); ++guard)
        {
            var s = f.Source!.StateMachine.ActiveState!;
            Check(f.Native.DuelTimeline!.StateId == s.ID,
                $"Duel5 timeline state mismatch at t={t:F2}: src={s.ID:X} nat={f.Native.DuelTimeline.StateId:X}");
            if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var aid = s.ID switch
                {
                    0 or 0xB0001 => 23901u,
                    0x10000 or 0x60000 or 0x90000 or 0x110000 => 23887u,
                    0x20000 or 0x150000 => 23875u,
                    0x30000 or 0x70000 or 0x140000 => 23884u,
                    0x40000 or 0x80000 or 0x170000 => 23886u,
                    0x50000 or 0x160000 => 23899u,
                    0xA0000 or 0x190000 => 23880u,
                    0xB0000 => 23900u,
                    0x100000 => 23896u,
                    0x120000 or 0x180000 => 23894u,
                    0x130000 or 0x1A0000 => 23893u,
                    0x1B0000 => 23892u,
                    _ => 23887u,
                };
                currentAid = aid;
                if (s.ID == 0x130000u)
                    f.Change(1, a => a with { TargetId = 100 });
                t += 0.2;
                BomberStart(f, t, aid, actor: 1, total: 4f, point: f.Center, target: 100);
                if (s.ID == 0xA0000u)
                {
                    Check(f.Native.DuelHas("RuinationCross"), "Duel5 RuinationCross active");
                    AssertZonesParity(f, "Duel5 RuinationCross aoe", _ => true, -828f, -792f, 502f, 538f);
                }
                else if (s.ID == 0xB0000u)
                {
                    Check(f.Native.DuelHas("SpiralScourge") && f.Native.GlobalHints().Contains("Use Manawall, Excellence, or Invuln."),
                        "Duel5 SpiralScourge tankbuster");
                }
                else if (s.ID == 0x130000u)
                {
                    Check(f.Native.DuelHas("SenseWeakness"), "Duel5 SenseWeakness active");
                    Check(f.Native.DuelSpecialMode(f.NativeViewer)?.Mode == "Freezing", "Duel5 SenseWeakness Freezing special mode");
                    Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Move!"), "Duel5 SenseWeakness Move hint");
                    t += 4.3;
                    f.EffectAt(t, 23893u, 1, 100, f.Center); BomberFinish(f, t + 0.1, actor: 1);
                    Check(!f.Native.DuelHas("SenseWeakness"), "Duel5 SenseWeakness cleared");
                    break;
                }
                continue;
            }
            if (s.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                t += 0.2;
                f.EffectAt(t, currentAid, 1, 100, f.Center);
                BomberFinish(f, t + 0.1, actor: 1);
                t += 0.1;
                continue;
            }
            t += 0.5;
            f.Frame(t);
        }
        Check(f.Source!.StateMachine.ActiveState?.ID is >= 0x130000u, "Duel5 reached SenseWeakness state");
    }
}
