using System.Numerics;
using BossMod;
using BossMod.Endwalker.Ultimate.DSW1;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerUltimateDSW1(Action<string, Action> run)
    {
        run("EndwalkerUltimateDSW1 Lumina CFC BNpcName Action ExtraCastTime and square arena parity", Dsw1ClientAndGridTest);
        run("EndwalkerUltimateDSW1 P0 Main Phase differential parity", Dsw1MainPhaseTest);
        run("EndwalkerUltimateDSW1 P1 Pure Heart Phase differential parity", Dsw1PureHeartPhaseTest);
        run("EndwalkerUltimateDSW1 cold activation wipe reset and DSW2 ownership", Dsw1ColdAndResetTest);
    }

    private static CastrumFixture Dsw1Fixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: EndwalkerUltimateCatalog.DSW1)
        {
            ContentFinderOverride = 788,
        };
        f.Change(1, a => a with { Position = new(100f, 0f, 92f), HitboxRadius = 4.002f, TargetId = 100 });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.SerGrinnaux, new(100f, 0f, 108f)) with { HitboxRadius = 4.002f, TargetId = 101 });
        f.Actors.Add(Cll1Fixture.Actor(3, (uint)OID.SerCharibert, new(100f, 0f, 100f)) with { Targetable = false, HitboxRadius = 4.002f });
        uint[] jobs = [19u, 21u, 24u, 28u, 20u, 22u, 23u, 25u];
        for (var i = 0; i < 8; ++i)
        {
            var id = (ulong)(100 + i);
            var angle = i * (2f * MathF.PI / 8f);
            var pos = EndwalkerUltimateCatalog.DSW1Center + new Vector3(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            f.Change(id, a => a with { Position = pos, HitboxRadius = 0.5f, ClassJob = jobs[i] });
        }
        return f;
    }

    private static ReplayCast Dsw1Spell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? EndwalkerUltimateCatalog.DSW1Center, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void Dsw1Icon(CastrumFixture f, double at, ulong actorId, IconID icon)
        => f.Frame(at, packet: new MechanicEventIcon((uint)icon, actorId, actorId),
            native: () => f.Region.Icon(actorId, (uint)icon, actorId));

    private static void Dsw1Pate(CastrumFixture f, double at, ulong actorId, ushort pate)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(actorId, pate),
            native: () => f.Region.PlayActionTimeline(actorId, pate));

    private static void Dsw1Tether(CastrumFixture f, double at, ulong src, TetherID tether, ulong tgt, bool lost = false)
    {
        f.Change(src, a => a with { Tethers = lost ? [] : [new ReplayTether((ushort)tether, tgt)] });
        f.Frame(at);
    }

    private static void Dsw1EffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
    {
        if (targets.Length > 0)
            f.EffectAt(at, aid, source, target, pos, targets);
        else
        {
            f.Frame(at, compare: false,
                packet: new MechanicEventActionEffect(source, 1, aid, target, (uint)at, pos, 0, 0, 0, []),
                native: () => f.Region.Effect(source, aid, target, pos, (uint)at));
            f.Frame(at + 0.01);
        }
    }

    private static void Dsw1ClientAndGridTest()
    {
        Initialize();

        var cfc788 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(788);
        Check(cfc788.HasValue && cfc788.Value.TerritoryType.RowId == 968u && cfc788.Value.Name.ToString() == "幻想龙诗绝境战",
            $"Lumina CFC 788 -> T{cfc788?.TerritoryType.RowId} Name='{cfc788?.Name}'");
        Check(Service.LuminaSheet<Lumina.Excel.Sheets.BNpcName>()!.Any(r => r.Singular.ToString() == EndwalkerUltimateCatalog.DSW1.Name),
            $"Lumina BNpcName contains {EndwalkerUltimateCatalog.DSW1.Name}");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(EndwalkerUltimateCatalog.DSW1.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"DSW1 Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(EndwalkerUltimateCatalog.Dsw1ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:{extra}");
        }
        Check(extraMismatches.Count == 0, $"DSW1 ExtraCastTime mismatches: {string.Join(",", extraMismatches)}");

        using var f = Dsw1Fixture();
        f.Frame(0);
        for (var x = 75f; x <= 125f; x += 1.37f)
            for (var z = 75f; z <= 125f; z += 1.41f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"DSW1 Square22 InBounds mismatch at ({x:F2},{z:F2})");
    }

    private static void Dsw1MainPhaseTest()
    {
        using var f = Dsw1Fixture();
        f.Frame(0);

        // 1. HoliestOfHoly (t=5.2, 4s)
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestOfHoly, 5.2, 4.0f, new(100f, 0f, 92f)) });
        f.Frame(5.2);
        f.Change(1, a => a with { Cast = null });
        f.Frame(9.2);

        // 2. Heavensblaze: EmptyDimension + HolyShieldBash + HolyBladedance + Heavensblaze
        f.Change(2, a => a with { Cast = Dsw1Spell((uint)AID.EmptyDimension, 17.4, 5.0f, new(100f, 0f, 108f)) });
        f.Frame(17.4);
        Dsw1Tether(f, 18.0, 1, TetherID.HolyBladedance, 101);
        Dsw1Tether(f, 19.0, 1, TetherID.HolyBladedance, 101, lost: true);
        Dsw1Tether(f, 19.1, 1, TetherID.HolyBladedance, 104); // non-tank trigger for Avoid baiting!
        f.Frame(20.0);
        Dsw1Tether(f, 20.5, 1, TetherID.HolyBladedance, 104, lost: true);
        Dsw1Tether(f, 20.6, 1, TetherID.HolyBladedance, 101);
        f.Change(2, a => a with { Cast = null });
        f.Frame(22.4);
        f.Change(3, a => a with { Cast = Dsw1Spell((uint)AID.Heavensblaze, 22.5, 5.0f, target: 104) });
        f.Frame(22.6);
        Dsw1EffectSync(f, 23.0, (uint)AID.HolyShieldBash, 1, 101, f.Center);
        Dsw1EffectSync(f, 25.0, (uint)AID.HolyBladedanceAOE, 200, 0, f.Center);
        f.Change(3, a => a with { Cast = null });
        f.Frame(27.5);

        // 3. HyperdimensionalSlash (t=37.9, 5.0s + 1.1s + 7.1s)
        Dsw1Icon(f, 37.5, 100, IconID.HyperdimensionalSlash);
        Dsw1Icon(f, 37.55, 101, IconID.HyperdimensionalSlash);
        Dsw1Icon(f, 37.6, 104, IconID.HyperdimensionalSlash);
        Dsw1Icon(f, 37.65, 105, IconID.HyperdimensionalSlash);
        // Move 100 near projected tear edge & near 101 to verify TearPosition Square22 clamp + risky tears + hints
        f.Change(100, a => a with { Position = new(101f, 0f, 121f) });
        f.Change(101, a => a with { Position = new(102f, 0f, 114f) });
        f.Change(2, a => a with { Cast = Dsw1Spell((uint)AID.HyperdimensionalSlash, 37.9, 5.0f, new(100f, 0f, 108f)) });
        f.Frame(38.0);
        f.Change(2, a => a with { Cast = null });
        f.Frame(42.9);
        f.Actors.Add(Cll1Fixture.Actor(201, (uint)OID.AetherialTear, new(101f, 0f, 122f)));
        f.Actors.Add(Cll1Fixture.Actor(202, (uint)OID.AetherialTear, new(78f, 0f, 100f)));
        Dsw1EffectSync(f, 44.0, (uint)AID.HyperdimensionalSlashAOERest, 200, 0, f.Center);
        Dsw1Icon(f, 47.0, 102, IconID.HyperdimensionalSlash);
        Dsw1Icon(f, 47.05, 103, IconID.HyperdimensionalSlash);
        f.Change(100, a => a with { Position = new(100f, 0f, 112f) });
        f.Frame(48.0);
        Dsw1EffectSync(f, 51.1, (uint)AID.HyperdimensionalSlashAOERest, 200, 0, f.Center);

        // 4. ShiningBlade (FaithUnmoving KB + HoliestOfHoly + 0x1E43 + ShiningBlade charge + 11 Flares + Execution)
        f.Change(1, a => a with { Position = new(78f, 0f, 100f), TargetId = 100 });
        f.Change(2, a => a with { Cast = Dsw1Spell((uint)AID.FaithUnmoving, 55.0, 4.0f, new(100f, 0f, 108f)) });
        f.Frame(55.0);
        Dsw1Pate(f, 56.0, 1, 0x1E43);
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestOfHoly, 56.1, 4.0f, new(78f, 0f, 100f)) });
        f.Frame(56.5);
        // Move viewer near edge to test knockback into wall + into tear + aim away from boss hints
        f.Change(100, a => a with { Position = new(82f, 0f, 108f) });
        f.Frame(57.5);
        f.Change(2, a => a with { Cast = null });
        f.Frame(59.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(60.1);
        Dsw1EffectSync(f, 61.0, (uint)AID.ShiningBlade, 1, 0, new(100f, 0f, 78f));
        for (var fl = 0; fl < 11; ++fl)
        {
            var fAt = 61.5 + fl * 0.55;
            f.Actors.Add(Cll1Fixture.Actor((ulong)(300 + fl), (uint)OID.Brightsphere, f.Center) with
            {
                Cast = Dsw1Spell((uint)AID.BrightFlare, fAt, 0.45f),
            });
            f.Frame(fAt);
            f.Change((ulong)(300 + fl), a => a with { Cast = null });
            Dsw1EffectSync(f, fAt + 0.45, (uint)AID.BrightFlare, (ulong)(300 + fl), 0, f.Center);
        }
        Dsw1EffectSync(f, 68.0, (uint)AID.Execution, 1, 100, f.Center);
        f.Frame(68.6);

        // 5. HoliestHallowing (interrupt early -> must wait full 4s before exiting!)
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestHallowing, 71.3, 4.0f) });
        f.Frame(71.3);
        f.Change(1, a => a with { Cast = null });
        f.Frame(72.5);
        Check(f.Native.StormbloodUltimateTimeline?.CurrentId == 0x40001u,
            "DSW1 HoliestHallowing custom state stays active until 4s even if interrupted early");
        f.Frame(75.3);

        // 6. Heavensflame (icons 281..284 + FaithUnmoving KB + ArmsLength immunity hint + untether)
        Dsw1Icon(f, 79.8, 100, IconID.HeavensflameCircle);
        Dsw1Icon(f, 79.85, 104, IconID.HeavensflameCircle);
        Dsw1Icon(f, 79.9, 102, IconID.HeavensflameTriangle);
        Dsw1Icon(f, 79.95, 105, IconID.HeavensflameTriangle);
        f.Change(3, a => a with { Cast = Dsw1Spell((uint)AID.Heavensflame, 80.2, 7.0f) });
        f.Frame(80.2);
        f.Change(2, a => a with { Cast = Dsw1Spell((uint)AID.FaithUnmoving, 81.3, 4.0f, new(100f, 0f, 108f)) });
        f.Change(100, a => a with { Statuses = [new ReplayStatus(1209u, 0, 0, START.AddSeconds(87))] }); // ArmsLength
        f.Frame(82.0);
        Dsw1Tether(f, 82.5, 100, TetherID.Heavensflame, 104, lost: true);
        f.Change(2, a => a with { Cast = null });
        f.Frame(85.3);
        f.Change(3, a => a with { Cast = null });
        f.Frame(87.2);
        Dsw1EffectSync(f, 87.8, (uint)AID.HeavensflameAOE, 200, 0, f.Center);

        // 7. HoliestHallowing 2 -> EmptyFullDimension -> HoliestHallowing 3 -> HoliestOfHoly -> Enrage -> P1 transition
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestHallowing, 89.4, 4.0f) });
        f.Frame(89.4);
        f.Change(1, a => a with { Cast = null });
        f.Frame(93.4);
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestOfHoly, 97.5, 4.0f) });
        f.Change(2, a => a with { Cast = Dsw1Spell((uint)AID.FullDimension, 97.5, 6.0f, new(100f, 0f, 108f)) });
        f.Frame(97.5);
        f.Change(1, a => a with { Cast = null });
        f.Frame(101.5);
        f.Change(2, a => a with { Cast = null });
        f.Frame(103.5);
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestHallowing, 108.6, 4.0f) });
        f.Frame(108.6);
        f.Change(1, a => a with { Cast = null });
        f.Frame(112.6);
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.HoliestOfHoly, 117.6, 4.0f) });
        f.Frame(117.6);
        f.Change(1, a => a with { Cast = null });
        f.Frame(121.6);
        f.Change(1, a => a with { Cast = Dsw1Spell((uint)AID.BrightbladesSteel, 123.8, 3.0f) });
        f.Frame(123.8);
        f.Change(1, a => a with { Cast = null, Hp = 1, Targetable = false });
        f.Change(2, a => a with { Hp = 1, Targetable = false });
        f.Frame(126.8);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 1,
            "DSW1 transitions P0 -> P1 Pure Heart when both Adelphel and Grinnaux are killed");
    }

    private static void Dsw1PureHeartPhaseTest()
    {
        using var f = Dsw1Fixture();
        f.Frame(0);
        f.Change(1, a => a with { Hp = 1, Targetable = false });
        f.Change(2, a => a with { Hp = 1, Targetable = false });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 1, "DSW1 enters Pure Heart phase");

        f.Change(3, a => a with { Targetable = true });
        f.Frame(5.0);
        f.Change(3, a => a with { Cast = Dsw1Spell((uint)AID.PureOfHeart, 5.1, 35.5f) });
        f.Frame(5.2);

        for (var wave = 0; wave < 4; ++wave)
        {
            var t0 = (ulong)(100 + wave * 2);
            var t1 = (ulong)(101 + wave * 2);
            f.Change(t0, a => a with { Position = new(100f, 0f, 102f) });
            f.Change(t1, a => a with { Position = new(101f, 0f, 102f) });
            var at = 20.5 + wave * 5.0;
            f.Frame(at - 0.5);
            Dsw1EffectSync(f, at, (uint)AID.Brightwing, 200, t0, f.Center, t0, t1);
            f.Change(t0, a => a with { Statuses = [new ReplayStatus((uint)SID.Skyblind, 0, 0, START.AddSeconds(at + 4.0))] });
            f.Frame(at + 0.5);
            f.Actors.Add(Cll1Fixture.Actor((ulong)(400 + wave), (uint)OID.Helper, new(100f, 0f, 102f)) with
            {
                Cast = Dsw1Spell((uint)AID.Skyblind, at + 1.0, 2.5f, new(100f, 0f, 102f)),
            });
            f.Change(t0, a => a with { Statuses = [] });
            f.Frame(at + 1.5);
            f.Change((ulong)(400 + wave), a => a with { Cast = null });
            f.Frame(at + 3.5);
            f.Change(t0, a => a with { Position = new(100f, 0f, 114f) });
            f.Change(t1, a => a with { Position = new(100f, 0f, 115f) });
        }

        f.Change(3, a => a with { Cast = null });
        f.Frame(40.6);
        f.Change(3, a => a with { Targetable = false, Hp = 1 });
        f.Frame(42.7);
        Check(!f.Native.Active && f.Native.Completed, "DSW1 completes cleanly when SerCharibert is killed");
    }

    private static void Dsw1ColdAndResetTest()
    {
        Check(BozjaCatalog.Owns(EndwalkerUltimateCatalog.DSW1Territory, EndwalkerUltimateCatalog.DSW1PrimaryOid),
            "DSW1 owns 0x3139u on territory 968");
        Check(BozjaCatalog.Owns(EndwalkerUltimateCatalog.DSW1Territory, 0x313Cu),
            "DSW2 0x313Cu is now also owned on shared territory 968");

        using var f = Dsw1Fixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = Dsw1Spell((uint)AID.HoliestOfHoly, 0.0, 4.0f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0,
            "DSW1 cold activation enters Main phase cleanly");

        f.Frame(2.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "DSW1 Director 0x40000005u resets encounter");

        f.Frame(2.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.SerAdelphel, new(100f, 0f, 92f)) with { InCombat = true, Targetable = true, HitboxRadius = 4.002f });
        f.Frame(2.5);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0 && !f.Native.Completed,
            "DSW1 re-pulls cleanly after Director reset");
    }
}
