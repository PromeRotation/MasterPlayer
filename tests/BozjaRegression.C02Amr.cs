using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunC02Amr(Action<string, Action> run)
    {
        foreach (var def in C02AmrCatalog.Definitions)
        {
            if (C02AmrCatalog.IsShishioKey(def))
            {
                run($"C02AMR {def.Key} bounds clouds rokujo slither noble pursuit wail haunting eye timeline", () => C021ShishioTest(def));
                run($"C02AMR {def.Key} cold activation and reset", () => C02AmrColdReset(def));
            }
            else if (C02AmrCatalog.IsGoraiKey(def))
            {
                run($"C02AMR {def.Key} bounds sparks flame impure thundercall flintlock prayer towers cloud worldly timeline", () => C022GoraiTest(def));
                run($"C02AMR {def.Key} cold activation and reset", () => C02AmrColdReset(def));
            }
            else if (C02AmrCatalog.IsMokoKey(def))
            {
                run($"C02AMR {def.Key} bounds kasumigiri scarlet shadowtwin azure upwell soldiers timeline", () => C023MokoTest(def));
                run($"C02AMR {def.Key} cold activation and reset", () => C02AmrColdReset(def));
            }
        }
    }

    private static CastrumFixture C02AmrFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def)
        {
            ContentFinderOverride = def.Territory == 1155 ? (ushort)946 : (ushort)947,
        };
        f.Party.RemoveAll(p => p.Slot >= 4);
        f.Actors.RemoveAll(a => a.Kind == 1 && a.Id >= 104);
        // PLD, WHM, MNK, BLM for tank detection in Flintlock
        uint[] jobs = [19u, 24u, 20u, 25u];
        for (var i = 0; i < 4; ++i)
        {
            var j = jobs[i];
            f.Change((ulong)(100 + i), a => a with { ClassJob = j, HitboxRadius = 0.5f, Position = f.Center + new Vector3((i - 1.5f) * 3f, 0f, 6f) });
        }
        return f;
    }

    private static void C02Start(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5f, Vector3? point = null, float rot = 0f, ulong target = 100)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point, target) with { Rotation = rot } });
        f.Frame(at);
    }

    private static void C02Effect(CastrumFixture f, double at, uint action, ulong source = 20,
        ulong target = 0, Vector3? point = null, params ulong[] targets)
        => f.EffectAt(at, action, source, target, point ?? f.Center, targets);

    private static void AssertC02AmrBounds(CastrumFixture f, string label, float span = 27f)
    {
        for (var x = f.Center.X - span; x <= f.Center.X + span; x += 2.3f)
            for (var z = f.Center.Z - span; z <= f.Center.Z + span; z += 2.7f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"{label} bounds parity at {x:R},{z:R}");
    }

    private static void C02AmrColdReset(BozjaDefinition def)
    {
        using var f = C02AmrFixture(def, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, $"{def.Key} inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, $"{def.Key} active on combat");
        Check(f.Native.C02AmrTimeline != null && f.Native.C02AmrTimeline.StateId == f.Source!.StateMachine.ActiveState!.ID,
            $"{def.Key} initial state id parity");

        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            $"{def.Key} completed on HP 0");
    }

    private static void C021ShishioTest(BozjaDefinition def)
    {
        var s = def.Territory == C02AmrCatalog.SAVAGE_TERRITORY;
        using var f = C02AmrFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC02AmrBounds(f, $"{def.Key} initial bounds", 27f);

        var t = 6.4;
        // 1. Enkyo + MapEffect 0x35 shrink to square 20f
        var enkyoAid = s ? 33857u : 33818u;
        C02Start(f, t, enkyoAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, enkyoAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 0.2;
        f.Frame(t, packet: new MechanicEventMapEffect(0x35, 0x00020001u), native: () => f.Region.MapEffect(0x35, 0x00020001u));
        AssertC02AmrBounds(f, $"{def.Key} default square bounds", 27f);

        // 2. StormcloudSummonsRokujoRevel (0x10000..)
        var stormAid = s ? 33823u : 33784u;
        var smokeFirstAid = s ? 33824u : 33785u;
        var absorbAid = s ? 33826u : 33787u;
        var rokujoCastAid = s ? 33827u : 33788u;
        var rokujoAoeAid = s ? 33829u : 33790u;
        var levinAid = s ? 33830u : 33791u;
        var cloudOid = s ? 0x3F4Eu : 0x3F49u;

        t += 4.5;
        C02Start(f, t, stormAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, stormAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 0.7;
        f.Frame(t, packet: new MechanicEventMapEffect(0x34, 0x00020001u), native: () => f.Region.MapEffect(0x34, 0x00020001u));
        AssertC02AmrBounds(f, $"{def.Key} circle bounds", 23f);

        f.Actors.Add(Cll1Fixture.Actor(30, cloudOid, c + new Vector3(-4f, 0f, -8f)));
        f.Actors.Add(Cll1Fixture.Actor(31, cloudOid, c + new Vector3(-10f, 0f, -8f)));
        f.Actors.Add(Cll1Fixture.Actor(32, cloudOid, c + new Vector3(12f, 0f, 8f)));
        f.Frame(t + 0.3);

        t += 2.2;
        C02Start(f, t, smokeFirstAid, actor: 1, total: 2.5f, point: c);
        t += 2.6;
        f.Effect(t, smokeFirstAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Effect(t + 0.2, absorbAid, source: 32);

        t += 2.1;
        C02Start(f, t, rokujoCastAid, actor: 1, total: 7.5f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x233Cu, c));
        C02Start(f, t + 0.2, rokujoAoeAid, actor: 40, total: 8f, point: c, rot: 0f);
        t += 8.2;
        f.Effect(t, rokujoCastAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Effect(t + 0.2, rokujoAoeAid, source: 40); BomberFinish(f, t + 0.3, actor: 40);
        C02Start(f, t + 0.5, levinAid, actor: 30, total: 1f, point: c + new Vector3(-4f, 0f, -8f));
        t += 1.6;
        f.Effect(t, levinAid, source: 30); BomberFinish(f, t + 0.1, actor: 30);
        C02Start(f, t + 0.3, levinAid, actor: 31, total: 1f, point: c + new Vector3(-10f, 0f, -8f));
        t += 1.5;
        f.Effect(t, levinAid, source: 31); BomberFinish(f, t + 0.1, actor: 31);

        // 3. SplittingCry + Slither (0x20000..)
        var splitAid = s ? 33858u : 33819u;
        var slitherAid = s ? 33859u : 33820u;
        t += 3.5;
        C02Start(f, t, splitAid, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        C02Effect(f, t, splitAid, source: 1, target: 100); BomberFinish(f, t + 0.1, actor: 1);
        t += 2.2;
        C02Start(f, t, slitherAid, actor: 1, total: 2f, point: c, rot: MathF.PI);
        t += 2.1;
        f.Effect(t, slitherAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        // 4. NoblePursuit (0x30000..)
        var nobleFirstAid = s ? 33838u : 33799u;
        var nobleRestAid = s ? 33839u : 33800u;
        var levinburstAid = s ? 33840u : 33801u;
        var rairinOid = s ? 0x3F4Fu : 0x3F4Au;
        t += 7.6;
        f.Frame(t, packet: new MechanicEventMapEffect(0x35, 0x00020001u), native: () => f.Region.MapEffect(0x35, 0x00020001u));
        C02Start(f, t + 0.2, nobleFirstAid, actor: 1, total: 8f, point: c + new Vector3(-15f, 0f, 0f));
        f.Actors.Add(Cll1Fixture.Actor(50, rairinOid, c + new Vector3(-7f, 0f, 0f)) with { Rotation = -MathF.PI * 0.5f });
        f.Actors.Add(Cll1Fixture.Actor(51, rairinOid, c + new Vector3(-15f, 0f, 8f)) with { Rotation = 0f });
        f.Frame(t + 1.0);
        t += 8.3;
        f.Effect(t, nobleFirstAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Effect(t + 0.8, levinburstAid, source: 50);
        for (var ch = 0; ch < 3; ++ch)
        {
            t += 1.4;
            f.Effect(t, nobleRestAid, source: 1);
        }
        f.Effect(t + 0.4, levinburstAid, source: 51);
        t += 0.9;
        C02Start(f, t, enkyoAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, enkyoAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        // 5. UnnaturalWail + HauntingCrySwipes (0x40000..)
        var wailAid = s ? 33854u : 33815u;
        var wailSpreadAid = s ? 33855u : 33816u;
        var wailStackAid = s ? 33856u : 33817u;
        var cryAid = s ? 33841u : 33802u;
        var swipeAid = s ? 33842u : 33803u;
        var devilishOid = s ? 0x3F50u : 0x3F4Bu;
        t += 4.3;
        C02Start(f, t, wailAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, wailAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        SetActorStatus(f, t + 0.5, 100, 3563u, duration: 15, gain: true);
        SetActorStatus(f, t + 0.5, 101, 3563u, duration: 15, gain: true);
        SetActorStatus(f, t + 0.5, 102, 3564u, duration: 22, gain: true);
        t += 2.2;
        C02Start(f, t, cryAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, cryAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        for (var i = 0; i < 5; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(60 + i), devilishOid, c + new Vector3(i * 2f - 4f, 0f, -10f)));
        C02Start(f, t + 0.5, swipeAid, actor: 60, total: 10f, point: c, rot: 0f);
        t += 10.6;
        f.Effect(t, swipeAid, source: 60); BomberFinish(f, t + 0.1, actor: 60);
        f.Effect(t + 0.5, wailSpreadAid, source: 40);
        for (var i = 1; i < 5; ++i)
        {
            C02Start(f, t + 1.0, swipeAid, actor: (ulong)(60 + i), total: 3f, point: c, rot: 0f);
            t += 3.1;
            f.Effect(t, swipeAid, source: (ulong)(60 + i)); BomberFinish(f, t + 0.1, actor: (ulong)(60 + i));
        }
        f.Effect(t + 0.5, wailStackAid, source: 40);

        // 6. StormcloudSummonsLightningBolt (0x50000..)
        var lbAid = s ? 33833u : 33794u;
        var lbAoeAid = s ? 33834u : 33795u;
        var ctc1Aid = s ? 33835u : 33796u;
        t += 6.6;
        C02Start(f, t, stormAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, stormAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 2.2;
        C02Start(f, t, smokeFirstAid, actor: 1, total: 2.5f, point: c);
        t += 2.6;
        f.Effect(t, smokeFirstAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 2.1;
        C02Start(f, t, lbAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, lbAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        C02Start(f, t + 0.2, lbAoeAid, actor: 40, total: 1f, point: c);
        t += 1.3;
        f.Effect(t, lbAoeAid, source: 40); BomberFinish(f, t + 0.1, actor: 40);
        C02Start(f, t + 0.4, ctc1Aid, actor: 30, total: 2.5f, point: c + new Vector3(-4f, 0f, -8f), rot: 0f);
        t += 3.0;
        f.Effect(t, ctc1Aid, source: 30); BomberFinish(f, t + 0.1, actor: 30);

        // 7. UnnaturalWail + EyeThunderVortex (0x60000..) -> Enkyo (0x70000) -> HauntingCryAddsTowers (0x80000) -> ThunderVortex (0x90000)
        var eyeFirstAid = s ? 33850u : 33811u;
        var eyeSecondAid = s ? 33851u : 33812u;
        t += 4.4;
        C02Start(f, t, wailAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, wailAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        SetActorStatus(f, t + 0.5, 100, 3564u, duration: 14, gain: true);
        SetActorStatus(f, t + 0.5, 101, 3563u, duration: 20, gain: true);
        t += 2.2;
        C02Start(f, t, eyeFirstAid, actor: 1, total: 5.2f, point: c);
        t += 5.3;
        f.Effect(t, eyeFirstAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Effect(t + 0.6, wailStackAid, source: 40);
        t += 3.4;
        f.Effect(t, eyeSecondAid, source: 1);
        f.Effect(t + 0.6, wailSpreadAid, source: 40);

        t += 3.5;
        C02Start(f, t, enkyoAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, enkyoAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        var ghostOid = s ? 0x3F51u : 0x3F4Cu;
        var reishoAid = s ? 33844u : 33805u;
        var vengefulAid = s ? 33845u : 33806u;
        var vermAid = s ? 33846u : 33807u;
        var stygAid = s ? 33847u : 33808u;
        t += 5.2;
        C02Start(f, t, cryAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, cryAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(70, ghostOid, c + new Vector3(-8f, 0f, -8f)));
        f.Frame(t + 0.9, packet: new MechanicEventTether(70, 1u, 100), native: () => f.Region.Tether(70, 1u, 100));
        t += 6.0;
        f.Effect(t, reishoAid, source: 70);
        t += 1.5;
        C02Start(f, t, vengefulAid, actor: 1, total: 15f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(41, 0x233Cu, c));
        C02Start(f, t + 0.1, vermAid, actor: 40, total: 15f, point: c + new Vector3(-10f, 0f, 0f));
        C02Start(f, t + 0.2, stygAid, actor: 41, total: 15f, point: c, target: 100);
        for (var step = 0; step < 7; ++step)
        {
            t += 2.1;
            f.Effect(t, reishoAid, source: 70);
        }
        t += 1.0;
        f.Effect(t, vengefulAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        BomberFinish(f, t + 0.2, actor: 40);
        BomberFinish(f, t + 0.2, actor: 41);

        var thunderVortexAid = s ? 33849u : 33810u;
        t += 2.1;
        C02Start(f, t, thunderVortexAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, thunderVortexAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
    }

    private static void C022GoraiTest(BozjaDefinition def)
    {
        var s = def.Territory == C02AmrCatalog.SAVAGE_TERRITORY;
        using var f = C02AmrFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC02AmrBounds(f, $"{def.Key} initial bounds", 25f);

        var t = 8.4;
        // 1. Unenlightenment + ArenaChange
        var unenlAoeAid = s ? 34133u : 34101u;
        C02Start(f, t, 34100u, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        f.Frame(t + 0.2, packet: new MechanicEventMapEffect(0x02, 0x00020001u), native: () => f.Region.MapEffect(0x02, 0x00020001u));
        AssertC02AmrBounds(f, $"{def.Key} default bounds", 25f);
        f.Effect(t + 0.4, unenlAoeAid, source: 20);
        t += 0.6;

        // 2. SealOfScurryingSparks + FlameAndSulphur
        var sparksPairAid = s ? 34105u : 34053u;
        var flameHitAid = s ? 34109u : 34060u;
        t += 9.1;
        C02Start(f, t, 34051u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.3, 100, 3607u, duration: 22, gain: true);
        t += 2.4;
        C02Start(f, t, 34056u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EB893u, c + new Vector3(-5f, 0f, -5f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB894u, c + new Vector3(10f, 0f, 10f)) with { Rotation = 0f });
        t += 6.4;
        C02Start(f, t, 34058u, actor: 1, total: 5f, point: c); // BrazenBalladSplitting
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 3.1;
        f.Effect(t, flameHitAid, source: 20);
        f.Effect(t + 0.4, sparksPairAid, source: 20);
        t += 0.6;

        // 3. ImpurePurgation
        var impureBaitAid = s ? 34130u : 34096u;
        var impureAoeAid = s ? 34131u : 34097u;
        t += 3.3;
        C02Start(f, t, 34095u, actor: 1, total: 3.6f, point: c);
        t += 3.7;
        BomberFinish(f, t, actor: 1);
        t += 0.6;
        f.Effect(t, impureBaitAid, source: 20);
        C02Start(f, t + 0.2, impureAoeAid, actor: 20, total: 2f, point: c, rot: 0.5f);
        t += 2.3;
        f.Effect(t, impureAoeAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);

        // 4. Thundercall + HumbleHammer + Flintlock
        var orbOid = s ? 0x3F64u : 0x3F62u;
        var humbleAid = s ? 34123u : 34085u;
        var flintlockAid = s ? 34124u : 34087u;
        var shockSmallAid = s ? 34121u : 34082u;
        t += 8.1;
        C02Start(f, t, 34080u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(40, orbOid, c + new Vector3(-12f, 0f, -12f)));
        f.Actors.Add(Cll1Fixture.Actor(41, orbOid, c + new Vector3(12f, 0f, 12f)));
        t += 5.9;
        C02Start(f, t, 34084u, actor: 1, total: 5f, point: c);
        C02Start(f, t + 0.1, humbleAid, actor: 20, total: 5f, point: c, target: 100);
        t += 5.2;
        BomberFinish(f, t, actor: 1);
        C02Effect(f, t + 0.1, humbleAid, source: 20, target: 100, targets: [100, 40]);
        BomberFinish(f, t + 0.2, actor: 20);
        t += 4.1;
        f.Effect(t, flintlockAid, source: 20);
        f.Effect(t + 0.2, shockSmallAid, source: 40);
        f.Effect(t + 0.3, shockSmallAid, source: 41);

        // 5. TorchingTorment
        var tormentAoeAid = s ? 34132u : 34099u;
        t += 5.6;
        C02Start(f, t, 34098u, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        C02Effect(f, t + 0.6, tormentAoeAid, source: 20, target: 100);
        t += 0.8;

        // 6. RousingReincarnation + MalformedPrayer1 + PointedPurgation
        var rousingAid = s ? 34180u : 34067u;
        var burstOrangeAid = s ? 34116u : 34073u;
        var burstBlueAid = s ? 34118u : 34075u;
        var pointedAid = s ? 34120u : 34079u;
        t += 8.1;
        C02Start(f, t, 34066u, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.6, rousingAid, source: 20);
        SetActorStatus(f, t + 0.7, 100, 3597u, duration: 30, gain: true);
        SetActorStatus(f, t + 0.7, 101, 3598u, duration: 30, gain: true);
        SetActorStatus(f, t + 0.7, 102, 3599u, duration: 30, gain: true);
        SetActorStatus(f, t + 0.7, 103, 3600u, duration: 30, gain: true);
        t += 2.4;
        C02Start(f, t, 34072u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        f.Frame(t + 0.5, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => f.Region.MapEffect(3, 0x00020001u));
        f.Frame(t + 0.6, packet: new MechanicEventMapEffect(7, 0x00020001u), native: () => f.Region.MapEffect(7, 0x00020001u));
        t += 3.4;
        C02Start(f, t, 34077u, actor: 1, total: 8f, point: c);
        f.Frame(t + 0.2, packet: new MechanicEventTether(101, 89u, 1), native: () => f.Region.Tether(101, 89u, 1));
        t += 8.1;
        BomberFinish(f, t, actor: 1);
        for (var wave = 0; wave < 4; ++wave)
        {
            f.Effect(t + 0.5, pointedAid, source: 20);
            f.Effect(t + 0.7, burstOrangeAid, source: 20);
            f.Effect(t + 0.7, burstBlueAid, source: 20);
            t += 6.0;
        }

        // 7. Unenlightenment + CloudToGround + FightingSpirits (KB + WorldlyPursuit)
        C02Start(f, t + 6.4, 34100u, actor: 1, total: 5f, point: c);
        t += 11.5;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.6, unenlAoeAid, source: 20);
        t += 9.7;
        C02Start(f, t, 34051u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.3, 100, 3607u, duration: 22, gain: true);
        t += 2.4;
        var ctgFirstAid = s ? 34125u : 34089u;
        C02Start(f, t, 34088u, actor: 1, total: 6.2f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x233Cu, c + new Vector3(0f, 0f, -6f)));
        C02Start(f, t + 0.2, ctgFirstAid, actor: 50, total: 7f, point: c + new Vector3(0f, 0f, -6f), rot: 0f);
        t += 6.3;
        BomberFinish(f, t, actor: 1);
        t += 1.0;
        f.Effect(t, ctgFirstAid, source: 50); BomberFinish(f, t + 0.1, actor: 50);
        t += 1.9;
        f.Effect(t, sparksPairAid, source: 20);
        t += 5.0;
        var sparksSpreadAid = s ? 34106u : 34054u;
        f.Effect(t, sparksSpreadAid, source: 20);

        // FightingSpirits + WorldlyPursuit
        var kbAid = s ? 34127u : 34092u;
        var pursuitAid = s ? 34110u : 34061u;
        t += 10.3;
        f.Frame(t - 0.1, packet: new MechanicEventIcon(100, 336u, 0), native: () => f.Region.Icon(100, 336u, 0));
        C02Start(f, t, 34091u, actor: 1, total: 5f, point: c);
        C02Start(f, t + 0.2, kbAid, actor: 20, total: 6.2f, point: c);
        t += 5.2;
        BomberFinish(f, t, actor: 1);
        t += 1.2;
        f.Effect(t, kbAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t + 2.7);
        for (var j = 0; j < 4; ++j)
        {
            t += 3.1;
            f.Effect(t, pursuitAid, source: 20);
        }
        t += 3.1;
        f.Effect(t, pursuitAid, source: 20);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(t + 2.5);

        // TorchingTorment -> MalformedReincarnation (MalformedPrayer2 + FlickeringFlame)
        t += 7.1;
        C02Start(f, t, 34098u, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        C02Effect(f, t + 0.6, tormentAoeAid, source: 20, target: 100);
        t += 8.7;
        var malReincAid = s ? 34181u : 34069u;
        var flameCrossAid = s ? 34113u : 34065u;
        C02Start(f, t, 34068u, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.6, malReincAid, source: 20);
        SetActorStatus(f, t + 0.7, 100, 3606u, duration: 8, gain: true);
        SetActorStatus(f, t + 0.7, 101, 3601u, duration: 25, gain: true);
        t += 2.4;
        C02Start(f, t, 34072u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        f.Frame(t + 1.0, packet: new MechanicEventMapEffect(0x13, 0x00020001u), native: () => f.Region.MapEffect(0x13, 0x00020001u));
        f.Frame(t + 1.1, packet: new MechanicEventMapEffect(0x1C, 0x00020001u), native: () => f.Region.MapEffect(0x1C, 0x00020001u));
        SetActorStatus(f, t + 2.0, 100, 3606u, duration: 0, gain: false);
        t += 10.2;
        C02Start(f, t, 34064u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        C02Start(f, t + 0.1, flameCrossAid, actor: 20, total: 3.5f, point: c, rot: 0f);
        C02Effect(f, t + 2.0, burstOrangeAid, source: 20, point: c + new Vector3(-5f, 0f, -5f));
        C02Effect(f, t + 2.0, burstBlueAid, source: 20, point: c + new Vector3(5f, 0f, -5f));
        t += 3.6;
        f.Effect(t, flameCrossAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
    }

    private static void C023MokoTest(BozjaDefinition def)
    {
        var s = def.Territory == C02AmrCatalog.SAVAGE_TERRITORY;
        using var f = C02AmrFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC02AmrBounds(f, $"{def.Key} initial bounds", 27f);

        var kenkiAid = s ? 34316u : 34272u;
        var t = 10.4;
        C02Start(f, t, kenkiAid, actor: 1, total: 5f, point: c);
        f.Frame(t + 2.2, packet: new MechanicEventMapEffect(0x2B, 0x00020001u), native: () => f.Region.MapEffect(0x2B, 0x00020001u));
        AssertC02AmrBounds(f, $"{def.Key} default bounds", 27f);
        t += 5.1;
        f.Effect(t, kenkiAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        // TripleKasumiGiri x1
        var giriFirst = s ? 34276u : 34224u;
        var giriRest = s ? 34280u : 34228u;
        t += 7.2;
        SetActorStatus(f, t, 1, 2970u, param: 0x24C, duration: 20, gain: true);
        SetActorStatus(f, t, 1, 2970u, param: 0x24D, duration: 22, gain: true);
        SetActorStatus(f, t, 1, 2970u, param: 0x250, duration: 24, gain: true);
        C02Start(f, t + 0.1, giriFirst, actor: 1, total: 12f, point: c, rot: 0f);
        t += 12.2;
        f.Effect(t, giriFirst, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        for (var k = 0; k < 2; ++k)
        {
            t += 2.1;
            C02Start(f, t, giriRest, actor: 1, total: 1f, point: c, rot: 0f);
            t += 1.1;
            f.Effect(t, giriRest, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        }

        // TripleKasumiGiri x2
        t += 2.2;
        SetActorStatus(f, t, 1, 2970u, param: 0x24E, duration: 20, gain: true);
        SetActorStatus(f, t, 1, 2970u, param: 0x24F, duration: 22, gain: true);
        SetActorStatus(f, t, 1, 2970u, param: 0x251, duration: 24, gain: true);
        C02Start(f, t + 0.1, giriFirst, actor: 1, total: 12f, point: c, rot: 0f);
        t += 12.2;
        f.Effect(t, giriFirst, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        for (var k = 0; k < 2; ++k)
        {
            t += 2.1;
            C02Start(f, t, giriRest, actor: 1, total: 1f, point: c, rot: 0f);
            t += 1.1;
            f.Effect(t, giriRest, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        }

        // LateralSlice
        var lateralAid = s ? 34317u : 34275u;
        t += 4.3;
        C02Start(f, t, lateralAid, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        t += 0.3;
        C02Effect(f, t, lateralAid, source: 1, target: 100);

        // ScarletAuspice + BoundlessScarlet + Invocation + FleetingIaiGiri
        var scarletAid = s ? 34304u : 34257u;
        var bScarletFirst = s ? 34305u : 34258u;
        var bScarletRest = s ? 34306u : 34259u;
        var vengeanceSpread = s ? 34312u : 34268u;
        var vengeanceStack = s ? 34313u : 34269u;
        var fleetingFront = s ? 34294u : 34244u;
        t += 7.4;
        C02Start(f, t, scarletAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, scarletAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 3.2;
        C02Start(f, t, 34201u, actor: 1, total: 2.4f, point: c);
        C02Start(f, t + 0.1, bScarletFirst, actor: 20, total: 3f, point: c, rot: 0f);
        t += 2.5;
        BomberFinish(f, t, actor: 1);
        t += 0.7;
        f.Effect(t, bScarletFirst, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 3.5;
        C02Start(f, t, 34267u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.5, 100, 3610u, duration: 15, gain: true);
        SetActorStatus(f, t + 0.5, 101, 3611u, duration: 22, gain: true);
        t += 3.2;
        C02Start(f, t, 34242u, actor: 1, total: 9f, point: c);
        SetActorStatus(f, t + 0.2, 1, 2970u, param: 0x248, duration: 12, gain: true);
        f.Frame(t + 0.3, packet: new MechanicEventTether(1, 17u, 100), native: () => f.Region.Tether(1, 17u, 100));
        C02Start(f, t + 0.6, bScarletRest, actor: 20, total: 12f, point: c, rot: 0f);
        t += 9.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.2, 34243u, source: 1);
        t += 1.6;
        C02Start(f, t, fleetingFront, actor: 1, total: 1f, point: c);
        t += 1.1;
        f.Effect(t, fleetingFront, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 1.2;
        f.Effect(t, vengeanceSpread, source: 20);
        t += 4.5;
        f.Effect(t, bScarletRest, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        t += 1.1;
        f.Effect(t, vengeanceStack, source: 20);

        // KenkiRelease -> ShadowTwin (PATE Clearout + AccursedEdge + DoubleIaiGiri)
        t += 3.1;
        C02Start(f, t, kenkiAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, kenkiAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        var moonlessAid = s ? 34314u : 34270u;
        var shadowOid = s ? 0x3F8Fu : 0x3F8Au;
        var clawOid = s ? 0x3F91u : 0x3F8Cu;
        var accursedAid = s ? 34311u : 34266u;
        var doubleCleaveAid = s ? 34297u : 34250u;
        var doubleCleave2Aid = s ? 34507u : 34499u;
        t += 8.5;
        C02Start(f, t, 34247u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(70, shadowOid, c + new Vector3(-5f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(71, shadowOid, c + new Vector3(5f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(72, clawOid, c + new Vector3(0f, 0f, -15f)) with { Rotation = 0f });
        t += 3.1;
        C02Start(f, t, moonlessAid, actor: 1, total: 3f, point: c);
        SetActorStatus(f, t + 0.1, 70, 2970u, param: 0x248, duration: 20, gain: true);
        SetActorStatus(f, t + 0.1, 70, 2970u, param: 0x249, duration: 22, gain: true);
        f.Frame(t + 0.2, packet: new MechanicEventTether(70, 17u, 100), native: () => f.Region.Tether(70, 17u, 100));
        t += 3.1;
        f.Effect(t, moonlessAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        f.Frame(t + 1.0, packet: new MechanicEventPlayActionTimeline(72, 0x1E43), native: () => f.Region.PlayActionTimeline(72, 0x1E43));
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t + 2.1);
        C02Start(f, t + 2.2, 34264u, actor: 1, total: 6f, point: c);
        t += 8.3;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.1, accursedAid, source: 20);
        f.Effect(t + 0.2, 34248u, source: 70);
        f.Effect(t + 0.2, 34248u, source: 71);
        C02Start(f, t + 1.0, doubleCleaveAid, actor: 70, total: 1f, point: c);
        t += 2.1;
        f.Effect(t, doubleCleaveAid, source: 70); BomberFinish(f, t + 0.1, actor: 70);
        C02Start(f, t + 2.0, doubleCleave2Aid, actor: 70, total: 1f, point: c);
        t += 3.1;
        f.Effect(t, doubleCleave2Aid, source: 70); BomberFinish(f, t + 0.1, actor: 70);

        // AzureAuspice + BoundlessAzure + Upwell
        var azureAid = s ? 34307u : 34260u;
        var bAzureAid = s ? 34308u : 34261u;
        var upwellFirstAid = s ? 34309u : 34262u;
        var upwellRestAid = s ? 34310u : 34263u;
        t += 24.0;
        f.Change(1, a => a with { Targetable = true });
        C02Start(f, t, kenkiAid, actor: 1, total: 0.1f, point: c);
        t += 0.2;
        f.Effect(t, kenkiAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 9.4;
        C02Start(f, t, azureAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, azureAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 3.2;
        C02Start(f, t, 34205u, actor: 1, total: 2.4f, point: c);
        C02Start(f, t + 0.1, bAzureAid, actor: 20, total: 3f, point: c, rot: 0f);
        t += 2.5;
        BomberFinish(f, t, actor: 1);
        t += 0.7;
        f.Effect(t, bAzureAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
        f.Actors.Add(Cll1Fixture.Actor(80, 0x233Cu, c));
        C02Start(f, t + 4.0, upwellFirstAid, actor: 80, total: 7f, point: c, rot: 0f);
        t += 11.1;
        f.Effect(t, upwellFirstAid, source: 80); BomberFinish(f, t + 0.1, actor: 80);
        f.Change(80, a => a with { Position = c + new Vector3(-5f, 0f, 0f), Rotation = 0f });
        f.Effect(t + 2.0, upwellRestAid, source: 80);

        // TripleKasumiGiri -> KenkiRelease -> SoldiersOfDeath
        t += 7.8;
        C02Start(f, t, giriFirst, actor: 1, total: 12f, point: c, rot: 0f);
        t += 12.1;
        f.Effect(t, giriFirst, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        for (var k = 0; k < 2; ++k)
        {
            t += 2.1;
            C02Start(f, t, giriRest, actor: 1, total: 1f, point: c, rot: 0f);
            t += 1.1;
            f.Effect(t, giriRest, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        }

        t += 2.2;
        C02Start(f, t, kenkiAid, actor: 1, total: 5f, point: c);
        t += 5.1;
        f.Effect(t, kenkiAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        var rainFirstAid = s ? 34302u : 34255u;
        var stormFirstAid = s ? 34303u : 34256u;
        var rainSecondAid = s ? 34729u : 34727u;
        var stormSecondAid = s ? 34730u : 34728u;
        t += 9.6;
        C02Start(f, t, 34195u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        t += 3.2;
        C02Start(f, t, 34247u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(90, 0x233Cu, c + new Vector3(19f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(91, 0x233Cu, c + new Vector3(-19f, 0f, 0f)));
        t += 0.9;
        C02Start(f, t, rainFirstAid, actor: 90, total: 15f, point: c + new Vector3(19f, 0f, 0f));
        C02Start(f, t + 0.1, stormFirstAid, actor: 91, total: 15f, point: c + new Vector3(-19f, 0f, 0f));
        SetActorStatus(f, t + 1.0, 70, 2970u, param: 0x248, duration: 20, gain: true);
        SetActorStatus(f, t + 1.0, 70, 2970u, param: 0x249, duration: 22, gain: true);
        f.Frame(t + 1.1, packet: new MechanicEventTether(70, 17u, 100), native: () => f.Region.Tether(70, 17u, 100));
        t += 15.1;
        f.Effect(t, rainFirstAid, source: 90); BomberFinish(f, t + 0.1, actor: 90);
        f.Effect(t + 0.1, stormFirstAid, source: 91); BomberFinish(f, t + 0.2, actor: 91);
        f.Effect(t + 0.3, 34248u, source: 70);
        C02Start(f, t + 1.1, doubleCleaveAid, actor: 70, total: 1f, point: c);
        t += 2.2;
        f.Effect(t, doubleCleaveAid, source: 70); BomberFinish(f, t + 0.1, actor: 70);
        C02Start(f, t + 2.0, doubleCleave2Aid, actor: 70, total: 1f, point: c);
        t += 3.1;
        f.Effect(t, doubleCleave2Aid, source: 70); BomberFinish(f, t + 0.1, actor: 70);
        f.Effect(t + 0.8, rainSecondAid, source: 90);
        f.Effect(t + 0.8, stormSecondAid, source: 91);
    }
}
