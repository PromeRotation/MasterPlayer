using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunC03Aai(Action<string, Action> run)
    {
        foreach (var def in C03AaiCatalog.Definitions)
        {
            if (C03AaiCatalog.IsKetudukeKey(def))
            {
                run($"C03AAI {def.Key} crystals gale hydro blowing strewn roar angry seas timeline", () => C031KetudukeTest(def));
                run($"C03AAI {def.Key} cold activation and reset", () => C03AaiColdReset(def));
            }
            else if (C03AaiCatalog.IsLalaKey(def))
            {
                run($"C03AAI {def.Key} blight analysis planar spatial surge timeline", () => C032LalaTest(def));
                run($"C03AAI {def.Key} cold activation and reset", () => C03AaiColdReset(def));
            }
            else if (C03AaiCatalog.IsStaticeKey(def))
            {
                run($"C03AAI {def.Key} reload bombs dartboard balloon glitter fireworks chains timeline", () => C033StaticeTest(def));
                run($"C03AAI {def.Key} cold activation and reset", () => C03AaiColdReset(def));
            }
        }
    }

    private static CastrumFixture C03AaiFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def)
        {
            ContentFinderOverride = def.Territory == C03AaiCatalog.NORMAL_TERRITORY ? (ushort)979 : (ushort)980,
        };
        f.Party.RemoveAll(p => p.Slot >= 4);
        f.Actors.RemoveAll(a => a.Kind == 1 && a.Id >= 104);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, f.Center + new Vector3(-3f, 0f, 3f)));
        // PLD (tank), WHM (healer), MNK (melee DD), BLM (caster DD)
        uint[] jobs = [19u, 24u, 20u, 25u];
        for (var i = 0; i < 4; ++i)
        {
            var j = jobs[i];
            f.Change((ulong)(100 + i), a => a with { ClassJob = j, HitboxRadius = 0.5f, Position = f.Center + new Vector3((i - 1.5f) * 3f, 0f, 6f) });
        }
        return f;
    }

    private static void C03Start(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5f, Vector3? point = null, float rot = 0f, ulong target = 100)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point, target) with { Rotation = rot } });
        f.Frame(at);
    }

    private static void AssertC03AaiBounds(CastrumFixture f, string label, float span = 23f)
    {
        for (var x = f.Center.X - span; x <= f.Center.X + span; x += 2.3f)
            for (var z = f.Center.Z - span; z <= f.Center.Z + span; z += 2.7f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"{label} bounds parity at {x:R},{z:R}");
    }

    private static void C03AaiColdReset(BozjaDefinition def)
    {
        using var f = C03AaiFixture(def, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, $"{def.Key} inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, $"{def.Key} active on combat");
        Check(f.Native.C03AaiTimeline != null && f.Native.C03AaiTimeline.StateId == f.Source!.StateMachine.ActiveState!.ID,
            $"{def.Key} initial state id parity");

        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            $"{def.Key} completed on HP 0");
    }

    private static void C031KetudukeTest(BozjaDefinition def)
    {
        var s = def.Territory == C03AaiCatalog.SAVAGE_TERRITORY;
        using var f = C03AaiFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC03AaiBounds(f, $"{def.Key} initial bounds");

        var t = 9.4;
        // 1. TidalRoar (0..)
        var tidalAoe = s ? 35565u : 35541u;
        C03Start(f, t, 35540u, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 1.0;
        f.Effect(t, tidalAoe, source: 20);

        // 2. FlukeGale (0x10000..)
        var net1Aoe = s ? 35549u : 35502u;
        var rectOid = s ? 0x40A5u : 0x409Eu;
        var rectAoe = s ? 35548u : 35500u;
        var hydrofallAoe = s ? 35550u : 35511u;
        var hydrobulletAoe = s ? 35551u : 35514u;

        t += 8.5;
        C03Start(f, t, 35496u, actor: 1, total: 2.2f, point: c);
        t += 2.3;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(40, rectOid, c + new Vector3(-15f, 0f, -15f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(41, rectOid, c + new Vector3(5f, 0f, -15f)) with { Rotation = MathF.PI * 0.5f });
        t += 3.0;
        C03Start(f, t, 35501u, actor: 1, total: 4.1f, point: c);
        t += 4.2;
        BomberFinish(f, t, actor: 1);
        C03Start(f, t + 0.1, net1Aoe, actor: 20, total: 5f, point: c);
        t += 0.9;
        f.Effect(t, net1Aoe, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        SetActorStatus(f, t + 0.2, 100, 3743u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 101, 3743u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 102, 3788u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 103, 3788u, duration: 25, gain: true);

        t += 2.2;
        C03Start(f, t, 35508u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3747u, duration: 24, gain: true);
        t += 6.2;
        C03Start(f, t, 35505u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);

        t += 2.1;
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233Cu, c + new Vector3(-20f, 0f, -15f)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233Cu, c + new Vector3(-20f, 0f, 5f)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x233Cu, c + new Vector3(-20f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(33, 0x233Cu, c + new Vector3(-20f, 0f, 15f)));
        C03Start(f, t, 35506u, actor: 30, total: 8f, point: c + new Vector3(-20f, 0f, -15f), rot: MathF.PI * 0.5f);
        C03Start(f, t + 0.05, 35506u, actor: 31, total: 8f, point: c + new Vector3(-20f, 0f, 5f), rot: MathF.PI * 0.5f);
        C03Start(f, t + 0.10, 35507u, actor: 32, total: 10f, point: c + new Vector3(-20f, 0f, -5f), rot: MathF.PI * 0.5f);
        C03Start(f, t + 0.15, 35507u, actor: 33, total: 10f, point: c + new Vector3(-20f, 0f, 15f), rot: MathF.PI * 0.5f);
        t += 8.2;
        f.Effect(t, 35506u, source: 30); BomberFinish(f, t + 0.05, actor: 30);
        f.Effect(t + 0.10, 35506u, source: 31); BomberFinish(f, t + 0.15, actor: 31);
        t += 2.0;
        f.Effect(t, 35507u, source: 32); BomberFinish(f, t + 0.05, actor: 32);
        f.Effect(t + 0.10, 35507u, source: 33); BomberFinish(f, t + 0.15, actor: 33);
        t += 3.1;
        f.Effect(t, rectAoe, source: 40);
        f.Actors.RemoveAll(a => a.Id is 40 or 41);
        t += 0.2;
        f.Effect(t, hydrofallAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3743u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.1, 101, 3743u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.1, 102, 3788u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.1, 103, 3788u, duration: 0, gain: false);

        // 3. BlowingBubbles + Hydrobomb (0x20000..)
        var hydrobombAoe = s ? 35563u : 35537u;
        var exaOid = s ? 0x40A7u : 0x40A0u;
        t += 5.0;
        C03Start(f, t, 35512u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3748u, duration: 20, gain: true);
        SetActorStatus(f, t + 0.2, 101, 3748u, duration: 20, gain: true);
        t += 3.1;
        f.Effect(t, 35509u, source: 1);
        SetActorStatus(f, t + 0.2, 102, 3747u, duration: 22, gain: true);
        t += 3.1;
        C03Start(f, t, 35517u, actor: 1, total: 4.2f, point: c);
        t += 4.3;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(60, exaOid, c + new Vector3(-8f, 0f, 0f)));
        t += 5.0;
        C03Start(f, t, 35536u, actor: 1, total: 2.2f, point: c);
        t += 2.3;
        BomberFinish(f, t, actor: 1);
        t += 1.1;
        C03Start(f, t, hydrobombAoe, actor: 30, total: 3f, point: c + new Vector3(4f, 0f, 4f));
        t += 3.1;
        f.Effect(t, hydrobombAoe, source: 30); BomberFinish(f, t + 0.1, actor: 30);
        t += 0.7;
        f.Effect(t, hydrobulletAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3748u, gain: false);
        SetActorStatus(f, t + 0.1, 101, 3748u, gain: false);
        t += 6.1;
        f.Effect(t, hydrofallAoe, source: 20);
        SetActorStatus(f, t + 0.1, 102, 3747u, gain: false);

        // 4. StrewnBubbles + Twintides (0x30000..)
        var recedingAoe = s ? 35559u : 35532u;
        var farTideAoe = s ? 35562u : 35535u;
        var shatterAoe = s ? 35552u : 35516u;
        t += 2.0;
        C03Start(f, t, 35508u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3747u, duration: 20, gain: true);
        t += 3.2;
        C03Start(f, t, 35515u, actor: 1, total: 2.2f, point: c);
        t += 2.3;
        BomberFinish(f, t, actor: 1);
        for (var i = 0; i < 5; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(70 + i), 0x1EB936u, c + new Vector3(-15f + i * 7f, 0f, -10f)) with { Rotation = 0f });
        t += 6.5;
        C03Start(f, t, recedingAoe, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, recedingAoe, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        for (var i = 0; i < 5; ++i)
            f.Effect(t + 0.6 + i * 0.1, shatterAoe, source: (ulong)(70 + i));
        t += 2.5;
        f.Effect(t, farTideAoe, source: 1);
        t += 0.6;
        f.Effect(t, hydrofallAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3747u, gain: false);
        f.Actors.RemoveAll(a => a.Id is 60 or 70 or 71 or 72 or 73 or 74);

        // 5. Roar (0x40000..)
        var snakeOid = s ? 0x40A8u : 0x40A1u;
        var net2Aoe = s ? 35556u : 35526u;
        var lashNorm = s ? 35557u : 35529u;
        t += 5.6;
        C03Start(f, t, 35512u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3748u, duration: 22, gain: true);
        t += 3.2;
        C03Start(f, t, 35524u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(80, snakeOid, c + new Vector3(-10f, 0f, -10f)));
        f.Actors.Add(Cll1Fixture.Actor(81, snakeOid, c + new Vector3(10f, 0f, -10f)));
        t += 2.6;
        C03Start(f, t, 35496u, actor: 1, total: 2.2f, point: c);
        t += 2.3;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(42, rectOid, c + new Vector3(0f, 0f, 15f)) with { Rotation = 0f });
        t += 6.0;
        C03Start(f, t, 35525u, actor: 1, total: 4.1f, point: c);
        t += 4.2;
        BomberFinish(f, t, actor: 1);
        t += 0.9;
        f.Effect(t, net2Aoe, source: 20);
        SetActorStatus(f, t + 0.2, 80, 3745u, duration: 20, gain: true);
        SetActorStatus(f, t + 0.2, 100, 3743u, duration: 20, gain: true);
        t += 11.5;
        f.Effect(t, hydrobulletAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3748u, gain: false);
        t += 0.6;
        f.Effect(t, rectAoe, source: 42);
        t += 1.0;
        C03Start(f, t, 35527u, actor: 1, total: 4.2f, point: c);
        t += 4.3;
        BomberFinish(f, t, actor: 1);
        t += 2.6;
        f.Effect(t, lashNorm, source: 80);
        SetActorStatus(f, t + 0.1, 80, 3745u, gain: false);
        SetActorStatus(f, t + 0.1, 100, 3743u, gain: false);
        f.Actors.RemoveAll(a => a.Id is 42 or 80 or 81);

        // 6. AngrySeas + FlukeTyphoonBurst (0x50000..)
        var angryAoe = s ? 35553u : 35521u;
        var sphereOid = s ? 0x40A4u : 0x409Du;
        var sphereAoe = s ? 35547u : 35499u;
        var burstAoe = s ? 35554u : 35522u;
        t += 10.2;
        C03Start(f, t, 35508u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3747u, duration: 20, gain: true);
        t += 3.1;
        f.Effect(t, 35949u, source: 1);
        SetActorStatus(f, t + 0.2, 101, 3748u, duration: 22, gain: true);
        t += 3.1;
        C03Start(f, t, 35520u, actor: 1, total: 4.2f, point: c);
        t += 4.3;
        BomberFinish(f, t, actor: 1);
        C03Start(f, t + 0.1, angryAoe, actor: 20, total: 5f, point: c, rot: 0f);
        t += 0.8;
        f.Effect(t, angryAoe, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 1.2;
        f.Effect(t, hydrofallAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3747u, gain: false);
        t += 0.9;
        C03Start(f, t, 35496u, actor: 1, total: 2.2f, point: c);
        t += 2.3;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(45, sphereOid, c + new Vector3(-15f, 0f, 0f)));
        f.Frame(t + 0.5);
        SetActorStatus(f, t + 0.8, 45, 3745u, duration: 20, gain: true);
        t += 2.0;
        f.Effect(t, hydrobulletAoe, source: 20);
        SetActorStatus(f, t + 0.1, 101, 3748u, gain: false);
        t += 0.9;
        C03Start(f, t, 35501u, actor: 1, total: 4.1f, point: c);
        t += 4.2;
        BomberFinish(f, t, actor: 1);
        t += 0.9;
        f.Effect(t, net1Aoe, source: 20);
        f.Frame(t + 0.2, packet: new MechanicEventMapEffect(0, 0x00020001u), native: () => f.Region.MapEffect(0, 0x00020001u));
        f.Frame(t + 0.3, packet: new MechanicEventMapEffect(4, 0x00020001u), native: () => f.Region.MapEffect(4, 0x00020001u));
        t += 2.2;
        C03Start(f, t, 35503u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 6.1;
        f.Effect(t, 35504u, source: 20);
        t += 2.6;
        f.Effect(t, sphereAoe, source: 45);
        t += 2.4;
        f.Effect(t, burstAoe, source: 20);
    }

    private static void C032LalaTest(BozjaDefinition def)
    {
        var s = def.Territory == C03AaiCatalog.SAVAGE_TERRITORY;
        using var f = C03AaiFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC03AaiBounds(f, $"{def.Key} initial bounds");

        var t = 5.4;
        var inferno = s ? 35845u : 34990u;
        var strike = s ? 35844u : 34989u;
        var add3 = s ? 35808u : 34953u;
        var blightFront = s ? 35810u : 34955u;
        var blightAoe = s ? 35814u : 34959u;

        // 1. InfernoTheorem + AngularAddition + ArcaneBlight
        C03Start(f, t, inferno, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, inferno, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        t += 4.4;
        C03Start(f, t, add3, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 2.1;
        C03Start(f, t, blightFront, actor: 1, total: 6f, point: c);
        C03Start(f, t + 0.1, blightAoe, actor: 20, total: 6f, point: c, rot: 0f);
        t += 6.2;
        f.Effect(t, blightAoe, source: 20); BomberFinish(f, t + 0.1, actor: 1); BomberFinish(f, t + 0.1, actor: 20);

        // 2. Analysis (0x20000..)
        var analysis = s ? 35820u : 34965u;
        var array1 = s ? 35815u : 34960u;
        var pulseFirst = s ? 35816u : 34961u;
        var pulseRest = s ? 35817u : 34962u;
        var rad1 = s ? 35819u : 34964u;
        var globeOid = s ? 0x40DEu : 0x4040u;
        var targetLight = s ? 36064u : 36062u;
        var targetLightAoe = s ? 36065u : 36063u;

        t += 5.4;
        C03Start(f, t, analysis, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3726u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 101, 3727u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 102, 3728u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.2, 103, 3729u, duration: 25, gain: true);
        t += 2.1;
        C03Start(f, t, array1, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB941u, c + new Vector3(-16f, 0f, -16f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB941u, c + new Vector3(16f, 0f, 16f)) with { Rotation = MathF.PI });
        f.Actors.Add(Cll1Fixture.Actor(50, globeOid, c + new Vector3(-16f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(51, globeOid, c + new Vector3(16f, 0f, 0f)));
        t += 2.1;
        C03Start(f, t, add3, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 0.6;
        f.Effect(t, pulseFirst, source: 20);
        f.Effect(t + 0.1, pulseFirst, source: 21);
        t += 1.2;
        f.Effect(t, pulseRest, source: 20);
        f.Effect(t + 0.1, pulseRest, source: 21);
        t += 0.2;
        f.Effect(t, rad1, source: 50);
        t += 0.2;
        C03Start(f, t, blightFront, actor: 1, total: 6f, point: c);
        t += 6.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3721u, duration: 15, gain: true);
        f.Frame(t + 0.3, packet: new MechanicEventIcon(IconId: 493u, TargetId: 100, SourceId: 100), native: () => f.Region.Icon(100, 493u, 100));
        t += 3.2;
        C03Start(f, t, targetLight, actor: 1, total: 5f, point: c);
        C03Start(f, t + 0.1, targetLightAoe, actor: 20, total: 5.5f, point: c);
        t += 0.2;
        for (var p = 4; p < 20; ++p)
            f.Effect(t + p * 0.01, pulseRest, source: 20);
        t += 0.2;
        f.Effect(t, rad1, source: 51);
        t += 4.7;
        BomberFinish(f, t, actor: 1);
        t += 0.5;
        f.Effect(t, targetLightAoe, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        f.Actors.RemoveAll(a => a.Id is 40 or 41 or 50 or 51);
        SetActorStatus(f, t + 0.2, 100, 3721u, gain: false);
        SetActorStatus(f, t + 0.2, 101, 3727u, gain: false);
        SetActorStatus(f, t + 0.2, 102, 3728u, gain: false);
        SetActorStatus(f, t + 0.2, 103, 3729u, gain: false);

        // 3. StrategicStrike + PlanarTactics (0x30000..0x50000)
        t += 5.6;
        C03Start(f, t, strike, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        f.EffectAt(t, strike, 1, 100, c); BomberFinish(f, t + 0.1, actor: 1);

        var planar = s ? 35823u : 34968u;
        var mineCast = s ? 35824u : 34969u;
        var mineAoe = s ? 35825u : 34970u;
        var surgeAoe = s ? 35829u : 34974u;
        t += 8.2;
        C03Start(f, t, planar, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.4, 100, 3724u, param: 1, duration: 25, gain: true);
        SetActorStatus(f, t + 0.4, 101, 3724u, param: 2, duration: 25, gain: true);
        SetActorStatus(f, t + 0.4, 102, 3724u, param: 2, duration: 25, gain: true);
        SetActorStatus(f, t + 0.4, 103, 3724u, param: 3, duration: 25, gain: true);
        SetActorStatus(f, t + 0.4, 100, 3723u, duration: 25, gain: true);
        SetActorStatus(f, t + 0.4, 102, 3723u, duration: 25, gain: true);
        t += 2.1;
        C03Start(f, t, mineCast, actor: 1, total: 13.1f, point: c);
        for (var i = 0; i < 8; ++i)
        {
            var h = (ulong)(31 + i);
            f.Actors.Add(Cll1Fixture.Actor(h, 0x233Cu, c + new Vector3(-16f + (i % 4) * 8f, 0f, -16f + (i / 4) * 8f)));
            C03Start(f, t + 0.2, mineAoe, actor: h, total: 13.1f, point: c + new Vector3(-16f + (i % 4) * 8f, 0f, -16f + (i / 4) * 8f));
        }
        SetActorStatus(f, t + 4.5, 100, 3721u, duration: 12, gain: true);
        f.Frame(t + 4.8, packet: new MechanicEventIcon(IconId: 493u, TargetId: 100, SourceId: 100), native: () => f.Region.Icon(100, 493u, 100));
        t += 13.2;
        BomberFinish(f, t, actor: 1);
        for (var i = 0; i < 8; ++i) BomberFinish(f, t + 0.1, actor: (ulong)(31 + i));
        t += 1.7;
        SetActorStatus(f, t, 100, 3719u, param: 4, duration: 6, gain: true);
        t += 5.4;
        C03Start(f, t, inferno, actor: 1, total: 5f, point: c);
        t += 0.7;
        f.Effect(t, surgeAoe, source: 20);
        SetActorStatus(f, t + 0.1, 100, 3719u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.1, 101, 3724u, gain: false);
        SetActorStatus(f, t + 0.1, 102, 3723u, gain: false);
        SetActorStatus(f, t + 0.1, 103, 3724u, gain: false);
        f.Actors.RemoveAll(a => a.Id is >= 31 and <= 38);
        t += 4.3;
        f.Effect(t, inferno, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        t += 5.2;
        C03Start(f, t, strike, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        f.EffectAt(t, strike, 1, 100, c); BomberFinish(f, t + 0.1, actor: 1);

        // 4. SpatialTactics (0x60000..)
        var spatial = s ? 35831u : 34976u;
        var array2 = s ? 35830u : 34975u;
        var fontOid = s ? 0x40DDu : 0x403Fu;
        var divideAoe = s ? 35818u : 34963u;
        t += 10.5;
        C03Start(f, t, spatial, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 2.1;
        C03Start(f, t, array2, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(42, 0x1EB941u, c + new Vector3(-8f, 0f, -16f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(55, fontOid, c + new Vector3(-8f, 0f, 0f)));
        SetActorStatus(f, t + 0.2, 100, 3725u, param: 2, duration: 25, gain: true);
        t += 5.8;
        f.Effect(t, pulseFirst, source: 20);
        f.Effect(t + 0.1, pulseFirst, source: 21);
        t += 1.2;
        f.Effect(t, pulseRest, source: 20);
        f.Effect(t + 0.1, pulseRest, source: 21);
        t += 0.2;
        f.Effect(t, divideAoe, source: 55);
        t += 1.0; f.Effect(t, pulseRest, source: 20); f.Effect(t + 0.1, pulseRest, source: 21);
        t += 1.2; f.Effect(t, pulseRest, source: 20); f.Effect(t + 0.1, pulseRest, source: 21);
        t += 1.2; f.Effect(t, pulseRest, source: 20); f.Effect(t + 0.1, pulseRest, source: 21);
        t += 0.5;
        C03Start(f, t, add3, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 1.2;
        for (var p = 0; p < 8; ++p)
            f.Effect(t + p * 0.01, pulseRest, source: 20);
        t += 0.9;
        C03Start(f, t, blightFront, actor: 1, total: 6f, point: c);
        t += 6.1;
        BomberFinish(f, t, actor: 1);
        t += 3.2;
        C03Start(f, t, inferno, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, inferno, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        t += 6.2;
        C03Start(f, t, inferno, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, inferno, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Actors.RemoveAll(a => a.Id is 42 or 55);
        SetActorStatus(f, t + 0.2, 100, 3725u, gain: false);

        // 5. SymmetricSurge + ArcanePlot + ConstructiveFigure + ArcanePoint (0x80000..)
        var sym = s ? 35832u : 34977u;
        var fig = s ? 35834u : 34979u;
        var aero = s ? 35835u : 34980u;
        var plot = s ? 35833u : 34978u;
        var pt = s ? 35836u : 34981u;
        var pwr = s ? 35837u : 34982u;
        var exp = s ? 35838u : 34983u;
        var expAoe = s ? 35839u : 34984u;
        var telAoe = s ? 35840u : 34985u;
        t += 7.2;
        C03Start(f, t, sym, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 2.1;
        C03Start(f, t, fig, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233Cu, c + new Vector3(-16f, 0f, 0f)));
        C03Start(f, t + 0.2, aero, actor: 30, total: 14f, point: c + new Vector3(-16f, 0f, 0f), rot: 0f);
        t += 2.1;
        C03Start(f, t, plot, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(43, 0x1EB941u, c + new Vector3(-8f, 0f, -16f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(44, 0x1EB942u, c + new Vector3(8f, 0f, -16f)) with { Rotation = 0f });
        t += 5.8;
        f.Effect(t, pulseFirst, source: 20);
        t += 3.4;
        C03Start(f, t, pt, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 0.5;
        f.Effect(t, aero, source: 30); BomberFinish(f, t + 0.1, actor: 30);
        t += 0.2;
        f.EffectAt(t, pwr, 20, 0, c + new Vector3(0f, 0f, 8f));
        t += 3.4;
        C03Start(f, t, exp, actor: 1, total: 5f, point: c);
        C03Start(f, t + 0.1, expAoe, actor: 20, total: 5f, point: c, target: 100);
        t += 5.2;
        f.EffectAt(t, expAoe, 20, 100, c); BomberFinish(f, t + 0.1, actor: 1); BomberFinish(f, t + 0.1, actor: 20);
        t += 0.7;
        C03Start(f, t, telAoe, actor: 21, total: 4.5f, point: c + new Vector3(4f, 0f, 4f));
        SetActorStatus(f, t + 0.1, 100, 3723u, duration: 10, gain: true);
        t += 3.8;
        f.Effect(t, surgeAoe, source: 20);
        t += 0.7;
        f.Effect(t, telAoe, source: 21); BomberFinish(f, t + 0.1, actor: 21);
    }

    private static void C033StaticeTest(BozjaDefinition def)
    {
        var s = def.Territory == C03AaiCatalog.SAVAGE_TERRITORY;
        using var f = C03AaiFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC03AaiBounds(f, $"{def.Key} initial bounds");

        var aero = s ? 35174u : 35145u;
        var tankbuster = s ? 35173u : 35144u;
        var reload = s ? 35175u : 35146u;
        var trap1 = s ? 36124u : 36122u;
        var trap2 = s ? 35190u : 35161u;
        var trapStack = s ? 35191u : 35162u;
        var trapSpread = s ? 35192u : 35163u;
        var trig = s ? 35176u : 35147u;
        var trigAoe = s ? 35177u : 35148u;
        var ring = s ? 35193u : 35164u;
        var bombBurst = s ? 35194u : 35165u;
        var bombOid = s ? 0x4069u : 0x4061u;

        // 1. Aero
        var t = 8.4;
        C03Start(f, t, aero, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, aero, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        // 2. TrickReload1 (0x10000..)
        t += 5.7;
        C03Start(f, t, reload, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 1.0, 35110u, source: 1); // Misload first -> stack first
        f.Effect(t + 2.0, 35109u, source: 1);
        f.Effect(t + 3.0, 35110u, source: 1); // SafeSlice = 2
        t += 10.7;
        C03Start(f, t, trap1, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        t += 4.1;
        f.Effect(t, trapStack, source: 20);
        t += 2.1;
        C03Start(f, t, trig, actor: 1, total: 4.3f, point: c);
        C03Start(f, t + 0.1, trigAoe, actor: 20, total: 5f, point: c, rot: 0f);
        t += 4.4;
        BomberFinish(f, t, actor: 1);
        t += 0.7;
        f.Effect(t, trigAoe, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 4.2;
        C03Start(f, t, ring, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        for (var i = 0; i < 6; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), bombOid, c + (i == 0 ? Vector3.Zero : new Vector3(MathF.Sin(i * 1.25f) * 15f, 0f, MathF.Cos(i * 1.25f) * 15f)))
                with { AnimationState1 = (byte)(i == 0 ? 1 : 0) });
        f.Change(50, a => a with { Tethers = [new ReplayTether((ushort)54u, 51)] });
        f.Change(51, a => a with { Tethers = [new ReplayTether((ushort)54u, 52)] });
        f.Change(52, a => a with { Tethers = [new ReplayTether((ushort)54u, 50)] });
        f.Frame(t + 0.5, packet: new MechanicEventTether(50, 54u, 51), native: () => f.Region.Tether(50, 54u, 51));
        t += 10.2;
        C03Start(f, t, trap2, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        t += 4.0;
        f.Effect(t, bombBurst, source: 50);
        t += 0.2;
        f.Effect(t, trapSpread, source: 20);

        // 3. TrickReload2 (0x20000..)
        var dartboard = s ? 36032u : 36029u;
        var dartOid = s ? 0x4066u : 0x405Eu;
        var dartResolve = s ? 35185u : 35156u;
        var balloon = s ? 35178u : 35149u;
        var pop = s ? 35179u : 35150u;
        var glitter = s ? 35200u : 35171u;
        t += 8.6;
        C03Start(f, t, reload, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 1.0, 35109u, source: 1); // spread first
        t += 10.7;
        C03Start(f, t, ring, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 2.2;
        C03Start(f, t, dartboard, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(60, dartOid, c + new Vector3(0f, 0f, 15f)));
        SetActorStatus(f, t + 0.6, 100, 3742u, duration: 15, gain: true);
        t += 9.7;
        C03Start(f, t, trap2, actor: 1, total: 4f, point: c);
        t += 1.9;
        f.Effect(t, bombBurst, source: 50);
        t += 2.2;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.1, trapSpread, source: 20);
        f.Actors.RemoveAll(a => a.Id is >= 50 and <= 55);
        t += 1.1;
        f.Effect(t, dartResolve, source: 20);
        f.Actors.RemoveAll(a => a.Id == 60);
        SetActorStatus(f, t + 0.1, 100, 3742u, gain: false);

        t += 8.5;
        C03Start(f, t, balloon, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        t += 3.2;
        C03Start(f, t, glitter, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.2, 100, 3538u, duration: 15, gain: true);
        t += 3.2;
        C03Start(f, t, trig, actor: 1, total: 4.3f, point: c);
        t += 2.7;
        C03Start(f, t, pop, actor: 20, total: 2.3f, point: c);
        f.Effect(t + 0.1, pop, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 1.6;
        BomberFinish(f, t, actor: 1);
        C03Start(f, t + 0.1, trigAoe, actor: 21, total: 1f, point: c);
        t += 0.7;
        f.Effect(t, trigAoe, source: 21); BomberFinish(f, t + 0.1, actor: 21);
        t += 2.5;
        C03Start(f, t, pop, actor: 20, total: 2.3f, point: c);
        f.Effect(t + 0.1, pop, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 0.7;
        C03Start(f, t, trap2, actor: 1, total: 4f, point: c);
        t += 1.2;
        SetActorStatus(f, t, 100, 1257u, duration: 2, gain: true);
        t += 2.9;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.1, trapStack, source: 20);
        SetActorStatus(f, t + 0.2, 100, 3538u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.2, 100, 1257u, duration: 0, gain: false);

        // 4. Aero + Intermission (0x30000..0x40000)
        var box = s ? 35186u : 35157u;
        var fw = s ? 35195u : 35166u;
        var fwStack = s ? 35196u : 35167u;
        var fwSpread = s ? 35197u : 35168u;
        var faerie = s ? 35187u : 35158u;
        var clawOid = s ? 0x406Cu : 0x4064u;
        t += 3.1;
        C03Start(f, t, aero, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, aero, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 7.2;
        f.Change(1, a => a with { Targetable = false }); f.Frame(t);
        t += 1.5;
        C03Start(f, t, ring, actor: 20, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 20);
        // Set 6 bombs with pattern 0x3 (North (0,-15) + CW (14.28, -4.64) + Center)
        f.Actors.Add(Cll1Fixture.Actor(56, bombOid, c) with { AnimationState1 = 1 });
        f.Actors.Add(Cll1Fixture.Actor(57, bombOid, c + new Vector3(0f, 0f, -15f)));
        f.Actors.Add(Cll1Fixture.Actor(58, bombOid, c + new Vector3(14.28f, 0f, -4.64f)));
        for (var i = 0; i < 3; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(59 + i), bombOid, c + new Vector3(-8f, 0f, 12f)));
        f.Change(56, a => a with { Tethers = [new ReplayTether((ushort)54u, 57)] });
        f.Change(57, a => a with { Tethers = [new ReplayTether((ushort)54u, 58)] });
        f.Change(58, a => a with { Tethers = [new ReplayTether((ushort)54u, 56)] });
        f.Frame(t + 0.2);
        t += 2.1;
        C03Start(f, t, box, actor: 20, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 20);
        f.Actors.Add(Cll1Fixture.Actor(70, clawOid, c + new Vector3(5f, 0f, 0f)));
        f.Frame(t + 1.0, packet: new MechanicEventTether(70, 17u, 100), native: () => f.Region.Tether(70, 17u, 100));
        t += 2.1;
        f.Actors.Add(Cll1Fixture.Actor(30, 0x233Cu, c + new Vector3(8f, 0f, 0f)));
        C03Start(f, t, fw, actor: 20, total: 3f, point: c);
        C03Start(f, t + 2.2, faerie, actor: 30, total: 11f, point: c + new Vector3(8f, 0f, 0f));
        f.Frame(t + 2.4, packet: new MechanicEventIcon(IconId: 97u, TargetId: 100, SourceId: 100), native: () => f.Region.Icon(100, 97u, 100));
        f.Frame(t + 2.5, packet: new MechanicEventIcon(IconId: 347u, TargetId: 101, SourceId: 101), native: () => f.Region.Icon(101, 347u, 101));
        t += 3.1;
        BomberFinish(f, t, actor: 20);
        t += 4.6;
        SetActorStatus(f, t, 100, 769u, duration: 8, gain: true);
        SetActorStatus(f, t + 0.05, 101, 769u, duration: 8, gain: true);
        t += 5.1;
        f.Effect(t, fwSpread, source: 20);
        SetActorStatus(f, t + 0.05, 100, 769u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.05, 101, 769u, duration: 0, gain: false);
        t += 0.1;
        f.Effect(t, fwStack, source: 20);
        t += 0.1;
        f.Effect(t, bombBurst, source: 56);
        t += 0.2;
        f.Effect(t, faerie, source: 30); BomberFinish(f, t + 0.1, actor: 30);
        t += 2.0;
        f.Change(1, a => a with { Targetable = true }); f.Frame(t);
        f.Actors.RemoveAll(a => a.Id is >= 56 and <= 61 or 70);

        // 5. ShockingAbandon + PinwheelingDartboard (0x50000..0x60000)
        var pinwheel = s ? 36031u : 36028u;
        var fsFirst = s ? 35183u : 35154u;
        var fsRest = s ? 35323u : 35321u;
        t += 1.2;
        C03Start(f, t, tankbuster, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        f.EffectAt(t, tankbuster, 1, 100, c); BomberFinish(f, t + 0.1, actor: 1);

        t += 7.2;
        C03Start(f, t, pinwheel, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(61, dartOid, c + new Vector3(0f, 0f, 15f)));
        f.Frame(t + 1.0, packet: new MechanicEventIcon(IconId: 156u, TargetId: 61, SourceId: 61), native: () => f.Region.Icon(61, 156u, 61));
        for (var i = 0; i < 3; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(80 + i), 0x233Cu, c));
            C03Start(f, t + 2.6, fsFirst, actor: (ulong)(80 + i), total: 8f, point: c, rot: (i * 120f) * MathF.PI / 180f);
        }
        t += 5.7;
        C03Start(f, t, fw, actor: 1, total: 3f, point: c);
        f.Frame(t + 0.5, packet: new MechanicEventIcon(IconId: 97u, TargetId: 100, SourceId: 100), native: () => f.Region.Icon(100, 97u, 100));
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 1.9;
        for (var i = 0; i < 3; ++i)
        {
            f.Effect(t + i * 0.15, fsFirst, source: (ulong)(80 + i));
            BomberFinish(f, t + i * 0.15 + 0.05, actor: (ulong)(80 + i));
        }
        t += 2.7;
        SetActorStatus(f, t, 100, 769u, duration: 8, gain: true);
        SetActorStatus(f, t + 0.05, 101, 769u, duration: 8, gain: true);
        t += 5.1;
        f.Effect(t, fwSpread, source: 20);
        SetActorStatus(f, t + 0.05, 100, 769u, duration: 0, gain: false);
        SetActorStatus(f, t + 0.05, 101, 769u, duration: 0, gain: false);
        t += 0.4;
        f.Effect(t, dartResolve, source: 20);
        for (var step = 1; step < 12; ++step)
            for (var i = 0; i < 3; ++i)
            {
                var rot = ((i * 120f) - step * 10f) * MathF.PI / 180f;
                f.Change((ulong)(80 + i), a => a with { Rotation = rot });
                f.Effect(t + 0.2 + step * 0.15 + i * 0.02, fsRest, source: (ulong)(80 + i));
            }
    }
}
