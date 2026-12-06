using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtNormalRaidsFinal(Action<string, Action> run)
    {
        run("BlackCatNormal source standard parameters cold finish and ExtraCastTime", BlackCatStandard);
        run("BlackCatNormal source ArenaChanges Mouser OneTwoPaw BlackCatCrossing PredaceousPounce", BlackCatArenaAndPaws);
        run("BlackCatNormal source ElevateAndEviscerate Shockwave and Overshadow", BlackCatElevateAndOvershadow);
        run("TyrantNormal source standard parameters ExtraCastTime and dynamic AOEs", TyrantStandardAndAoes);
        run("TyrantNormal source VoidStardust RawSteel MassiveMeteor ForegoneFatality GreatWallOfFire", TyrantSpreadsTanksTethers);
        run("TyrantNormal source LineOfSight comets ExplosionTower FlatlinerKnockUp HeartbreakKick", TyrantSightTowersKnockbacks);
        run("LindwurmNormal source standard parameters ArenaChanges SerpentineScourge Splattershed", LindwurmStandardAndArena);
        run("LindwurmNormal source CruelCoil DonutSegmentV and Burst EAnim", LindwurmCruelCoilAndBurst);
        run("LindwurmNormal source FleshTele ForbiddenDirections and Grotesquerie variants", LindwurmFleshAndGrotesquerie);
    }

    private static CastrumFixture BlackCatFixture(bool combat = true)
        => new(combat, alliance: BlackCatNormalCatalog.Definition) { ContentFinderOverride = 985 };

    private static CastrumFixture TyrantFixture(bool combat = true)
        => new(combat, alliance: TyrantNormalCatalog.Definition) { ContentFinderOverride = 1072 };

    private static CastrumFixture LindwurmFixture(bool combat = true)
        => new(combat, alliance: LindwurmNormalCatalog.Definition) { ContentFinderOverride = 1074 };

    private static void StartRotated(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5, Vector3? point = null, ulong target = 100, float rotation = 0)
    {
        var cast = f.Spell(action, at, total, point, target) with { Rotation = rotation };
        f.Change(actor, a => a with { Rotation = rotation, Cast = cast });
        f.Frame(at);
    }

    private static void SetActorStatus(CastrumFixture f, double at, ulong actorId, uint sid, ushort param = 0, double duration = 5, bool gain = true)
    {
        if (gain)
            f.Change(actorId, a => a with { Statuses = [new(sid, param, 1, START.AddSeconds(at + duration)) { SlotIndex = 0 }] });
        else
            f.Change(actorId, a => a with { Statuses = [] });
        f.Frame(at);
    }

    private static void SetActorTether(CastrumFixture f, double at, ulong sourceId, uint tetherId, ulong targetId)
        => f.Frame(at, packet: new MechanicEventTether(sourceId, tetherId, targetId),
            native: () => f.Region.Tether(sourceId, tetherId, targetId));

    private static void BlackCatStandard()
    {
        foreach (var rule in BlackCatNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = BlackCatFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        foreach (var extraAid in new uint[] { 37661, 37692 })
        {
            using var f = BlackCatFixture();
            BomberStart(f, 1, extraAid, total: 5.0f);
            f.Frame(20);
            BomberFinish(f, 21);
        }
    }

    private static void BlackCatArenaAndPaws()
    {
        using var f = BlackCatFixture();
        f.Frame(0);
        void CompareArena()
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "BlackCat arena center");
            Check(f.Source.Arena.Bounds.Radius == f.Native.SampleRadius, "BlackCat arena radius");
            for (var x = 78f; x < 122; x += 1.37f)
                for (var z = 78f; z < 122; z += 1.43f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"BlackCat bounds {x:R},{z:R}");
        }
        void Map(double at, byte index, uint state)
        {
            f.Frame(at, packet: new MechanicEventMapEffect(index, state),
                native: () => f.Region.MapEffect(index, state));
            CompareArena();
        }

        CompareArena();
        Map(1, 0x05, 0x00020001u); // tile 5 damaged
        Map(2, 0x05, 0x00200010u); // tile 5 broken -> custom asymmetric bounds
        Map(3, 0x0A, 0x00200010u); // tile 10 broken
        Map(4, 0x05, 0x01000004u); // tile 5 repaired
        Map(5, 0x0A, 0x00800004u); // all tiles repaired

        // Mouser: countDanger 3 -> 2 transition after 3 casts, removed on MapEffect, resets at 19
        for (var i = 0; i < 6; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center));
            BomberStart(f, 6 + i * 0.1, i % 2 == 0 ? 37653u : 39275u, (ulong)(30 + i), point: new(85 + (i % 4) * 10, 0, 85));
        }
        for (var i = 0; i < 4; ++i)
        {
            f.Effect(8 + i * 0.2, 38053, 30);
            Map(8.1 + i * 0.2, (byte)(i & 1), 0x00020001u);
        }

        // OneTwoPaw direct casts + leaping helper
        f.Actors.Add(Cll1Fixture.Actor(36, 0x233C, f.Center));
        StartRotated(f, 10, 37643, 30, rotation: 0, total: 9.8f);
        StartRotated(f, 10.5, 37642, 36, rotation: MathF.PI, total: 6.8f);
        BomberFinish(f, 17.5, 36);
        BomberFinish(f, 20.0, 30);

        f.Actors.Add(Cll1Fixture.Actor(37, 0x429E, new(110, 0, 100)));
        StartRotated(f, 21, 37663, 1, rotation: 0, total: 7f);
        BomberFinish(f, 28, 1);
        StartRotated(f, 28.5, 37668, 30, total: 0.8f);
        BomberFinish(f, 29, 30);
        StartRotated(f, 29.2, 37669, 36, total: 2.8f);
        BomberFinish(f, 30, 36);

        // BlackCatCrossing with LeapingAttacks + Status 2056 (extra 0x307 skipped, then 2193)
        f.Actors.Add(Cll1Fixture.Actor(38, 0x429E, new(90, 0, 100)));
        f.Frame(31);
        SetActorStatus(f, 31.1, 1, 2056, 0x307, 10);
        SetActorStatus(f, 31.2, 1, 2193, 0x2CC, 10);
        BomberStart(f, 32, 37673, 1, total: 7f);
        BomberFinish(f, 39, 1);
        for (var i = 0; i < 8; ++i)
        {
            var aid = i == 0 ? 37676u : 37677u;
            StartRotated(f, 40 + i * 0.4, aid, 30, total: 1f);
            BomberFinish(f, 40.2 + i * 0.4, 30);
        }

        // PredaceousPounce: 6 charges + 6 circles -> sorted + Danger on >= 3
        for (var i = 0; i < 6; ++i)
        {
            var cActor = (ulong)(40 + i * 2);
            var aActor = (ulong)(41 + i * 2);
            f.Actors.Add(Cll1Fixture.Actor(cActor, 0x233C, f.Center));
            f.Actors.Add(Cll1Fixture.Actor(aActor, 0x233C, f.Center));
            var chargeAid = new uint[] { 37682, 37684, 37686, 37688, 37690, 39630 }[i];
            var circleAid = new uint[] { 37683, 37685, 37687, 37689, 37691, 39631 }[i];
            BomberStart(f, 45 + i * 0.1, chargeAid, cActor, point: new(90 + i * 3, 0, 110), total: 2f + i * 2f);
            BomberStart(f, 45.05 + i * 0.1, circleAid, aActor, point: new(90 + i * 3, 0, 110), total: 3f + i * 2f);
        }
        for (var i = 0; i < 12; ++i)
            f.Effect(50 + i * 0.2, i % 2 == 0 ? 39268u : 37681u, 30);
    }

    private static void BlackCatElevateAndOvershadow()
    {
        using (var f = BlackCatFixture())
        {
            f.Frame(0);
            f.Change(20, a => a with { Position = new(96, 0, 104) });
            f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
            f.Frame(1, packet: new MechanicEventMapEffect(6, 0x00020001u), native: () => f.Region.MapEffect(6, 0x00020001u));
            SetActorTether(f, 2, 1, 267, 100);
            BomberStart(f, 3, 37655, 1, target: 100, total: 8f);
            BomberFinish(f, 11, 1);
            f.Effect(12, 39250, 30);

            // Non-viewer tether + dead target Impact clear
            SetActorTether(f, 13, 1, 268, 101);
            BomberStart(f, 14, 37655, 1, target: 101, total: 8f);
            BomberFinish(f, 22, 1);
            f.Change(101, a => a with { Dead = true, Hp = 0 }); f.Frame(23);
            f.Change(101, a => a with { Dead = false, Hp = 10000 }); f.Frame(24);

            // Shockwave post-MapEffect + immunity
            f.Frame(25, packet: new MechanicEventMapEffect(5, 0x00200010u), native: () => f.Region.MapEffect(5, 0x00200010u));
            BomberStart(f, 26, 37662, 30, point: new(100, 0, 100), total: 7f);
            SetActorStatus(f, 27, 100, 160, 0, 6);
            SetActorStatus(f, 28, 100, 160, 0, 0, gain: false);
            BomberFinish(f, 33, 30);
        }

        // Overshadow LineStack
        using (var f3 = BlackCatFixture())
        {
            f3.Frame(0);
            f3.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f3.Center));
            f3.EffectAt(1, 26708, 30, 101, f3.Center);
            f3.Frame(2);
            f3.EffectAt(6, 37658, 1, 101, f3.Center);
            f3.EffectAt(7, 26708, 30, 100, f3.Center);
            f3.EffectAt(12, 37658, 1, 100, f3.Center);
        }
    }

    private static void TyrantStandardAndAoes()
    {
        foreach (var rule in TyrantNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = TyrantFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        foreach (var extraAid in new uint[] { 46016, 46033, 46043, 46053, 46056, 46065, 46069, 46079 })
        {
            using var f = TyrantFixture();
            if (extraAid == 46053)
                f.Actors.Add(Cll1Fixture.Actor(40, 0x4AE9, new(92, 0, 100)) with { HitboxRadius = 2f });
            BomberStart(f, 1, extraAid, total: 5.0f);
            f.Frame(20);
            BomberFinish(f, 21);
        }

        using var d = TyrantFixture();
        d.Frame(0);
        d.Actors.Add(Cll1Fixture.Actor(30, 0x233C, d.Center));
        BomberStart(d, 1, 46006, 1, total: 5f);
        BomberFinish(d, 6, 1);

        d.Actors.Add(Cll1Fixture.Actor(41, 0x4AEB, new(92, 0, 95)));
        d.Frame(7);
        d.Actors.RemoveAll(a => a.Id == 41);
        d.Frame(8);

        StartRotated(d, 9, 46041, 30, point: new(100, 0, 100), rotation: 1.0f, total: 6f);
        d.Effect(15, 46041, 30);

        StartRotated(d, 16, 46069, 1, point: new(120, 0, 100), rotation: 0, total: 17.5f);
        d.Actors.Add(Cll1Fixture.Actor(31, 0x233C, d.Center));
        StartRotated(d, 17, 46056, 31, point: new(100, 0, 100), rotation: 0, total: 6f);
        d.Effect(23, 46056, 31);
        d.Change(100, a => a with { Position = new(124, 0, 100) }); d.Frame(24);
        BomberFinish(d, 25, 1);
        BomberStart(d, 26, 46006, 1, total: 5f);
        d.Effect(31, 46006, 1);
        BomberFinish(d, 31.1, 1);
    }

    private static void TyrantSpreadsTanksTethers()
    {
        using var f = TyrantFixture();
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Change(101, a => a with { Position = new(104, 0, 104) });

        BomberStart(f, 1, 46024, 1, total: 5f);
        f.Frame(2, packet: new MechanicEventIcon(630, 0, 100), native: () => f.Region.Icon(100, 630, 0));
        f.Frame(2.1, packet: new MechanicEventIcon(630, 0, 101), native: () => f.Region.Icon(101, 630, 0));
        for (var i = 0; i < 16; ++i)
            f.EffectAt(3 + i * 0.1, i % 2 == 0 ? 46026u : 46027u, 30, i < 15 ? 101u : 100u, f.Center);

        f.Frame(10, packet: new MechanicEventIcon(311, 0, 100), native: () => f.Region.Icon(100, 311, 0));
        f.EffectAt(11, 46018, 30, 100, f.Center);
        f.Frame(12, packet: new MechanicEventIcon(318, 0, 101), native: () => f.Region.Icon(101, 318, 0));
        f.EffectAt(13, 46051, 30, 101, f.Center);

        foreach (var (isTank, tBase) in new[] { (false, 15.0), (true, 21.0) })
        {
            f.Change(100, a => a with { ClassJob = isTank ? 19u : 24u });
            f.Frame(tBase, packet: new MechanicEventIcon(600, 0, 101), native: () => f.Region.Icon(101, 600, 0));
            f.Effect(tBase + 2, 46017, 1);
            f.Frame(tBase + 3, packet: new MechanicEventIcon(598, 0, 101), native: () => f.Region.Icon(101, 598, 0));
            f.Effect(tBase + 5, 46074, 1);
        }

        f.Actors.Add(Cll1Fixture.Actor(42, 0x4AEE, new(90, 0, 90)));
        SetActorTether(f, 27, 42, 356, 101);
        f.Change(100, a => a with { ClassJob = 19 }); f.Frame(28);
        SetActorTether(f, 29, 42, 0, 0);
        SetActorTether(f, 30, 42, 356, 100);
        f.Change(101, a => a with { Position = new(101, 0, 100) }); f.Frame(31);
        f.Effect(32, 46048, 42);
        SetActorTether(f, 33, 42, 0, 0);
    }

    private static void TyrantSightTowersKnockbacks()
    {
        using var f = TyrantFixture();
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x4AE9, new(92, 0, 100)) with { HitboxRadius = 2f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x4AE9, new(108, 0, 100)) with { HitboxRadius = 2f, Dead = true });

        BomberStart(f, 1, 46053, 1, point: new(100, 0, 100), total: 9f);
        f.Change(100, a => a with { Position = new(86, 0, 100) }); f.Frame(2);
        f.Change(100, a => a with { Position = new(96, 0, 100) }); f.Frame(3);
        BomberFinish(f, 10, 1);

        BomberStart(f, 11, 46215, 30, point: new(100, 0, 100), total: 4.5f);
        BomberFinish(f, 16, 30);

        for (var i = 0; i < 4; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), 0x233C, new(90 + i * 6, 0, 100)));
            BomberStart(f, 17, 46061, (ulong)(50 + i), point: new(90 + i * 6, 0, 100), total: 10f);
        }
        f.Change(100, a => a with { Position = new(91, 0, 100) }); f.Frame(18);
        SetActorStatus(f, 19, 100, 3054, 0, 6);
        SetActorStatus(f, 20, 100, 3054, 0, 0, gain: false);
        f.Effect(21, 46061, 50);

        BomberStart(f, 22, 47759, 30, point: new(100, 0, 100), total: 6f);
        BomberFinish(f, 28, 30);

        BomberStart(f, 29, 46079, 1, point: new(92, 0, 100), total: 6f);
        BomberFinish(f, 35, 1);
        BomberStart(f, 36, 46057, 1, point: new(92.4f, 0, 100), total: 4f);
        BomberFinish(f, 40, 1);
    }

    private static void LindwurmStandardAndArena()
    {
        foreach (var rule in LindwurmNormalCatalog.Definition.Rules.Where(r =>
            r.Kind != BozjaRuleKind.Artillery && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = LindwurmFixture(!cold);
                    BomberStart(f, 0, action, point: new(104, 0, 96));
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = new(95, 0, 103), Rotation = -1 }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        foreach (var extraAid in new uint[] { 46181, 46182, 46183, 46184, 46185, 46204, 46226, 47549, 47552 })
        {
            using var f = LindwurmFixture();
            BomberStart(f, 1, extraAid, total: 5.0f);
            f.Frame(20);
            BomberFinish(f, 21);
        }

        using var d = LindwurmFixture();
        d.Frame(0);
        for (var i = 0; i < 4; ++i)
        {
            d.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, d.Center));
            BomberStart(d, 1, (uint)(48090 + i), (ulong)(30 + i), point: new(85 + i * 10, 0, 85), total: 4f + i * 1.5f);
        }
        d.Actors.Add(Cll1Fixture.Actor(35, 0x233C, d.Center));
        BomberStart(d, 1.5, 48095, 35, point: new(100, 0, 85), total: 16.1f);
        d.Frame(9.0);
        d.Frame(9.5);
        for (var i = 0; i < 4; ++i) BomberFinish(d, 18 + i * 0.05, (ulong)(30 + i));
        BomberFinish(d, 18.5, 35);

        BomberStart(d, 20, 46181, 1, total: 6.5f);
        d.Frame(24);
        d.Effect(27, 47547, 30);

        BomberStart(d, 28, 46182, 1, total: 6.5f);
        d.Change(1, a => a with { Targetable = false }); d.Frame(29);
        d.Change(1, a => a with { Targetable = true }); d.Frame(30);

        BomberStart(d, 31, 47552, 1, total: 5.1f);
        d.Effect(38, 47557, 30);
        BomberStart(d, 39, 48096, 1, total: 5f);
        d.Effect(46, 48097, 30);

        void CompareArena()
        {
            Check(d.Source!.Arena.Center.ToVec3() == d.Native.Center, "Lindwurm arena center");
            Check(d.Source.Arena.Bounds.Radius == d.Native.SampleRadius, "Lindwurm arena radius");
            for (var x = 78f; x < 122; x += 1.41f)
                for (var z = 83f; z < 117; z += 1.37f)
                    Check(d.Source.Arena.InBounds(new(x, z)) == d.Native.Arena.Contains(new(x, 0, z), 0),
                        $"Lindwurm bounds {x:R},{z:R}");
        }
        var states = new uint[] { 0x00020001u, 0x00200010u, 0x10000004u, 0x02000100u, 0x08000400u, 0x00800004u };
        for (var i = 0; i < states.Length; ++i)
        {
            var s = states[i];
            d.Frame(47 + i, packet: new MechanicEventMapEffect(0x00, s), native: () => d.Region.MapEffect(0x00, s));
            CompareArena();
        }
        d.Actors.Add(Cll1Fixture.Actor(40, 0x4AF9, new(90, 0, 95)));
        d.Effect(55, 46202, 40);
        CompareArena();
    }

    private static void LindwurmCruelCoilAndBurst()
    {
        using var f = LindwurmFixture();
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EBF29, new(92, 0, 96)));
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EBF29, new(109, 0, 105)));

        f.Frame(1, packet: new MechanicEventEObjAnimation(40, 0x0010, 0x0020), native: () => f.Region.EAnim(40, 0x00100020u));
        f.Frame(1.1, packet: new MechanicEventEObjAnimation(41, 0x0010, 0x0020), native: () => f.Region.EAnim(41, 0x00100020u));
        f.Effect(8, 46191, 30);

        void CompareArena()
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, "Lindwurm coil center");
            Check(f.Source.Arena.Bounds.Radius == f.Native.SampleRadius, "Lindwurm coil radius");
            for (var x = 78f; x < 122; x += 1.53f)
                for (var z = 83f; z < 117; z += 1.49f)
                    Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"Lindwurm coil bounds {x:R},{z:R}");
        }
        BomberStart(f, 10, 46198, 30, point: f.Center, total: 40f);
        SetActorStatus(f, 11, 100, 2518, 0, 5);
        CompareArena();
        f.Frame(12, packet: new MechanicEventMapEffect(0x03, 0x00010001u), native: () => f.Region.MapEffect(0x03, 0x00010001u));
        CompareArena();
        f.Frame(13, packet: new MechanicEventMapEffect(0x0A, 0x00010001u), native: () => f.Region.MapEffect(0x0A, 0x00010001u));
        f.Effect(14, 46195, 1);
        CompareArena();
        f.Frame(15, packet: new MechanicEventMapEffect(0x07, 0x00010001u), native: () => f.Region.MapEffect(0x07, 0x00010001u));
        CompareArena();
        f.Effect(16, 46199, 30);
        CompareArena();
    }

    private static void LindwurmFleshAndGrotesquerie()
    {
        using var f = LindwurmFixture();
        f.Frame(0);
        f.Source!.Arena.Bounds.ScreenHalfSize = 150f;
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EBF29, new(93, 0, 100)));
        f.Frame(1, packet: new MechanicEventEObjAnimation(40, 0x0010, 0x0020), native: () => f.Region.EAnim(40, 0x00100020u));
        f.Change(100, a => a with { Position = new(110, 0, 102), Rotation = 0.7f });

        StartRotated(f, 2, 46189, 30, point: new(100, 0, 85), rotation: 0, total: 10.6f);
        SetActorStatus(f, 3, 100, 4747, 0, 5);
        SetActorStatus(f, 4, 100, 2345, 0, 3);
        SetActorStatus(f, 5, 100, 2345, 0, 0, gain: false);
        SetActorStatus(f, 6, 100, 4747, 0, 0, gain: false);
        SetActorStatus(f, 7, 100, 4748, 0, 5);
        f.Change(1, a => a with { Targetable = false }); f.Frame(8);
        f.Change(1, a => a with { Targetable = true }); f.Frame(9);
        f.Effect(10, 46191, 30);

        f.Frame(11, packet: new MechanicEventIcon(344, 0, 100), native: () => f.Region.Icon(100, 344, 0));
        f.EffectAt(12, 46227, 30, 100, f.Center);
        f.Frame(13, packet: new MechanicEventIcon(376, 0, 101), native: () => f.Region.Icon(101, 376, 0));
        f.EffectAt(14, 46208, 30, 101, f.Center);

        f.Frame(15, packet: new MechanicEventIcon(139, 0, 100), native: () => f.Region.Icon(100, 139, 0));
        SetActorStatus(f, 15.1, 100, 4749, 0, 5);
        SetActorStatus(f, 16, 100, 4749, 0, 0, gain: false);
        f.Frame(17, packet: new MechanicEventIcon(139, 0, 101), native: () => f.Region.Icon(101, 139, 0));
        f.EffectAt(18, 48371, 30, 101, f.Center);

        f.Frame(19, packet: new MechanicEventIcon(93, 0, 101), native: () => f.Region.Icon(101, 93, 0));
        f.EffectAt(20, 46212, 30, 101, f.Center);

        foreach (var extra in new[] { 0x408, 0x409, 0x40A, 0x40B })
        {
            var t = 21 + (extra - 0x408) * 3;
            SetActorStatus(f, t, 100, 2056, (ushort)extra, 6);
            SetActorStatus(f, t + 0.1, 101, 2056, 0x409, 6);
            f.Frame(t + 0.2, packet: new MechanicEventIcon(354, 0, 100), native: () => f.Region.Icon(100, 354, 0));
            f.Frame(t + 0.3, packet: new MechanicEventIcon(354, 0, 101), native: () => f.Region.Icon(101, 354, 0));
            f.Effect(t + 2, 46213, 30);
        }
    }
}
