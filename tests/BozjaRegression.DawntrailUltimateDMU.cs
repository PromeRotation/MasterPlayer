using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Ultimate.DMU;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailUltimateDMU(Action<string, Action> run)
    {
        run("DawntrailUltimateDMU Lumina CFC BNpcName Action ExtraCastTime and R20 arena parity", DmuClientAndGridTest);
        run("DawntrailUltimateDMU P1 Kefka differential parity", DmuP1Test);
        run("DawntrailUltimateDMU P2 GodKefka differential parity", DmuP2Test);
        run("DawntrailUltimateDMU P3 Chaos and Exdeath differential parity", DmuP3Test);
        run("DawntrailUltimateDMU P4 GrandCross and Tsunami Inferno differential parity", DmuP4Test);
        run("DawntrailUltimateDMU P5 Kefka differential parity", DmuP5Test);
        run("DawntrailUltimateDMU cold activation wipe reset and P5 death completion", DmuColdAndResetTest);
    }

    private static CastrumFixture DmuFixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: DmuCatalog.DMU)
        {
            ContentFinderOverride = 1094,
        };
        f.Actors.RemoveAll(a => a.Id == 20);
        f.Change(1, a => a with { Position = DmuCatalog.Center, HitboxRadius = 4.9f });
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.BossP2, DmuCatalog.Center) with { Targetable = false, HitboxRadius = 6.0f });
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.KefkaP3, DmuCatalog.Center) with { Targetable = false, HitboxRadius = 5.0f });
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.KefkaP4, DmuCatalog.Center) with { Targetable = false, HitboxRadius = 5.0f });
        f.Actors.Add(Cll1Fixture.Actor(13, (uint)OID.KefkaP5, DmuCatalog.Center) with { Targetable = false, HitboxRadius = 6.0f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = DmuCatalog.Center + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast DmuSpell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? DmuCatalog.Center, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void DmuIcon(CastrumFixture f, double at, ulong actorId, IconID icon, ulong targetId = 0)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, targetId == 0 ? actorId : targetId),
            native: () => f.Region.Icon(actorId, (uint)icon, targetId == 0 ? actorId : targetId));

    private static void DmuTether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void DmuEffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
    {
        if (targets.Length > 0)
            f.EffectAt(at, aid, source, target, pos, targets);
        else
        {
            f.Frame(at, compare: false,
                packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
                native: () => f.Region.Effect(source, aid, target, pos, (uint)at, rotationInt: 0));
            f.Frame(at + 0.01);
        }
    }

    private static void DmuClientAndGridTest()
    {
        Initialize();

        var cfc = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1094);
        Check(cfc.HasValue && cfc.Value.TerritoryType.RowId == 1363u && cfc.Value.Name.ToString() == "妖星乱舞绝境战",
            $"Lumina CFC 1094 -> T{cfc?.TerritoryType.RowId} Name='{cfc?.Name}'");
        var bnpc = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7131);
        Check(bnpc.HasValue && bnpc.Value.Singular.ToString() == "凯夫卡",
            $"Lumina BNpcName 7131 -> '{bnpc?.Singular}'");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(DmuCatalog.DMU.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"DMU Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DmuCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:cn={extra} catalog={DmuCatalog.ExtraCastTime(aid)}");
        }
        Check(extraMismatches.Count == 0, $"DMU ExtraCastTime100ms mismatches: {string.Join(",", extraMismatches)}");

        using var f = DmuFixture();
        f.Frame(0.0);
        for (var x = 75f; x <= 125f; x += 0.5f)
            for (var z = 75f; z <= 125f; z += 0.5f)
            {
                var p = new Vector3(x, 0f, z);
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(p, 0f),
                    $"DMU R20 grid mismatch at ({x},{z}) src={f.Source!.Arena.InBounds(new(x, z))} nat={f.Native.Arena.Contains(p, 0f)}");
            }
    }

    private static void DmuP1Test()
    {
        Initialize();
        using var f = DmuFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0, "DMU starts in Phase 0 P1 Kefka");

        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(92, (uint)OID.Helper, f.Center));

        // Revolting Ruin III
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.RevoltingRuinIII, 10.1, 5.0f) });
        f.Frame(10.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(15.2);
        DmuEffectSync(f, 15.6, (uint)AID.RevoltingRuinIII1, 90, 100, f.Center, 100);
        DmuEffectSync(f, 18.4, (uint)AID.RevoltingRuinIII1, 90, 101, f.Center, 101);

        // Graven Image 1 + Blizzard + StackSpreadOrbs + WaveCannon + DoubleTrouble + Lightning
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.GravenImage, 26.1, 3.0f) });
        f.Frame(26.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(29.2);
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.MysteryMagic, 32.3, 5.0f) });
        f.Change(90, a => a with { Cast = DmuSpell((uint)AID.BlizzardIIIBlowout, 32.3, 5.0f, f.Center, 0f) });
        f.Frame(33.0);
        f.Change(1, a => a with { Cast = null });
        f.Change(90, a => a with { Cast = null });
        DmuEffectSync(f, 36.5, (uint)AID.BlizzardIIIBlowout, 90, 0, f.Center);
        DmuEffectSync(f, 37.3, (uint)AID.FlagrantFireIIIStack, 92, 100, f.Center, 100, 102);

        // Wave Cannon + Towers + DoubleTrouble + Lightning/Blizzard
        DmuIcon(f, 39.0, 100, IconID.spreadIcon);
        DmuEffectSync(f, 41.5, (uint)AID.WaveCannon, 90, 100, f.Center, 100);
        f.Change(91, a => a with { Cast = DmuSpell((uint)AID.TowerExplosion, 42.1, 3.0f, new(100f, 0f, 92f)) });
        f.Frame(42.5);
        f.Change(91, a => a with { Cast = null });
        DmuEffectSync(f, 45.1, (uint)AID.TowerExplosion, 91, 0, new(100f, 0f, 92f));
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.MysteryMagic, 47.8, 5.0f) });
        f.Change(90, a => a with { Cast = DmuSpell((uint)AID.ThrummingThunderIII, 47.8, 5.0f, f.Center, 0f) });
        f.Frame(48.0);
        DmuEffectSync(f, 48.8, (uint)AID.DoubleTroubleTrap1, 90, 0, f.Center);
        f.Change(1, a => a with { Cast = null });
        f.Change(90, a => a with { Cast = null });
        DmuEffectSync(f, 52.7, (uint)AID.ThrummingThunderIII, 90, 0, f.Center);

        // Light of Judgment + Hyperdrive
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.LightOfJudgment, 56.7, 5.0f) });
        f.Frame(57.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(61.8);
        DmuEffectSync(f, 65.0, (uint)AID.Hyperdrive, 90, 100, f.Center, 100);
        DmuEffectSync(f, 67.1, (uint)AID.Hyperdrive, 90, 101, f.Center, 101);
        DmuEffectSync(f, 69.2, (uint)AID.Hyperdrive, 90, 100, f.Center, 100);

        // Gravitas + Gravitational Wave + Revolting Ruin + DoubleTrouble
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.GravenImage, 76.5, 3.0f) });
        f.Frame(77.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(79.6);
        DmuEffectSync(f, 86.8, (uint)AID.BlizzardIIIBlowout, 91, 0, f.Center);
        for (var i = 0; i < 4; ++i) DmuEffectSync(f, 87.5 + i * 0.5, (uint)AID.Gravitas, 90, 100, f.Center, 100, 102);
        DmuEffectSync(f, 90.9, (uint)AID.Vitrophyre, 90, 100, f.Center, 100);
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.RevoltingRuinIII, 91.6, 5.0f) });
        f.Frame(92.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(96.7);
        DmuEffectSync(f, 97.0, (uint)AID.RevoltingRuinIII1, 90, 100, f.Center, 100);
        DmuEffectSync(f, 99.9, (uint)AID.RevoltingRuinIII1, 90, 101, f.Center, 101);
        DmuEffectSync(f, 100.7, (uint)AID.GravitationalWave, 91, 0, f.Center);
        DmuEffectSync(f, 105.3, (uint)AID.Gravitas, 90, 100, f.Center, 100, 102);
        DmuEffectSync(f, 109.3, (uint)AID.Vitrophyre, 90, 100, f.Center, 100);
        DmuEffectSync(f, 113.8, (uint)AID.IntemperateWill, 91, 0, f.Center);
        DmuEffectSync(f, 117.6, (uint)AID.DoubleTroubleTrap1, 90, 0, f.Center);

        // Second Light of Judgment + Hyperdrive
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.LightOfJudgment, 126.8, 5.0f) });
        f.Frame(127.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(131.9);
        DmuEffectSync(f, 135.1, (uint)AID.Hyperdrive, 90, 100, f.Center, 100);
        DmuEffectSync(f, 137.2, (uint)AID.Hyperdrive, 90, 101, f.Center, 101);
        DmuEffectSync(f, 139.3, (uint)AID.Hyperdrive, 90, 100, f.Center, 100);

        // TeleTrouncing + DoubleTrouble + GravenImage3 + Gaze
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.TeleTrouncing, 146.1, 5.0f) });
        f.Frame(146.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(151.2);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.TelePortentUP, 0, 0, START.AddSeconds(159.0))] });
        f.Frame(153.0);
        DmuEffectSync(f, 159.0, (uint)AID.TeleTrouncing1, 90, 0, f.Center);
        for (var i = 0; i < 9; ++i)
            DmuEffectSync(f, 160.0 + i * 0.2, (uint)AID.TeleTrouncing1, 90, 0, f.Center);
        DmuEffectSync(f, 167.4, (uint)AID.DoubleTroubleTrap1, 90, 0, f.Center);
        DmuEffectSync(f, 173.0, (uint)AID.IdyllicWill, 90, 100, f.Center, 100);
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.MysteryMagic, 180.9, 5.0f) });
        f.Change(90, a => a with { Cast = DmuSpell((uint)AID.ThrummingThunderIII, 180.9, 5.0f, f.Center, 0f) });
        f.Frame(181.5);
        f.Change(1, a => a with { Cast = null });
        f.Change(90, a => a with { Cast = null });
        DmuEffectSync(f, 185.9, (uint)AID.ThrummingThunderIII, 90, 0, f.Center);
        DmuEffectSync(f, 186.0, (uint)AID.AveMaria, 91, 0, f.Center);
    }

    private static void DmuP2Test()
    {
        Initialize();
        using var f = DmuFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);

        // Transition P1 -> P2
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true });
        f.Frame(5.0);
        Check(f.Native.StormbloodUltimatePhase == 1, $"DMU entered Phase 1 P2 GodKefka (actual={f.Native.StormbloodUltimatePhase})");

        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.Helper, f.Center));

        // Ultimate Embrace + Forsaken + Path of Light + AllThingsEnding + WingsOfDestruction
        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.UltimateEmbrace, 12.2, 5.0f, target: 100) });
        f.Frame(12.5);
        f.Change(10, a => a with { Cast = null });
        f.Frame(17.3);
        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.Forsaken, 25.5, 7.0f) });
        f.Frame(26.0);
        f.Change(10, a => a with { Cast = null });
        f.Frame(32.6);

        // Forsaken Icons + 8 Tower Sets + AllThingsEnding waves
        DmuIcon(f, 33.5, 100, IconID.TowerSpreadIcon);
        DmuIcon(f, 33.6, 101, IconID.TowerConeIcon);
        DmuIcon(f, 33.7, 102, IconID.TowerStackIcon);
        f.Actors.Add(Cll1Fixture.Actor(92, (uint)OID.Helper, new(100f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(93, (uint)OID.Helper, new(100f, 0f, 108f)));

        var tP2 = 36.0;
        for (var set = 1; set <= 8; ++set)
        {
            f.Frame(tP2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u));
            f.Frame(tP2 + 0.2, packet: new MechanicEventMapEffect(5, 0x00020001u), native: () => f.Region.MapEffect(5, 0x00020001u));
            DmuEffectSync(f, tP2 + 5.0, (uint)AID.ThePathOfLight, 92, 0, new(100f, 0f, 92f));
            DmuEffectSync(f, tP2 + 5.1, (uint)AID.ThePathOfLight, 93, 0, new(100f, 0f, 108f));
            tP2 += 6.0;
            if (set % 2 == 0)
            {
                f.Change(10, a => a with { Cast = DmuSpell((uint)AID.FuturesEndCast, tP2, 2.0f) });
                f.Frame(tP2 + 0.5);
                f.Change(10, a => a with { Cast = null });
                f.Frame(tP2 + 2.1);
                for (var c = 0; c < 4; ++c)
                    DmuEffectSync(f, tP2 + 2.5 + c * 0.2, (uint)AID.FuturesEndSpread, 10, (ulong)(100 + c), f.Center, (ulong)(100 + c));
                for (var c = 0; c < 4; ++c)
                {
                    f.Change(10, a => a with { Cast = DmuSpell((uint)AID.AllThingsEnding, tP2 + 4.0 + c * 0.5, 0.4f) });
                    f.Frame(tP2 + 4.1 + c * 0.5);
                    f.Change(10, a => a with { Cast = null });
                    DmuEffectSync(f, tP2 + 4.4 + c * 0.5, (uint)AID.AllThingsEnding, 10, 0, f.Center);
                }
                tP2 += 7.0;
            }
        }

        // LightOfJudgmentP2 + Trine + WingsOfDestruction + WingsOfDestructionTB + UltimateEmbrace
        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.LightOfJudgmentP2, tP2 + 1.0, 5.0f) });
        f.Frame(tP2 + 1.5);
        f.Change(10, a => a with { Cast = null });
        f.Frame(tP2 + 6.1);

        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.Trine, tP2 + 8.0, 3.0f) });
        f.Frame(tP2 + 8.1);
        f.Actors.Add(Cll1Fixture.Actor(94, (uint)OID.YellowTriangle, f.Center));
        f.Frame(tP2 + 8.5);
        f.Change(10, a => a with { Cast = null });
        f.Frame(tP2 + 11.1);

        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.WingsOfDestructionLeft, tP2 + 12.0, 4.0f) });
        f.Frame(tP2 + 12.5);
        f.Change(10, a => a with { Cast = null });
        f.Frame(tP2 + 16.1);

        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.WingsOfDestructionTB, tP2 + 17.0, 4.0f) });
        f.Frame(tP2 + 17.5);
        f.Change(10, a => a with { Cast = null });
        DmuEffectSync(f, tP2 + 21.1, (uint)AID.WingsOfDestructionTB1, 90, 100, f.Center, 100);

        f.Change(10, a => a with { Cast = DmuSpell((uint)AID.UltimateEmbrace, tP2 + 22.5, 5.0f, target: 100) });
        f.Frame(tP2 + 23.0);
        f.Change(10, a => a with { Cast = null });
        f.Frame(tP2 + 27.6);
    }

    private static void DmuP3Test()
    {
        Initialize();
        using var f = DmuFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);

        // Transition P1 -> P2 -> P3
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true, Hp = 900000, MaxHp = 1000000 });
        f.Frame(1.0);
        f.Change(1, a => a with { Dead = false, Targetable = true, Hp = 1000000 });
        f.Change(10, a => a with { Targetable = false, Hp = 900000, MaxHp = 1000000 });
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Chaos, new(90f, 0f, 100f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Exdeath, new(110f, 0f, 100f)) with { Targetable = false });
        f.Frame(5.0);
        Check(f.Native.StormbloodUltimatePhase == 2, $"DMU entered Phase 2 P3 (actual={f.Native.StormbloodUltimatePhase})");

        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));

        // AeroIIIAssault + DefinitionOfInsanity + Exdeath targetable + TheDecisiveBattle + BowelsOfAgony
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.AeroIIIAssault, 7.4, 3.0f) });
        f.Frame(7.8);
        f.Change(1, a => a with { Cast = null });
        f.Frame(10.5);
        f.Change(1, a => a with { Cast = DmuSpell((uint)AID.DefinitionOfInsanity, 44.2, 4.0f) });
        f.Frame(44.5);
        f.Change(1, a => a with { Cast = null });
        f.Change(21, a => a with { Targetable = true });
        f.Change(22, a => a with { Targetable = true });
        f.Frame(48.3);
        f.Change(21, a => a with { Cast = DmuSpell((uint)AID.TheDecisiveBattle, 51.5, 3.0f) });
        f.Change(22, a => a with { Cast = DmuSpell((uint)AID.TheDecisiveBattle1, 51.5, 3.0f) });
        f.Frame(52.0);
        f.Change(21, a => a with { Cast = null });
        f.Change(22, a => a with { Cast = null });
        f.Frame(54.6);
        f.Change(21, a => a with { Cast = DmuSpell((uint)AID.BowelsOfAgony, 69.0, 5.0f) });
        f.Frame(69.5);
        f.Change(21, a => a with { Cast = null });
        f.Frame(74.1);

        // Crystals + WaterCrystal + ThunderIII + ThunderIIITB + Implosion + UmbraSmash + UltimaBlaster
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.WaterP3, new(100f, 0f, 85f)));
        f.Actors.Add(Cll1Fixture.Actor(31, (uint)OID.FireP3, new(85f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(32, (uint)OID.WindP3, new(115f, 0f, 100f)));
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.DynamicFluid, 0, 0, START.AddSeconds(88.0))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.DynamicFluid, 0, 0, START.AddSeconds(88.0))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.Entropy, 0, 0, START.AddSeconds(95.0))] });
        f.Change(103, a => a with { Statuses = [new ReplayStatus((uint)SID.Entropy, 0, 0, START.AddSeconds(95.0))] });
        f.Frame(76.0);
        f.Change(22, a => a with { Cast = DmuSpell((uint)AID.ThunderIII, 86.4, 7.0f) });
        f.Frame(87.0);
        f.Change(22, a => a with { Cast = null });
        f.Frame(93.5);
        DmuEffectSync(f, 94.2, (uint)AID.Tsunami, 90, 100, f.Center, 100);
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Frame(95.0);

        f.Change(22, a => a with { Cast = DmuSpell((uint)AID.ThunderIIITBCast, 98.4, 5.0f) });
        f.Frame(99.0);
        f.Change(22, a => a with { Cast = null });
        DmuEffectSync(f, 103.5, (uint)AID.ThunderIIITB, 90, 100, f.Center, 100);
        DmuEffectSync(f, 106.5, (uint)AID.ThunderIIITB, 90, 100, f.Center, 100);

        f.Change(21, a => a with { Cast = DmuSpell((uint)AID.LongitudinalImplosion, 111.3, 5.0f) });
        f.Frame(112.0);
        f.Change(21, a => a with { Cast = null });
        DmuEffectSync(f, 117.1, (uint)AID.Shockwave, 90, 0, f.Center);
        DmuEffectSync(f, 119.1, (uint)AID.Shockwave, 90, 0, f.Center);
        DmuEffectSync(f, 119.2, (uint)AID.Shockwave, 90, 0, f.Center);
        f.Actors.RemoveAll(a => a.Id == 31);
        DmuEffectSync(f, 122.0, (uint)AID.Inferno, 90, 102, f.Center, 102);

        // LimitCut + UmbraSmash + VacuumWave + Cyclone
        DmuEffectSync(f, 123.0, (uint)AID.UltimaBlaster, 90, 0, new(100f, 0f, 80f));
        DmuEffectSync(f, 123.2, (uint)AID.UltimaBlaster, 91, 0, new(120f, 0f, 100f));
        DmuIcon(f, 124.0, 100, IconID.OrbNumber1, 100);
        f.Change(21, a => a with { Cast = DmuSpell((uint)AID.UmbraSmash, 131.3, 5.0f) });
        f.Frame(131.8);
        f.Change(21, a => a with { Cast = null });
        DmuEffectSync(f, 136.4, (uint)AID.UmbraSmash, 21, 0, f.Center);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Headwind, 0, 0, START.AddSeconds(145.0))] });
        f.Change(22, a => a with { Cast = DmuSpell((uint)AID.VacuumWave, 137.0, 3.0f) });
        f.Frame(137.5);
        f.Change(22, a => a with { Cast = null });
        DmuEffectSync(f, 139.5, (uint)AID.VacuumWave, 22, 0, f.Center);
        for (var i = 0; i < 8; ++i)
            DmuEffectSync(f, 140.0 + i * 0.2, (uint)AID.Cyclone, 90, 100, f.Center, 100);
        for (var i = 0; i < 8; ++i)
            DmuEffectSync(f, 145.0 + i * 0.2, (uint)AID.UltimaBlasterBait, 90, 0, f.Center);
    }

    private static void DmuP4Test()
    {
        Initialize();
        using var f = DmuFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);

        // Transition P1 -> P2 -> P3 -> P4
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true, Hp = 900000, MaxHp = 1000000 });
        f.Frame(1.0);
        f.Change(10, a => a with { Targetable = false, Hp = 900000, MaxHp = 1000000 });
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Chaos, new(90f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Exdeath, new(110f, 0f, 100f)));
        f.Frame(2.0);
        f.Change(21, a => a with { Dead = true, Hp = 0 });
        f.Change(22, a => a with { Dead = true, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(23, (uint)OID.NeoExdeath, new(100f, 0f, 88f)) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(24, (uint)OID.ChaosP4, new(100f, 0f, 112f)) with { Targetable = false });
        f.Frame(3.0);
        Check(f.Native.StormbloodUltimatePhase == 3, $"DMU entered Phase 3 P4 (actual={f.Native.StormbloodUltimatePhase})");

        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Change(12, a => a with { Targetable = true });
        f.Frame(5.1);

        f.Change(12, a => a with { Cast = DmuSpell((uint)AID.KefkaSays, 10.3, 5.0f) });
        f.Frame(10.8);
        f.Change(12, a => a with { Cast = null });
        f.Frame(15.4);

        // MysteryMagic 1 + GrandCross 1 + TsunamiInferno 1
        f.Change(12, a => a with { Cast = DmuSpell((uint)AID.MysteryMagic, 20.0, 5.0f) });
        f.Change(90, a => a with { Cast = DmuSpell((uint)AID.BlizzardIIIBlowout, 20.0, 5.0f, f.Center, 0f) });
        f.Frame(20.5);
        f.Change(12, a => a with { Cast = null });
        f.Change(90, a => a with { Cast = null });
        DmuEffectSync(f, 25.1, (uint)AID.BlizzardIIIBlowout, 90, 0, f.Center);

        f.Change(23, a => a with { Statuses = [new ReplayStatus((uint)SID.TellingTruthBuff, 0x462, 0, START.AddSeconds(40.0))] });
        f.Change(23, a => a with { Cast = DmuSpell((uint)AID.GrandCross, 26.0, 3.0f) });
        f.Frame(26.5);
        f.Change(23, a => a with { Cast = null });
        f.Frame(29.1);
        f.Change(24, a => a with { Statuses = [new ReplayStatus((uint)SID.TellingTruthBuff, 0x460, 0, START.AddSeconds(45.0))] });
        f.Change(24, a => a with { Cast = DmuSpell((uint)AID.P4Tsunami, 30.0, 3.0f) });
        f.Frame(30.5);
        f.Change(24, a => a with { Cast = null });
        f.Frame(33.1);
    }

    private static void DmuP5Test()
    {
        Initialize();
        using var f = DmuFixture();
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(0.1);

        // Transition P1 -> P2 -> P3 -> P4 -> P5
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true, Hp = 900000, MaxHp = 1000000 });
        f.Frame(1.0);
        f.Change(10, a => a with { Targetable = false, Hp = 900000, MaxHp = 1000000 });
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Chaos, new(90f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Exdeath, new(110f, 0f, 100f)));
        f.Frame(2.0);
        f.Change(21, a => a with { Dead = true, Hp = 0 });
        f.Change(22, a => a with { Dead = true, Hp = 0 });
        f.Frame(3.0);
        f.Change(12, a => a with { Dead = true, Hp = 0 });
        f.Frame(4.0);
        Check(f.Native.StormbloodUltimatePhase == 4, $"DMU entered Phase 4 P5 (actual={f.Native.StormbloodUltimatePhase})");

        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.Helper, f.Center));
        f.Change(13, a => a with { Targetable = true });
        f.Frame(4.2);

        // UltimaRepeater + FellForces + ChaoticFlood + ChaoticFloodStack
        f.Change(13, a => a with { Cast = DmuSpell((uint)AID.UltimaRepeaterCast, 7.2, 4.0f) });
        f.Frame(7.5);
        f.Change(13, a => a with { Cast = null });
        f.Frame(11.3);
        for (var i = 0; i < 9; ++i)
            DmuEffectSync(f, 12.0 + i * 0.5, (uint)AID.FellForces, 90, 100, f.Center, 100);

        f.Change(13, a => a with { Cast = DmuSpell((uint)AID.ChaoticFlood, 17.5, 5.0f, target: 100) });
        (Vector3 Pos, float Rot)[] floodWaves =
        [
            (new(100f, 0f, 88f), MathF.PI * 0.5f), (new(100f, 0f, 112f), MathF.PI * 0.5f),
            (new(88f, 0f, 100f), 0f), (new(100f, 0f, 112f), MathF.PI * 0.5f),
            (new(100f, 0f, 88f), MathF.PI * 0.5f), (new(88f, 0f, 100f), 0f),
            (new(112f, 0f, 100f), 0f), (new(100f, 0f, 88f), MathF.PI * 0.5f),
        ];
        for (var i = 0; i < floodWaves.Length; ++i)
        {
            var (pos, rot) = floodWaves[i];
            var t = 18.0 + i * 0.2;
            f.Change(90, a => a with { Position = pos, Rotation = rot, Cast = DmuSpell((uint)AID.ChaoticFloodAOEDisplay, t + 0.15, 0.2f, pos, rot) });
            f.Frame(t + 0.05);
            f.Change(90, a => a with { Cast = null });
            DmuEffectSync(f, t + 0.15, (uint)AID.ChaoticFloodAOEDisplay, 90, 0, pos);
        }
        f.Change(13, a => a with { Cast = null });
        for (var i = 0; i < 4; ++i)
            DmuEffectSync(f, 20.0 + i * 0.2, (uint)AID.ChaoticFloodStack, 90, 100, f.Center, 100);
        for (var i = 0; i < 8; ++i)
            DmuEffectSync(f, 21.0 + i * 0.2, (uint)AID.ChaoticFloodAOE, 90, 0, floodWaves[i].Pos);
    }

    private static void DmuColdAndResetTest()
    {
        Initialize();
        using var f = DmuFixture(combat: false);
        f.Frame(0.1);
        Check(!f.Native.Active, "DMU stays inactive out of combat");

        f.Change(1, a => a with { InCombat = true, TargetId = 100 });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0, "DMU cold activation on combat");

        // Director wipe resets encounter cleanly
        f.Frame(2.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && !f.Native.Completed, "DMU Director 0x40000005u wipe resets encounter");

        // Re-pull with fresh P1 Boss actor after wipe (0x40000011u clears wipeInProgress) -> advance to P5 -> KefkaP5 death completion
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x4C30u, f.Center) with { Hp = 1000000, MaxHp = 1000000, InCombat = true, TargetId = 100 });
        f.Frame(2.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0, "DMU re-activates on re-pull after wipe");
        f.Change(2, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(10, a => a with { Targetable = true, Hp = 900000, MaxHp = 1000000 });
        f.Frame(3.0);
        f.Change(10, a => a with { Targetable = false, Hp = 900000, MaxHp = 1000000 });
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Chaos, new(90f, 0f, 100f)));
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Exdeath, new(110f, 0f, 100f)));
        f.Frame(4.0);
        f.Change(21, a => a with { Dead = true, Hp = 0 });
        f.Change(22, a => a with { Dead = true, Hp = 0 });
        f.Frame(5.0);
        f.Change(12, a => a with { Dead = true, Hp = 0 });
        f.Frame(6.0);
        Check(f.Native.StormbloodUltimatePhase == 4, "DMU reached P5 before completion");
        f.Change(13, a => a with { Dead = true, Hp = 0 });
        f.Frame(7.0);
        Check(f.Native.Completed && !f.Native.Active, "DMU P5 Kefka death completes encounter");
    }
}
