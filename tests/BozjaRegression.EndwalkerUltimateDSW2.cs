using System.Numerics;
using BossMod;
using BossMod.Endwalker.Ultimate.DSW2;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerUltimateDSW2(Action<string, Action> run)
    {
        run("EndwalkerUltimateDSW2 Lumina CFC BNpcName Action ExtraCastTime and circle/square arena parity", Dsw2ClientAndGridTest);
        run("EndwalkerUltimateDSW2 P2 Thordan P3 Nidhogg and P4 Eyes differential parity", Dsw2EarlyPhasesTest);
        run("EndwalkerUltimateDSW2 P4 Intermission P5 King Thordan P6 Dragons and P7 DKT differential parity", Dsw2LatePhasesTest);
        run("EndwalkerUltimateDSW2 cold activation wipe reset and P4 intermission rewind failure", Dsw2ColdResetAndRewindTest);
    }

    private static CastrumFixture Dsw2Fixture(bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: EndwalkerUltimateCatalog.DSW2)
        {
            ContentFinderOverride = 788,
        };
        f.Change(1, a => a with { Position = new(100f, 0f, 92f), HitboxRadius = 5.001f, TargetId = 100 });
        f.Actors.Add(Cll1Fixture.Actor(2, (uint)OID.ArenaFeatures, EndwalkerUltimateCatalog.DSW1Center) with { HitboxRadius = 2.0f, Targetable = false });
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

    private static ReplayCast Dsw2Spell(uint action, double at, float total, Vector3? origin = null, float rot = 0f, ulong target = 0, bool isSpell = true)
        => new(action, target, origin ?? EndwalkerUltimateCatalog.DSW1Center, rot,
            START.AddSeconds(at), START.AddSeconds(at + total), false, false)
        {
            IsSpell = isSpell,
            TotalTime = total,
        };

    private static void Dsw2EffectSync(CastrumFixture f, double at, uint aid, ulong source, ulong target, Vector3 pos, params ulong[] targets)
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

    private static void Dsw2ClientAndGridTest()
    {
        Initialize();

        var cfc788 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(788);
        Check(cfc788.HasValue && cfc788.Value.TerritoryType.RowId == 968u && cfc788.Value.Name.ToString() == "幻想龙诗绝境战",
            $"Lumina CFC 788 -> T{cfc788?.TerritoryType.RowId} Name='{cfc788?.Name}'");
        Check(Service.LuminaSheet<Lumina.Excel.Sheets.BNpcName>()!.Any(r => r.Singular.ToString() == EndwalkerUltimateCatalog.DSW2.Name),
            $"Lumina BNpcName contains {EndwalkerUltimateCatalog.DSW2.Name}");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<AID>().Select(a => (uint)a)
            .Concat(EndwalkerUltimateCatalog.DSW2.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"DSW2 Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(EndwalkerUltimateCatalog.Dsw2ExtraCastTime(aid) * 10f - extra) >= 0.01f)
                extraMismatches.Add($"{aid}:cn={extra} catalog={EndwalkerUltimateCatalog.Dsw2ExtraCastTime(aid)}");
        }
        Check(extraMismatches.Count == 0, $"DSW2 ExtraCastTime100ms matches CN sqpack ({string.Join(", ", extraMismatches)})");

        using var f = Dsw2Fixture();
        f.Frame(0);
        void CompareArenaGrid(string label)
        {
            for (var x = 76f; x <= 124f; x += 1.49f)
                for (var z = 76f; z <= 124f; z += 1.49f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        $"DSW2 {label} arena parity mismatch at ({x:R},{z:R})");
        }

        // Phase 0: BoundsCircle (48-gon R=21)
        CompareArenaGrid("Circle21");

        // Phase 1: P3 transitions to ArenaBoundsSquare(22)
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(10, (uint)OID.BossP3, EndwalkerUltimateCatalog.DSW1Center) with { HitboxRadius = 8.019f, Targetable = false });
        f.Frame(1.0);
        CompareArenaGrid("Square22");
    }

    private static void Dsw2EarlyPhasesTest()
    {
        Initialize();
        using var f = Dsw2Fixture();
        f.Actors.Add(Cll1Fixture.Actor(11, (uint)OID.SerAdelphel, new(95f, 0f, 100f)) with { HitboxRadius = 4.002f });
        f.Actors.Add(Cll1Fixture.Actor(12, (uint)OID.SerJanlenoux, new(105f, 0f, 100f)) with { HitboxRadius = 4.002f });
        f.Actors.Add(Cll1Fixture.Actor(13, (uint)OID.SerZephirin, new(110f, 0f, 90f)) with { HitboxRadius = 4.002f });
        f.Actors.Add(Cll1Fixture.Actor(14, (uint)OID.SerGuerrique, new(100f, 0f, 112f)) with { HitboxRadius = 4.002f });
        f.Actors.Add(Cll1Fixture.Actor(15, (uint)OID.SerIgnasse, new(100f, 0f, 80f)) with { Rotation = 0f, HitboxRadius = 4.002f });
        f.Frame(0);

        // P2.0 AscalonsMercyConcealed + AscalonMight
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.AscalonsMercyConcealed, 1.0, 3.0f) });
        f.Frame(2.0);
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Oid = (uint)OID.Helper, Position = EndwalkerUltimateCatalog.DSW1Center, Rotation = 0.4f, Cast = Dsw2Spell((uint)AID.AscalonsMercyConcealedAOE, 4.1, 1.5f, rot: 0.4f) });
        f.Frame(4.5);
        f.Change(20, a => a with { Cast = null });
        Dsw2EffectSync(f, 5.6, (uint)AID.AscalonsMercyConcealedAOE, 20, 100, f.Center, 100);
        f.Frame(6.0);
        Dsw2EffectSync(f, 7.0, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);
        Dsw2EffectSync(f, 8.2, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);
        Dsw2EffectSync(f, 9.4, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);

        // P2.1 Strength of the Ward
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.StrengthOfTheWard, 10.0, 4.0f) });
        f.Frame(11.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(14.1);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(15.0);
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.LightningStorm, 16.0, 5.7f) });
        f.Frame(16.2);
        f.Frame(17.0, packet: new MechanicEventPlayActionTimeline(14, 0x1E43), native: () => f.Region.PlayActionTimeline(14, 0x1E43));
        f.Frame(17.1, packet: new MechanicEventPlayActionTimeline(15, 0x1E43), native: () => f.Region.PlayActionTimeline(15, 0x1E43));
        f.Change(1, a => a with { Cast = null });
        f.Frame(22.0);
        Dsw2EffectSync(f, 22.3, (uint)AID.HeavyImpactHit1, 20, 100, new(100f, 0f, 112f), 100);
        Dsw2EffectSync(f, 22.4, (uint)AID.SpiralThrust, 15, 100, new(100f, 0f, 80f), 100);
        Dsw2EffectSync(f, 24.2, (uint)AID.HeavyImpactHit2, 20, 100, new(100f, 0f, 112f), 100);
        Dsw2EffectSync(f, 24.4, (uint)AID.LightningStormAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, 26.1, (uint)AID.HeavyImpactHit3, 20, 100, new(100f, 0f, 112f), 100);
        Dsw2EffectSync(f, 28.0, (uint)AID.HeavyImpactHit4, 20, 100, new(100f, 0f, 112f), 100);
        Dsw2EffectSync(f, 29.0, (uint)AID.AscalonsMercyConcealedAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, 29.9, (uint)AID.HeavyImpactHit5, 20, 100, new(100f, 0f, 112f), 100);

        // SOTW2 leaps + charges + Conviction1 towers
        f.Frame(30.5, packet: new MechanicEventIcon((uint)IconID.SkywardLeapP2, 104, 104), native: () => f.Region.Icon(104, (uint)IconID.SkywardLeapP2, 104));
        f.Change(11, a => a with { Tethers = [new ReplayTether((ushort)TetherID.HolyShieldBash, 100)] });
        f.Change(12, a => a with { Tethers = [new ReplayTether((ushort)TetherID.HolyShieldBash, 101)] });
        f.Frame(31.5);
        Dsw2EffectSync(f, 35.0, (uint)AID.SkywardLeapP2, 15, 104, f.Center, 104);
        Dsw2EffectSync(f, 35.2, (uint)AID.DragonsRageAOE, 20, 102, f.Center, 102);
        f.Actors.Add(Cll1Fixture.Actor(21, (uint)OID.Helper, new(90f, 0f, 100f)) with { Cast = Dsw2Spell((uint)AID.Conviction1AOE, 36.0, 5.0f, new(90f, 0f, 100f)) });
        f.Frame(37.0);
        f.Change(21, a => a with { Cast = null });
        Dsw2EffectSync(f, 39.0, (uint)AID.Conviction1AOE, 21, 102, new(90f, 0f, 100f), 102);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(40.5);

        // Quaga + Heel + Might
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.AncientQuaga, 41.0, 6.0f) });
        f.Frame(47.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(47.5);
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.HeavenlyHeel, 48.0, 4.0f, target: 100) });
        f.Frame(52.0);
        f.Change(1, a => a with { Cast = null });
        Dsw2EffectSync(f, 53.0, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);
        Dsw2EffectSync(f, 54.0, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);
        Dsw2EffectSync(f, 55.0, (uint)AID.AscalonsMight, 1, 100, f.Center, 100);

        // Sanctity of the Ward
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.SanctityofTheWard, 56.0, 4.0f) });
        f.Frame(60.0);
        f.Change(1, a => a with { Cast = null });
        f.Frame(61.0);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(62.0);
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.DragonsGaze, 63.0, 4.0f) });
        f.Frame(63.2);
        f.Frame(63.5, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        f.Frame(64.0, packet: new MechanicEventIcon((uint)IconID.SacredSever1, 102, 102), native: () => f.Region.Icon(102, (uint)IconID.SacredSever1, 102));
        f.Frame(64.1, packet: new MechanicEventIcon((uint)IconID.SacredSever2, 103, 103), native: () => f.Region.Icon(103, (uint)IconID.SacredSever2, 103));
        f.Change(1, a => a with { Cast = null });
        f.Frame(67.2);
        Dsw2EffectSync(f, 68.0, (uint)AID.DragonsGazeAOE, 20, 100, f.Center, 100);
        for (var i = 0; i < 18; ++i)
            Dsw2EffectSync(f, 68.2 + i * 0.2, (uint)AID.BrightFlare, 20, 100, new(100f, 0f, 100f), 100);

        // SOTW2 circles + donut + voidzones + towers + knockback (no auto anti-KB action)
        f.Actors.Add(Cll1Fixture.Actor(22, (uint)OID.Helper, new(107f, 0f, 107f)) with { Cast = Dsw2Spell((uint)AID.HeavensStakeDonut, 72.0, 4.0f) });
        f.Frame(73.0);
        f.Change(22, a => a with { Cast = null });
        Dsw2EffectSync(f, 76.0, (uint)AID.HiemalStormAOE, 20, 104, f.Center, 104);
        f.Actors.Add(Cll1Fixture.Actor(23, (uint)OID.VoidzoneFire, new(90f, 0f, 90f)));
        f.Actors.Add(Cll1Fixture.Actor(24, (uint)OID.VoidzoneIce, new(110f, 0f, 110f)));
        f.Actors.Add(Cll1Fixture.Actor(25, (uint)OID.Helper, new(100f, 0f, 82f)) with { Cast = Dsw2Spell((uint)AID.Conviction2AOE, 76.5, 4.0f, new(100f, 0f, 82f)) });
        f.Frame(77.0);
        f.Change(25, a => a with { Cast = null });
        Dsw2EffectSync(f, 80.5, (uint)AID.Conviction2AOE, 25, 100, new(100f, 0f, 82f), 100);
        f.Actors.Add(Cll1Fixture.Actor(26, (uint)OID.Helper, EndwalkerUltimateCatalog.DSW1Center) with { Cast = Dsw2Spell((uint)AID.FaithUnmoving, 81.0, 4.0f) });
        f.Frame(82.5);
        f.Change(26, a => a with { Cast = null });
        Dsw2EffectSync(f, 85.0, (uint)AID.FaithUnmoving, 26, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(27, (uint)OID.Helper, new(100f, 0f, 82f)) with { Cast = Dsw2Spell((uint)AID.Conviction3AOE, 85.5, 3.0f, new(100f, 0f, 82f)) });
        f.Frame(86.0);
        f.Change(27, a => a with { Cast = null });
        Dsw2EffectSync(f, 88.5, (uint)AID.Conviction3AOE, 27, 100, new(100f, 0f, 82f), 100);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(89.5);
        Dsw2EffectSync(f, 90.5, (uint)AID.UltimateEndAOE, 20, 100, f.Center, 100);
        f.Change(1, a => a with { Statuses = [new ReplayStatus((uint)SID.Discomposed, 0, 0, START.AddSeconds(120))] });
        f.Frame(92.0);
        f.Change(1, a => a with { Cast = Dsw2Spell((uint)AID.BroadSwingRL, 93.0, 3.0f, rot: 0.5f) });
        f.Frame(94.0);
        f.Change(1, a => a with { Cast = null });
        for (var i = 0; i < 3; ++i)
            Dsw2EffectSync(f, 96.5 + i * 0.9, (uint)AID.BroadSwingAOE, 20, 100, f.Center, 100);

        // Transition to P3 Nidhogg
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.BossP3, EndwalkerUltimateCatalog.DSW1Center) with { HitboxRadius = 8.019f, Targetable = false });
        f.Frame(100.0);
        Check(f.Native.StormbloodUltimatePhase == 1, "DSW2 transitions cleanly to Phase 1 (P3 Nidhogg)");
        f.Change(30, a => a with { Targetable = true });
        f.Frame(102.0);

        // P3 Dive From Grace
        f.Change(30, a => a with { Cast = Dsw2Spell((uint)AID.DiveFromGrace, 103.0, 5.0f) });
        f.Frame(108.0);
        f.Change(30, a => a with { Cast = null });
        f.Frame(108.2);
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Jump1, 0, 0, START.AddSeconds(120)), new ReplayStatus((uint)SID.JumpForward, 0, 0, START.AddSeconds(120))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.Jump2, 0, 0, START.AddSeconds(120)), new ReplayStatus((uint)SID.JumpCenter, 0, 0, START.AddSeconds(120))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.Jump3, 0, 0, START.AddSeconds(120)), new ReplayStatus((uint)SID.JumpBackward, 0, 0, START.AddSeconds(120))] });
        f.Change(30, a => a with { Cast = Dsw2Spell((uint)AID.GnashAndLash, 109.0, 7.6f) });
        f.Frame(116.6);
        f.Change(30, a => a with { Cast = null });
        f.Frame(117.0);
        Dsw2EffectSync(f, 118.0, (uint)AID.GnashingWheel, 30, 100, f.Center, 100);
        for (var i = 0; i < 4; ++i)
            Dsw2EffectSync(f, 119.0 + i * 0.1, (uint)AID.DarkHighJump, 30, 100, f.Center, 100);
        Dsw2EffectSync(f, 119.5, (uint)AID.LashingWheel, 30, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(31, (uint)OID.NidhoggDrake, new(100f, 0f, 86f)) with { Cast = Dsw2Spell((uint)AID.DarkdragonDive, 120.0, 2.5f, new(100f, 0f, 86f)) });
        f.Frame(120.5);
        f.Change(31, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(32, (uint)OID.NidhoggDrake, new(100f, 0f, 86f)) with { Cast = Dsw2Spell((uint)AID.Geirskogul, 121.0, 4.5f, new(100f, 0f, 86f)) });
        f.Frame(122.0);
        f.Change(32, a => a with { Cast = null });
        for (var i = 0; i < 4; ++i)
            Dsw2EffectSync(f, 122.5 + i * 0.1, (uint)AID.DarkdragonDive, 31, 100, new(100f, 0f, 86f), 100);
        Dsw2EffectSync(f, 123.5, (uint)AID.DarkHighJump, 30, 101, f.Center, 101);
        Dsw2EffectSync(f, 124.0, (uint)AID.DarkHighJump, 30, 102, f.Center, 102);
        Dsw2EffectSync(f, 125.0, (uint)AID.GnashingWheel, 30, 100, f.Center, 100);
        Dsw2EffectSync(f, 125.5, (uint)AID.LashingWheel, 30, 100, f.Center, 100);
        f.Frame(126.0);

        // Drachenlance + Counters + SoulTether
        f.Change(30, a => a with { Cast = Dsw2Spell((uint)AID.Drachenlance, 126.5, 2.9f) });
        f.Frame(129.4);
        f.Change(30, a => a with { Cast = null });
        Dsw2EffectSync(f, 130.0, (uint)AID.DrachenlanceAOE, 30, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(33, (uint)OID.NidhoggDrake, new(92f, 0f, 92f)) with { Cast = Dsw2Spell((uint)AID.DarkdragonDive2, 130.5, 2.5f, new(92f, 0f, 92f)) });
        f.Frame(131.5);
        f.Change(33, a => a with { Cast = null });
        f.Change(30, a => a with { Tethers = [new ReplayTether((ushort)TetherID.HolyShieldBash, 100)] });
        f.Frame(134.0);
        Dsw2EffectSync(f, 135.0, (uint)AID.SoulTether, 30, 100, f.Center, 100);

        // Transition to P4 Eyes
        f.Change(30, a => a with { Dead = true, Targetable = false, Hp = 0, Tethers = [] });
        f.Actors.Add(Cll1Fixture.Actor(40, (uint)OID.LeftEye, new(92f, 0f, 100f)) with { HitboxRadius = 4f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(41, (uint)OID.RightEye, new(108f, 0f, 100f)) with { HitboxRadius = 4f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(42, (uint)OID.NidhoggP4, new(100f, 0f, 88f)) with { HitboxRadius = 12f, Targetable = false });
        f.Frame(138.0);
        Check(f.Native.StormbloodUltimatePhase == 2, "DSW2 transitions cleanly to Phase 2 (P4 Eyes)");
        f.Change(40, a => a with { Targetable = true });
        f.Change(41, a => a with { Targetable = true });
        f.Frame(140.0);
        Dsw2EffectSync(f, 141.0, (uint)AID.Resentment, 40, 100, f.Center, 100);
        f.Change(40, a => a with { Cast = Dsw2Spell((uint)AID.Hatebound, 142.0, 3.0f) });
        f.Frame(145.0);
        f.Change(40, a => a with { Cast = null });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Clawbound, 0, 0, START.AddSeconds(165))] });
        f.Change(101, a => a with { Statuses = [new ReplayStatus((uint)SID.Fangbound, 0, 0, START.AddSeconds(165))] });
        f.Actors.Add(Cll1Fixture.Actor(43, (uint)OID.GildedPrice, new(95f, 0f, 100f)) with { HitboxRadius = 1.6f });
        f.Actors.Add(Cll1Fixture.Actor(44, (uint)OID.AzurePrice, new(105f, 0f, 100f)) with { HitboxRadius = 1.6f });
        f.Frame(146.5);
        f.Change(40, a => a with { Cast = Dsw2Spell((uint)AID.MirageDive, 147.0, 3.0f) });
        f.Frame(150.0);
        f.Change(40, a => a with { Cast = null });
        f.Frame(150.5);
        for (var i = 0; i < 8; ++i)
            Dsw2EffectSync(f, 151.0 + i * 0.2, (uint)AID.MirageDiveAOE, 40, 100, f.Center, 100);
    }

    private static void Dsw2LatePhasesTest()
    {
        Initialize();
        using var f = Dsw2Fixture();
        f.Frame(0);
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.BossP3, f.Center) with { Targetable = false });
        f.Frame(0.05);
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Change(30, a => a with { Dead = true, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(40, (uint)OID.LeftEye, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(41, (uint)OID.RightEye, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(42, (uint)OID.NidhoggP4, f.Center) with { Targetable = false });
        f.Frame(0.1);
        f.Change(40, a => a with { Dead = true, Hp = 0 });
        f.Change(41, a => a with { Dead = true, Hp = 0 });
        f.Change(42, a => a with { Dead = true, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(50, (uint)OID.SerCharibert, new(100f, 0f, 92f)) with { HitboxRadius = 4.002f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(51, (uint)OID.SpearOfTheFury, new(100f, 0f, 100f)) with { HitboxRadius = 2.0f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(52, (uint)OID.Haurchefant, new(100f, 0f, 102f)) with { HitboxRadius = 0.5f });
        f.Frame(0.2);
        Check(f.Native.StormbloodUltimatePhase == 3, "DSW2 enters Phase 3 (P4 Intermission)");

        f.Change(50, a => a with { Targetable = true, Cast = Dsw2Spell((uint)AID.PureOfHeart, 1.0, 35.5f) });
        f.Frame(1.5, packet: new MechanicEventPlayActionTimeline(52, 0x11D3), native: () => f.Region.PlayActionTimeline(52, 0x11D3));
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Skyblind, 0, 0, START.AddSeconds(10))] });
        f.Frame(2.5);
        for (var i = 0; i < 8; ++i)
            Dsw2EffectSync(f, 3.0 + i * 0.2, (uint)AID.Brightwing, 50, 100, f.Center, 100);
        f.Change(50, a => a with { Cast = null });
        f.Change(51, a => a with { Targetable = true });
        f.Frame(6.0);

        // Transition to Phase 4 (P5 King Thordan)
        f.Change(51, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(60, (uint)OID.BossP5, f.Center) with { HitboxRadius = 5.001f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(61, (uint)OID.Vedrfolnir, new(100f, 0f, 80f)) with { HitboxRadius = 12f });
        f.Actors.Add(Cll1Fixture.Actor(62, (uint)OID.SerVellguine, new(85f, 0f, 100f)) with { HitboxRadius = 4f });
        f.Actors.Add(Cll1Fixture.Actor(63, (uint)OID.SerGuerrique, new(100f, 0f, 112f)) with { HitboxRadius = 4f });
        f.Actors.Add(Cll1Fixture.Actor(64, (uint)OID.SerGrinnaux, new(110f, 0f, 100f)) with { HitboxRadius = 4f });
        f.Frame(7.0);
        Check(f.Native.StormbloodUltimatePhase == 4 && f.Native.ActiveRules.Any(r => r.Component == "P5Surrender"),
            "DSW2 Phase 4 activates P5Surrender on enter");
        f.Change(60, a => a with { Targetable = true });
        f.Frame(8.0);
        foreach (var aid in new uint[] { (uint)AID.Incarnation, (uint)AID.DragonsEye, (uint)AID.WrathOfTheHeavens })
        {
            f.Change(60, a => a with { Cast = Dsw2Spell(aid, f.NowOffset() + 0.1, 3.0f) });
            f.Frame(f.NowOffset() + 3.2);
            f.Change(60, a => a with { Cast = null });
            f.Frame(f.NowOffset() + 0.2);
        }
        f.Change(60, a => a with { Targetable = false });
        var tP5 = f.NowOffset();
        f.Frame(tP5 + 0.1);
        f.Frame(tP5 + 0.2, packet: new MechanicEventIcon((uint)IconID.SkywardLeapP5, 103, 103), native: () => f.Region.Icon(103, (uint)IconID.SkywardLeapP5, 103));
        f.Change(62, a => a with { Tethers = [new ReplayTether((ushort)TetherID.SpiralPierce, 104)] });
        Dsw2EffectSync(f, tP5 + 0.5, (uint)AID.ChainLightning, 61, 105, f.Center, 105, 106);
        f.Frame(tP5 + 0.8, packet: new MechanicEventPlayActionTimeline(64, 0x1E43), native: () => f.Region.PlayActionTimeline(64, 0x1E43));
        f.Frame(tP5 + 0.9, packet: new MechanicEventIcon((uint)IconID.Cauterize, 107, 107), native: () => f.Region.Icon(107, (uint)IconID.Cauterize, 107));
        Dsw2EffectSync(f, tP5 + 1.2, (uint)AID.SpiralPierce, 62, 104, f.Center, 104);
        f.Actors.Add(Cll1Fixture.Actor(65, (uint)OID.VoidzoneTwister, new(102f, 0f, 102f)));
        f.Frame(tP5 + 1.6);
        f.Change(60, a => a with { Cast = Dsw2Spell((uint)AID.AscalonsMercyRevealed, tP5 + 2.0, 3.3f) });
        f.Frame(tP5 + 5.3);
        f.Change(60, a => a with { Cast = null });
        Dsw2EffectSync(f, tP5 + 6.0, (uint)AID.AscalonsMercyRevealedAOE, 60, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(66, (uint)OID.Darkscale, new(80f, 0f, 100f)) with { Cast = Dsw2Spell((uint)AID.Cauterize1, tP5 + 6.2, 6.0f, new(80f, 0f, 100f)) });
        f.Frame(tP5 + 6.5);
        Dsw2EffectSync(f, tP5 + 6.8, (uint)AID.LiquidHeaven, 61, 100, new(101f, 0f, 101f), 100);
        f.Change(64, a => a with { Cast = Dsw2Spell((uint)AID.EmptyDimension, tP5 + 7.0, 5.0f, new(110f, 0f, 100f)) });
        f.Frame(tP5 + 7.5);
        f.Change(64, a => a with { Cast = null });
        Dsw2EffectSync(f, tP5 + 8.0, (uint)AID.EmptyDimension, 64, 100, new(110f, 0f, 100f), 100);
        f.Change(60, a => a with { Targetable = true, Cast = Dsw2Spell((uint)AID.AncientQuaga, tP5 + 8.5, 6.0f) });
        f.Frame(tP5 + 14.5);
        f.Change(60, a => a with { Cast = null });
        f.Frame(tP5 + 14.8);
        f.Change(60, a => a with { Cast = Dsw2Spell((uint)AID.HeavenlyHeel, tP5 + 15.0, 4.0f, target: 100) });
        f.Frame(tP5 + 19.0);
        f.Change(60, a => a with { Cast = null });
        for (var i = 0; i < 3; ++i) Dsw2EffectSync(f, tP5 + 19.5 + i * 0.5, (uint)AID.AscalonsMight, 60, 100, f.Center, 100);
        f.Actors.RemoveAll(a => a.Id == 65);
        f.Change(60, a => a with { Cast = Dsw2Spell((uint)AID.DeathOfTheHeavens, tP5 + 21.5, 4.0f) });
        f.Frame(tP5 + 25.5);
        f.Change(60, a => a with { Cast = null });
        f.Change(60, a => a with { Targetable = false });
        var tDoth = tP5 + 26.0;
        f.Frame(tDoth);
        f.Frame(tDoth + 0.1, packet: new MechanicEventPlayActionTimeline(63, 0x1E43), native: () => f.Region.PlayActionTimeline(63, 0x1E43));
        f.Frame(tDoth + 0.5, packet: new MechanicEventMapEffect(5, 0x00020001u), native: () => f.Region.MapEffect(5, 0x00020001u));
        Dsw2EffectSync(f, tDoth + 0.8, (uint)AID.Deathstorm, 66, 104, f.Center, 104, 105);
        f.Change(60, a => a with { Cast = Dsw2Spell((uint)AID.LightningStorm, tDoth + 1.0, 5.7f) });
        f.Frame(tDoth + 1.5);
        for (var i = 0; i < 5; ++i) Dsw2EffectSync(f, tDoth + 2.0 + i * 0.2, (uint)AID.HeavyImpactHit1 + (uint)i, 20, 100, new(100f, 0f, 112f), 100);
        Dsw2EffectSync(f, tDoth + 3.2, (uint)AID.TwistingDive, 61, 100, f.Center, 100);
        Dsw2EffectSync(f, tDoth + 3.4, (uint)AID.LightningStormAOE, 20, 100, f.Center, 100);
        f.Change(60, a => a with { Cast = null });
        f.Change(60, a => a with { Cast = Dsw2Spell((uint)AID.DragonsGaze, tDoth + 4.0, 4.0f) });
        f.Frame(tDoth + 4.2, packet: new MechanicEventIcon((uint)IconID.HeavensflameCircle, 100, 100), native: () => f.Region.Icon(100, (uint)IconID.HeavensflameCircle, 100));
        f.Frame(tDoth + 4.3, packet: new MechanicEventIcon((uint)IconID.HeavensflameCircle, 101, 101), native: () => f.Region.Icon(101, (uint)IconID.HeavensflameCircle, 101));
        f.Frame(tDoth + 8.0);
        f.Change(60, a => a with { Cast = null });
        f.Frame(tDoth + 8.2);
        Dsw2EffectSync(f, tDoth + 8.5, (uint)AID.FaithUnmoving, 64, 100, f.Center, 100);
        Dsw2EffectSync(f, tDoth + 9.0, (uint)AID.DragonsGazeAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tDoth + 9.5, (uint)AID.HeavensflameAOE, 20, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(67, (uint)OID.MeteorCircle, new(100f, 0f, 88f)) with { HitboxRadius = 3f });
        f.Frame(tDoth + 10.0);
        f.Change(60, a => a with { Targetable = true });
        f.Frame(tDoth + 10.5);
        Dsw2EffectSync(f, tDoth + 11.0, (uint)AID.Surrender, 60, 100, f.Center, 100);

        // Transition to Phase 5 (P6 Dragons)
        f.Actors.Add(Cll1Fixture.Actor(70, (uint)OID.NidhoggP6, new(88f, 0f, 80f)) with { Hp = 1000000, MaxHp = 1000000, HitboxRadius = 19f, Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(71, (uint)OID.HraesvelgrP6, new(112f, 0f, 80f)) with { Hp = 1000000, MaxHp = 1000000, HitboxRadius = 19f, Targetable = false });
        f.Frame(tDoth + 12.0);
        Check(f.Native.StormbloodUltimatePhase == 5, "DSW2 transitions cleanly to Phase 5 (P6 Dragons)");
        f.Change(60, a => a with { Targetable = false });
        f.Change(70, a => a with { Targetable = true });
        f.Change(71, a => a with { Targetable = true });
        var tP6 = tDoth + 14.0;
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.DreadWyrmsbreathGlow, tP6, 6.3f, target: 100) });
        f.Change(71, a => a with { Cast = Dsw2Spell((uint)AID.GreatWyrmsbreathNormal, tP6, 6.3f, target: 101) });
        f.Change(100, a => a with { Tethers = [new ReplayTether((ushort)TetherID.FlameBreath, 70)] });
        f.Change(102, a => a with { Tethers = [new ReplayTether((ushort)TetherID.IceBreath, 71)] });
        f.Frame(tP6 + 1.0);
        f.Change(70, a => a with { Cast = null });
        f.Change(71, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 6.5, (uint)AID.SwirlingBlizzard, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 6.8, (uint)AID.FlameBreath, 20, 100, f.Center, 100);
        f.Change(100, a => a with { Tethers = [] });
        f.Change(102, a => a with { Tethers = [] });
        Dsw2EffectSync(f, tP6 + 8.0, (uint)AID.MortalVowApply, 70, 104, f.Center, 104);
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.MortalVow, 0xFFA1, 0, START.AddSeconds(tP6 + 40))] });
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.AkhAfahN, tP6 + 9.0, 8.0f) });
        f.Frame(tP6 + 12.0);
        f.Change(70, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 17.0, (uint)AID.AkhAfahNAOE, 70, 102, f.Center, 102);

        // HallowedWingsPlume1
        f.Change(70, a => a with { Targetable = false });
        f.Change(71, a => a with { Cast = Dsw2Spell((uint)AID.HallowedWingsLN, tP6 + 18.0, 7.5f, new(122f, 0f, 100f), rot: -MathF.PI * 0.5f) });
        f.Frame(tP6 + 19.5);
        f.Change(71, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 20.5, (uint)AID.HallowedWingsAOELeft, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 21.5, (uint)AID.MortalVowPass, 20, 100, f.Center, 100);

        // WrothFlames + AkhMorn + Voidzone + HotWingTail + SpreadingEntangled
        f.Change(70, a => a with { Targetable = true, Cast = Dsw2Spell((uint)AID.WrothFlames, tP6 + 22.0, 2.5f) });
        f.Frame(tP6 + 24.5);
        f.Change(70, a => a with { Cast = null });
        f.Change(71, a => a with { Targetable = false });
        f.Frame(tP6 + 25.0);
        f.Change(71, a => a with { Targetable = true });
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.AkhMornFirst, tP6 + 26.0, 8.0f, target: 102) });
        f.Frame(tP6 + 26.5);
        f.Change(70, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 27.0, (uint)AID.CauterizeH, 71, 100, f.Center, 100);
        f.Actors.Add(Cll1Fixture.Actor(72, (uint)OID.VoidzoneAhkMorn, new(100f, 0f, 92f)));
        Dsw2EffectSync(f, tP6 + 27.5, (uint)AID.AkhMornFirst, 70, 102, f.Center, 102);
        Dsw2EffectSync(f, tP6 + 28.0, (uint)AID.AkhMornRest, 70, 102, f.Center, 102);
        Dsw2EffectSync(f, tP6 + 28.5, (uint)AID.AkhMornRest, 70, 102, f.Center, 102);
        Dsw2EffectSync(f, tP6 + 29.0, (uint)AID.FlameBlast, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 29.5, (uint)AID.AkhMornRest, 70, 102, f.Center, 102);
        for (var i = 0; i < 3; ++i) Dsw2EffectSync(f, tP6 + 30.0 + i * 0.2, (uint)AID.FlameBlast, 20, 100, f.Center, 100);
        f.Change(104, a => a with { Statuses = [new ReplayStatus((uint)SID.SpreadingFlames, 0, 0, START.AddSeconds(tP6 + 40))] });
        f.Change(102, a => a with { Statuses = [new ReplayStatus((uint)SID.EntangledFlames, 0, 0, START.AddSeconds(tP6 + 40))] });
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.HotWing, tP6 + 31.0, 5.5f) });
        for (var i = 0; i < 3; ++i) Dsw2EffectSync(f, tP6 + 32.0 + i * 0.2, (uint)AID.FlameBlast, 20, 100, f.Center, 100);
        f.Change(70, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 33.5, (uint)AID.HotWingAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 34.0, (uint)AID.SpreadingFlames, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 34.2, (uint)AID.EntangledFlames, 20, 102, f.Center, 102);
        Dsw2EffectSync(f, tP6 + 35.0, (uint)AID.MortalVowPass, 20, 100, f.Center, 100);

        // Second AkhAfah + HallowedWingsPlume2 + Wyrmsbreath2 + Touchdown(Pyretic StayMove!)
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.AkhAfahN, tP6 + 36.0, 8.0f) });
        f.Frame(tP6 + 37.0);
        f.Change(70, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 38.0, (uint)AID.AkhAfahNAOE, 70, 102, f.Center, 102);
        f.Change(71, a => a with { Cast = Dsw2Spell((uint)AID.HallowedWingsRF, tP6 + 39.0, 7.5f, new(122f, 0f, 100f), rot: -MathF.PI * 0.5f) });
        f.Frame(tP6 + 40.0);
        f.Change(71, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 41.0, (uint)AID.HotTailAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 42.0, (uint)AID.MortalVowPass, 20, 100, f.Center, 100);
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.DreadWyrmsbreathNormal, tP6 + 43.0, 6.3f, target: 100) });
        f.Frame(tP6 + 44.0);
        f.Change(70, a => a with { Cast = null });
        Dsw2EffectSync(f, tP6 + 45.0, (uint)AID.SwirlingBlizzard, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 45.5, (uint)AID.FlameBreath, 20, 100, f.Center, 100);
        f.Change(70, a => a with { Targetable = false });
        f.Frame(tP6 + 46.5);
        f.Change(70, a => a with { Targetable = true, Cast = Dsw2Spell((uint)AID.CauterizeN, tP6 + 47.0, 5.0f, new(88f, 0f, 80f)) });
        f.Change(100, a => a with { Statuses = [new ReplayStatus((uint)SID.Boiling, 0, 0, START.AddSeconds(tP6 + 52))] });
        f.Frame(tP6 + 48.0);
        f.Change(70, a => a with { Cast = null });
        f.Frame(tP6 + 49.0);
        Dsw2EffectSync(f, tP6 + 50.0, (uint)AID.TouchdownAOE, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP6 + 50.1, (uint)AID.TouchdownAOE, 20, 100, f.Center, 100);
        f.Change(70, a => a with { Cast = Dsw2Spell((uint)AID.RevengeOfTheHordeP6, tP6 + 51.0, 25.0f) });
        f.Frame(tP6 + 51.5);
        Dsw2EffectSync(f, tP6 + 52.0, (uint)AID.MortalVowPass, 20, 100, f.Center, 100);
        f.Change(70, a => a with { Cast = null });

        // Director 0x80000016 transitions Phase 5 -> Phase 6 (P7 DKT)
        f.Frame(tP6 + 53.0, packet: new MechanicEventDirectorUpdate(0, 0x80000016u, 0x01u, 0x46u, 0, 0),
            native: () => f.Region.Director(0x80000016u, 0x01u, 0x46u));
        f.Actors.Add(Cll1Fixture.Actor(80, (uint)OID.DragonKingThordan, f.Center) with { HitboxRadius = 8f, Targetable = false });
        f.Frame(tP6 + 53.5);
        Check(f.Native.StormbloodUltimatePhase == 6, "DSW2 Director 0x80000016 transitions to Phase 6 (P7 DKT)");

        var tP7 = tP6 + 54.0;
        Dsw2EffectSync(f, tP7 + 0.5, (uint)AID.Resentment, 80, 100, f.Center, 100);
        Dsw2EffectSync(f, tP7 + 1.0, (uint)AID.ShockwaveP7, 20, 100, f.Center, 100);
        Dsw2EffectSync(f, tP7 + 1.5, (uint)AID.AlternativeEnd, 20, 100, f.Center, 100);
        f.Change(80, a => a with { Targetable = true });
        f.Frame(tP7 + 2.0);
        f.Change(80, a => a with { Cast = Dsw2Spell((uint)AID.ExaflaresEdge, tP7 + 2.5, 6.0f) });
        f.Change(80, a => a with { Statuses = [new ReplayStatus((uint)SID.GenericMechanic, 0x12B, 80, START.AddSeconds(tP7 + 12))] });
        f.Frame(tP7 + 3.0);
        f.Change(80, a => a with { Cast = null });
        f.Actors.Add(Cll1Fixture.Actor(81, (uint)OID.Helper, new(100f, 0f, 100f)) with { Rotation = 0f, Cast = Dsw2Spell((uint)AID.ExaflaresEdgeFirst, tP7 + 3.2, 6.9f, new(100f, 0f, 100f), rot: 0f) });
        f.Actors.Add(Cll1Fixture.Actor(82, (uint)OID.Helper, new(114f, 0f, 100f)) with { Rotation = 1.57f, Cast = Dsw2Spell((uint)AID.ExaflaresEdgeFirst, tP7 + 3.2, 6.9f, new(114f, 0f, 100f), rot: 1.57f) });
        f.Actors.Add(Cll1Fixture.Actor(83, (uint)OID.Helper, new(86f, 0f, 100f)) with { Rotation = -1.57f, Cast = Dsw2Spell((uint)AID.ExaflaresEdgeFirst, tP7 + 3.2, 6.9f, new(86f, 0f, 100f), rot: -1.57f) });
        f.Frame(tP7 + 4.0);
        f.Change(81, a => a with { Cast = null });
        f.Change(82, a => a with { Cast = null });
        f.Change(83, a => a with { Cast = null });
        Dsw2EffectSync(f, tP7 + 4.5, (uint)AID.ExaflaresEdgeFirst, 81, 100, new(100f, 0f, 100f), 100);
        Dsw2EffectSync(f, tP7 + 4.8, (uint)AID.IceOfAscalon, 20, 100, f.Center, 100);

        // DragonKingThordan death completes DSW2
        f.Change(80, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(tP7 + 6.0);
        Check(!f.Native.Active && f.Native.Completed, "DSW2 completes cleanly when DragonKingThordan is killed");
    }

    private static void Dsw2ColdResetAndRewindTest()
    {
        Initialize();
        using var f = Dsw2Fixture(combat: false);
        f.Change(1, a => a with { InCombat = true, Cast = Dsw2Spell((uint)AID.AscalonsMercyConcealed, 0.0, 3.0f) });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0,
            "DSW2 cold activation enters P2 Thordan cleanly");

        // P4 Intermission rewind failure: BossP2 (0x313Cu) dies then despawns prior to P4 Intermission, then reappears while in Phase 3 -> IsResetOrRewindFailed completes cleanly
        f.Change(1, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(30, (uint)OID.BossP3, f.Center) with { Targetable = false });
        f.Frame(1.2);
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Change(30, a => a with { Dead = true, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(40, (uint)OID.LeftEye, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(41, (uint)OID.RightEye, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(42, (uint)OID.NidhoggP4, f.Center) with { Targetable = false });
        f.Frame(1.4);
        f.Change(40, a => a with { Dead = true, Hp = 0 });
        f.Change(41, a => a with { Dead = true, Hp = 0 });
        f.Change(42, a => a with { Dead = true, Hp = 0 });
        f.Frame(2.0);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 3,
            "DSW2 advances to Phase 3 (P4 Intermission) prior to rewind failure");
        f.Actors.Add(Cll1Fixture.Actor(90, (uint)OID.BossP2, new(100f, 0f, 92f)) with { HitboxRadius = 5.001f });
        f.Frame(2.5);
        Check(!f.Native.Active && f.Native.Completed,
            "DSW2 completes on IsResetOrRewindFailed when BossP2 reappears in Phase 3");

        // Director 0x40000005u wipe reset & re-pull
        f.Frame(3.0, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u, 0));
        Check(!f.Native.Active && !f.Native.Completed, "DSW2 Director 0x40000005u resets encounter");
        f.Frame(3.2, compare: false, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u, 0));
        f.Actors.RemoveAll(a => a.Id is 1 or 30 or 40 or 41 or 42 or 90);
        f.Actors.Add(Cll1Fixture.Actor(91, (uint)OID.BossP2, new(100f, 0f, 92f)) with { InCombat = true, Targetable = true, HitboxRadius = 5.001f });
        f.Frame(3.5);
        f.Frame(3.6);
        Check(f.Native.Active && f.Native.StormbloodUltimatePhase == 0 && !f.Native.Completed,
            "DSW2 re-pulls cleanly after Director reset");
    }

    private static double NowOffset(this CastrumFixture f) => (f.Native.Now - START).TotalSeconds;
}
