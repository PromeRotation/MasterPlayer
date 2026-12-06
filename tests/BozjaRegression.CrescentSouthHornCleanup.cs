using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;

internal static partial class BozjaRegression
{
    private static void RunCrescentSouthHornCleanup(Action<string, Action> run)
    {
        run("Crescent CE115CursedConcern standard AOEs Earthquake Waterspout HoardWealth and CostOfLiving", CE115StandardAndCostOfLiving);
        run("Crescent CE115CursedConcern BuyersRemorse StayMove ForcedMarch and WhatreYouBuying", CE115RemorseAndBuying);
        run("Crescent FTB0SanguineRecluse dynamic SimpleBossModule arena Tartarean Cryptcall and hint-only Doom", FTB0SanguineRecluseParity);
    }

    private static void CE115CompareGoals(CastrumFixture f, AIHints source)
    {
        var native = f.Native.Navigation(f.NativeViewer).Where(z => z.Goal).ToArray();
        Check(source.GoalZones.Count == native.Length,
            $"CE115 GoalZones count mismatch: source={source.GoalZones.Count} native={native.Length}");
        for (var i = 0; i < native.Length; ++i)
        {
            var geometry = native[i].Shape!.Resolve(native[i].Origin, 0, null);
            for (var x = f.Center.X - 26; x <= f.Center.X + 26; x += 0.91f)
                for (var z = f.Center.Z - 26; z <= f.Center.Z + 26; z += 0.97f)
                {
                    var point = new Vector3(x, 0, z);
                    var score = geometry is IGoalPriorityGeometry scored ? scored.PriorityAt(point)
                        : geometry.Contains(point, 0) ? native[i].GoalPriority : 0;
                    Check(source.GoalZones[i](new(x, z)) == score,
                        $"CE115 goal {i} point={x:R},{z:R}: source={source.GoalZones[i](new(x, z))} native={score}");
                }
        }
        Check(source.InteractWithTarget?.InstanceID == f.Native.CE115InteractTarget(f.NativeViewer)?.Actor.Id,
            $"CE115 InteractWithTarget mismatch: source={source.InteractWithTarget?.InstanceID} native={f.Native.CE115InteractTarget(f.NativeViewer)?.Actor.Id}");
    }

    private static void CE115StandardAndCostOfLiving()
    {
        using var f = CrescentCEFixture(CE115CursedConcernCatalog.Definition);
        f.Frame(0);

        // Earthquake: 41528 cast delay 0.9s -> 41529 clears
        BomberStart(f, 0.5, 41528u, actor: 1, total: 5f, point: f.Center);
        f.Frame(1.0);
        BomberFinish(f, 5.8, actor: 1);
        f.Effect(6.2, 41529u, source: 20);
        f.Frame(6.3);

        // Waterspout: up to 8, MaxDangerColor = 1; plus 9th queued
        for (var i = 0; i < 9; ++i)
        {
            var aid = 30UL + (ulong)i;
            f.Actors.Add(Cll1Fixture.Actor(aid, 0x233C, f.Center + new Vector3(i * 2 - 8, 0, 4)));
            BomberStart(f, 7 + i * 0.2, 41527u, actor: aid, total: 8.3f, point: f.Center + new Vector3(i * 2 - 8, 0, 4));
        }
        f.Frame(9.0);
        for (var i = 0; i < 9; ++i)
            BomberFinish(f, 15.5 + i * 0.2, actor: 30UL + (ulong)i);

        // HoardWealth: up to 3 cones
        for (var i = 0; i < 4; ++i)
        {
            var aid = 50UL + (ulong)i;
            f.Actors.Add(Cll1Fixture.Actor(aid, 0x233C, f.Center));
            f.Change(aid, a => a with { Cast = f.Spell(43372u, 18 + i * 0.2, 6f, f.Center) with { Rotation = i * 0.7f } });
            f.Frame(18 + i * 0.2);
        }
        f.Frame(19.0);
        for (var i = 0; i < 4; ++i)
            BomberFinish(f, 24.5 + i * 0.2, actor: 50UL + (ulong)i);

        // CostOfLiving: non-immune vs immune
        f.Change(100, a => a with { Position = f.Center + new Vector3(5, 0, 0) });
        BomberStart(f, 26, 41522u, actor: 20, total: 7f, point: f.Center);
        f.Frame(27);
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(40)) { SlotIndex = 0 }] });
        f.Frame(28);
        f.Change(100, a => a with { Statuses = [] });
        BomberFinish(f, 33.5, actor: 20);
    }

    private static void CE115RemorseAndBuying()
    {
        using var f = CrescentCEFixture(CE115CursedConcernCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(201, 0x46E9, f.Center + new Vector3(-12, 0, 0)) with { Targetable = false }); // GemBlue
        f.Actors.Add(Cll1Fixture.Actor(202, 0x46E8, f.Center + new Vector3(12, 0, 0)) with { Targetable = false });  // GemRed
        f.Actors.Add(Cll1Fixture.Actor(203, 0x46EA, f.Center + new Vector3(0, 0, 12)) with { Targetable = false });  // Shell
        f.Actors.Add(Cll1Fixture.Actor(301, 0x1EBD40, f.Center + new Vector3(-5, 0, -5)) with { HitboxRadius = 0.5f, Targetable = true }); // FourGlintingCoins
        f.Actors.Add(Cll1Fixture.Actor(302, 0x1EBD3F, f.Center + new Vector3(5, 0, -5)) with { HitboxRadius = 0.5f, Targetable = true });  // TwoGlintingCoins
        f.Actors.Add(Cll1Fixture.Actor(303, 0x1EBD3E, f.Center + new Vector3(0, 0, -9)) with { HitboxRadius = 0.5f, Targetable = true });  // OneGlintingCoin
        f.Frame(0);

        // BuyersRemorseECFreeze Stay & Move
        f.Change(100, a => a with { TargetId = 1, Statuses = [new(4342, 0, 100, START.AddSeconds(8)) { SlotIndex = 0 }] });
        f.Frame(1);
        f.Change(100, a => a with { TargetId = 0 });
        f.Frame(1.5);
        f.Change(100, a => a with { Statuses = [new(4343, 0, 100, START.AddSeconds(8)) { SlotIndex = 0 }] });
        f.Frame(2);
        f.Change(100, a => a with { Position = a.Position + Vector3.UnitY });
        f.Frame(2.5);
        f.Tick(2.6);
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(3);

        // BuyersRemorseForcedMarch ignores KB immunity & publishes ForbiddenDirections + R15 ForbiddenZone
        f.Change(100, a => a with
        {
            Position = f.Center + new Vector3(18, 0, 6),
            Rotation = 0.4f,
            Statuses =
            [
                new(1209, 0, 100, START.AddSeconds(30)) { SlotIndex = 0 },
                new(4344, 0, 100, START.AddSeconds(10)) { SlotIndex = 1 },
            ],
        });
        f.Frame(4);
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(4.5);

        // WhatreYouBuying: cast visual -> tether 332 (price 5 -> bit4+bit1) -> Transporting 0x29 (1 coin) -> delta 4 -> Transporting 0x2F (5 coins) -> delta 0 invert SafeColor -> Icon -> Effect
        BomberStart(f, 5, 41515u, actor: 1, total: 20f, point: f.Center);
        f.Frame(5.2);
        f.Change(100, a => a with { Tethers = [new(332, 202)] }); // GemRed, required=5
        f.Frame(5.5);
        Check(f.Native.CE115CoinObjects(f.NativeViewer).Select(a => a.Actor.Oid).SequenceEqual([0x1EBD40u, 0x1EBD3Eu]),
            "WhatreYouBuying delta=5 draws Four+One coin foreground objects");
        f.Change(100, a => a with { Statuses = [new(4376, 0x29, 0, START.AddSeconds(30)) { SlotIndex = 0 }] }); // 1 coin -> delta=4
        f.Frame(6.0);
        Check(f.Native.CE115CoinObjects(f.NativeViewer).Select(a => a.Actor.Oid).SequenceEqual([0x1EBD40u]),
            "WhatreYouBuying delta=4 draws Four coin foreground object");
        f.Change(100, a => a with { Statuses = [new(4376, 0x2F, 0, START.AddSeconds(30)) { SlotIndex = 0 }] }); // 5 coins -> delta=0
        f.Frame(6.5);
        f.Frame(7.0, packet: new MechanicEventIcon(503, 0, 100), native: () => f.Region.Icon(100, 503, 0));
        BomberFinish(f, 25.3, actor: 1);
        f.Effect(25.5, 41516u, source: 20);
        f.Frame(25.6);

        // Cold activation check for WhatreYouBuying + BuyersRemorse
        using var cold = CrescentCEFixture(CE115CursedConcernCatalog.Definition, combat: false);
        cold.Actors.Add(Cll1Fixture.Actor(201, 0x46E9, cold.Center + new Vector3(-10, 0, 0)));
        cold.Actors.Add(Cll1Fixture.Actor(202, 0x46E8, cold.Center + new Vector3(10, 0, 0)));
        cold.Actors.Add(Cll1Fixture.Actor(203, 0x46EA, cold.Center + new Vector3(0, 0, 10)));
        cold.Actors.Add(Cll1Fixture.Actor(302, 0x1EBD3F, cold.Center + new Vector3(4, 0, -4)) with { HitboxRadius = 0.5f, Targetable = true });
        cold.Change(1, a => a with { Cast = cold.Spell(41515u, total: 20f, point: cold.Center) });
        cold.Change(100, a => a with
        {
            Tethers = [new(329, 201)],
            Statuses = [new(4343, 0, 100, START.AddSeconds(12)) { SlotIndex = 0 }],
        });
        cold.Frame(0);
        cold.Change(1, a => a with { InCombat = true });
        cold.Frame(1);
        Check(cold.Native.Active && cold.Native.Hints(cold.NativeViewer).Any(h => h.Text == "Fetch 2 more coins!" && h.Risky),
            "CE115 cold activation replays tether/status/buying AOE state");
    }

    private static void FTB0SanguineRecluseParity()
    {
        using var f = CrescentCEFixture(ForkedBloodSanguineRecluseCatalog.Definition);
        f.Change(1, a => a with { Position = new(50, 0, 50) });
        f.Change(100, a => a with { ClassJob = 24, Position = new(60, 0, 52) }); // WHM cleanser
        f.Change(101, a => a with { Position = new(63, 0, 54), Name = "AllyDps", ClassJob = 25 });
        f.Frame(0);

        // Dynamic SimpleBossModule center follows player
        f.Change(100, a => a with { Position = new(74, 0, 68) });
        f.Frame(1);

        // TartareanFlame donut
        BomberStart(f, 2, 43263u, actor: 1, total: 5f, point: new(60, 0, 52));
        f.Frame(3);
        BomberFinish(f, 7.3, actor: 1);

        // TartareanThunder (circle 20) triggers BOTH TartareanThunder & Cryptcall (cone 35, +3s delay); finish 43264 clears Thunder but NOT Cryptcall; finish 43265 clears Cryptcall
        f.Change(1, a => a with { Cast = f.Spell(43264u, 8, 5f, new(60, 0, 52)) with { Rotation = 1.1f } });
        f.Frame(8);
        f.Frame(9);
        BomberFinish(f, 13.3, actor: 1);
        f.Frame(14);
        f.Change(1, a => a with { Cast = f.Spell(43265u, 14.5, 1f, new(60, 0, 52)) with { Rotation = 1.1f } });
        f.Frame(14.5);
        f.Frame(15);
        BomberFinish(f, 15.8, actor: 1);

        // Doom (SID 3364) hint-only check for cleanser self, cleanser on ally, and non-cleanser self
        f.Change(100, a => a with { Statuses = [new(3364, 0, 1, START.AddSeconds(25)) { SlotIndex = 0 }] });
        f.Frame(17);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(101, a => a with { Statuses = [new(3364, 0, 1, START.AddSeconds(25)) { SlotIndex = 0 }] });
        f.Frame(18);
        f.Change(100, a => a with { ClassJob = 25, Statuses = [new(3364, 0, 1, START.AddSeconds(25)) { SlotIndex = 0 }] });
        f.Change(101, a => a with { Statuses = [] });
        f.Frame(19);

        // Out-of-combat reset check (!InCombat resets SimpleBossModule)
        f.Change(1, a => a with { InCombat = false });
        f.Frame(20);
        Check(!f.Native.Active, "FTB0SanguineRecluse !InCombat resets SimpleBossModule");
    }
}
