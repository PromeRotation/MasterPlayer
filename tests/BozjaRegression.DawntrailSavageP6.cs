using System.Numerics;
using BossMod;
using BossMod.Dawntrail.Savage.M12SLindwurm;
using BossMod.Dawntrail.Savage.M12S2Lindwurm;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailSavageP6(Action<string, Action> run)
    {
        run("DawntrailSavageP6 Lumina CFC BNpcName Action ExtraCastTime and M12S Arena Bounds parity", DawntrailSavageP6Client);
        run("DawntrailSavageP6 M12SLindwurm MortalSlayer Acts1-3 CurtainCall Slaughtershed parity", M12SLindwurmFullTest);
        run("DawntrailSavageP6 M12S2TheLindwurm Rep1 DoubleSobat Rep2 BloodMana IdyllicDream Hell parity", M12S2TheLindwurmFullTest);
    }

    private static void DawntrailSavageP6Client()
    {
        Initialize();

        var cfc1075 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1075);
        Check(cfc1075.HasValue && cfc1075.Value.TerritoryType.RowId == 1327,
            $"Lumina CFC 1075 -> T{cfc1075?.TerritoryType.RowId} (expected 1327 M12S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14378) is { } n12p1 && !string.IsNullOrEmpty(n12p1.Singular.ToString()),
            $"Lumina BNpcName 14378 M12SLindwurm ({Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14378)?.Singular})");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14379) is { } n12p2 && !string.IsNullOrEmpty(n12p2.Singular.ToString()),
            $"Lumina BNpcName 14379 M12S2TheLindwurm ({Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(14379)?.Singular})");

        var extraMismatches = new List<string>();
        foreach (var aid in Enum.GetValues<BossMod.Dawntrail.Savage.M12SLindwurm.AID>().Select(a => (uint)a)
            .Concat(DawntrailSavageCatalog.M12SLindwurm.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"M12S1 Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailSavageCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
            {
                Console.WriteLine($"EXTRA M12S1 [{aid}] = {extra}");
                extraMismatches.Add($"M12S1:{aid}={extra}");
            }
        }
        foreach (var aid in Enum.GetValues<BossMod.Dawntrail.Savage.M12S2Lindwurm.AID>().Select(a => (uint)a)
            .Concat(DawntrailSavageCatalog.M12S2TheLindwurm.Rules.SelectMany(r => r.Actions))
            .Where(a => a != 0).Distinct())
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue, $"M12S2 Lumina Action {aid} exists");
            var extra = row!.Value.ExtraCastTime100ms;
            if (MathF.Abs(DawntrailSavageCatalog.ExtraCastTime(aid) * 10f - extra) >= 0.01f)
            {
                Console.WriteLine($"EXTRA M12S2 [{aid}] = {extra}");
                extraMismatches.Add($"M12S2:{aid}={extra}");
            }
        }
        Check(extraMismatches.Count == 0, $"ExtraCastTime mismatches: {string.Join(", ", extraMismatches)}");

        // M12SP1 arena bounds parity
        using (var f1 = DtSavFixture(DawntrailSavageCatalog.M12SLindwurm))
        {
            f1.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.2f)
                for (var z = 82f; z <= 118f; z += 2.2f)
                    Check(f1.Source!.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M12S1 Default InBounds mismatch at ({x:F1},{z:F1})");

            // CruelCoil custom donut-cut bounds (directions 0..3) via live events on both engines
            for (var d = 0; d < 4; ++d)
            {
                var st = (uint)(0x00100001u + d * 0x00010000u);
                f1.Frame(60.0 + d * 2.0, packet: new MechanicEventEObjAnimation(1, (ushort)(st >> 16), (ushort)(st & 0xFFFF)),
                    native: () => f1.Region.EAnim(1, st), compare: false);
                f1.Frame(60.5 + d * 2.0, packet: new MechanicEventMapEffect(11, 0x00020001u),
                    native: () => f1.Region.MapEffect(11, 0x00020001u), compare: false);
                for (var x = 80f; x <= 120f; x += 2.5f)
                    for (var z = 85f; z <= 115f; z += 2.5f)
                        Check(f1.Source.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                            $"M12S1 CruelCoil[{d}] InBounds mismatch at ({x:F1},{z:F1})");
                f1.Frame(61.0 + d * 2.0, packet: new MechanicEventMapEffect(11, 0x00080004u),
                    native: () => f1.Region.MapEffect(11, 0x00080004u), compare: false);
            }

            // GrotesquerieAct3 split-wall bounds (cardinal vs intercardinal, disconnected vs partial)
            var cardinal = new Rectangle[]
            {
                new(new(85f, 90f), 5f, 5f), new(new(85f, 110f), 5f, 5f),
                new(new(115f, 90f), 5f, 5f), new(new(115f, 110f), 5f, 5f),
                new(new(100f, 100f), 20f, 5f), new(new(100f, 100f), 5f, 15f),
            };
            var intercard = new Rectangle[]
            {
                new(new(100f, 88.5f), 20f, 3.5f), new(new(100f, 111.5f), 20f, 3.5f),
                new(new(100f, 100f), 10f, 5f),
            };
            var rects = cardinal;
            var poly3 = MasterPlayer.Mechanics.Bozja.LindwurmNormalArena.BuildRects(
                rects.Select(r => (r.Center.ToVec3(), r.HalfWidth, r.HalfHeight)).ToArray());
            f1.Native.M04SSetArena(poly3.Shape, new(100f, 0f, 100f), 20f);
            f1.Source.Arena.Bounds = new ArenaBoundsCustom(rects);
            for (var x = 79f; x <= 121f; x += 2.1f)
                for (var z = 84f; z <= 116f; z += 2.1f)
                    Check(f1.Source.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M12S1 Act3 Cardinal InBounds mismatch at ({x:F1},{z:F1})");

            rects = intercard;
            poly3 = MasterPlayer.Mechanics.Bozja.LindwurmNormalArena.BuildRects(
                rects.Select(r => (r.Center.ToVec3(), r.HalfWidth, r.HalfHeight)).ToArray());
            f1.Native.M04SSetArena(poly3.Shape, new(100f, 0f, 100f), 20f);
            f1.Source.Arena.Bounds = new ArenaBoundsCustom(rects);
            for (var x = 79f; x <= 121f; x += 2.1f)
                for (var z = 84f; z <= 116f; z += 2.1f)
                    Check(f1.Source.Arena.InBounds(new(x, z)) == f1.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M12S1 Act3 Intercard InBounds mismatch at ({x:F1},{z:F1})");
        }

        // M12SP2 arena bounds parity
        using (var f2 = DtSavFixture(DawntrailSavageCatalog.M12S2TheLindwurm))
        {
            f2.Frame(0);
            for (var x = 78f; x <= 122f; x += 2.2f)
                for (var z = 78f; z <= 122f; z += 2.2f)
                    Check(f2.Source!.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M12S2 Default InBounds mismatch at ({x:F1},{z:F1})");

            var splitPolys = new Polygon[] { new(new(86f, 100f), 10f, 60), new(new(114f, 100f), 10f, 60) };
            f2.Source!.Arena.Bounds = new ArenaBoundsCustom(splitPolys);
            f2.Native.M04SSetArena(DawntrailSavageCatalog.M12SP2SplitArena, DawntrailSavageCatalog.Center, DawntrailSavageCatalog.M12SP2SplitRadius);
            for (var x = 75f; x <= 125f; x += 2.2f)
                for (var z = 88f; z <= 112f; z += 2.2f)
                    Check(f2.Source.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"M12S2 Split InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void M12SLindwurmFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M12SLindwurm);
        f.Change(100, a => a with { Position = new Vector3(95f, 0f, 100f), ClassJob = 19u }); // Tank viewer
        f.Change(101, a => a with { Position = new Vector3(105f, 0f, 100f), ClassJob = 24u }); // Healer
        f.Change(102, a => a with { Position = new Vector3(92f, 0f, 94f), ClassJob = 31u }); // DPS
        f.Change(103, a => a with { Position = new Vector3(108f, 0f, 94f), ClassJob = 21u }); // OT
        f.Change(104, a => a with { Position = new Vector3(92f, 0f, 106f), ClassJob = 28u }); // H2
        f.Change(105, a => a with { Position = new Vector3(108f, 0f, 106f), ClassJob = 22u }); // M1
        f.Change(106, a => a with { Position = new Vector3(96f, 0f, 110f), ClassJob = 34u }); // M2
        f.Change(107, a => a with { Position = new Vector3(104f, 0f, 110f), ClassJob = 38u }); // R1
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper

        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M12S1 active");

        void Eff(double at, uint aid, ulong caster, ulong target = 100, Vector3? point = null, params ulong[] targets)
            => f.EffectAt(at, aid, caster, target, point ?? f.Center, targets.Length == 0 ? [target] : targets);
        void Status(double at, ulong actorId, uint sid, bool gain, ushort extra = 0, double dur = 20.0)
        {
            var s = new ReplayStatus(sid, extra, 1, START.AddSeconds(at + dur));
            f.Change(actorId, a => gain
                ? a with { Statuses = [.. a.Statuses, s] }
                : a with { Statuses = [.. a.Statuses.Where(x => x.Id != sid)] });
            f.Frame(at);
        }
        void Icon(double at, ulong actorId, uint icon)
            => f.Frame(at, packet: new MechanicEventIcon(icon, actorId, actorId),
                native: () => f.Region.Icon(actorId, icon, actorId));
        void EAnim(double at, ulong src, uint state)
            => f.Frame(at, packet: new MechanicEventEObjAnimation(src, (ushort)(state >> 16), (ushort)(state & 0xFFFF)),
                native: () => f.Region.EAnim(src, state));
        void Map(double at, byte idx, uint st)
            => f.Frame(at, packet: new MechanicEventMapEffect(idx, st), native: () => f.Region.MapEffect(idx, st));

        // Phase 1 opener: TheFixer + MortalSlayer
        FbStart(f, 5.0, 1, 46295u, 5.0);
        f.Frame(6.0, compare: true);
        FbFinish(f, 10.0, 1, 46295u);

        // MortalSlayer orbs
        FbStart(f, 15.0, 1, 46229u, 5.0);
        f.Actors.Add(Cll1Fixture.Actor(210, 0x4A29u, new(90f, 0f, 88f))); // green left
        f.Actors.Add(Cll1Fixture.Actor(211, 0x4A2Au, new(110f, 0f, 88f))); // purple right
        f.Frame(16.0, compare: true);
        Eff(20.1, 46233u, 210, 102);
        Eff(20.2, 46234u, 211, 100);
        f.Frame(20.5, compare: true);
        FbFinish(f, 22.0, 1, 46229u);

        // GrotesquerieAct1 (Burst/Shared/Directed + Burst EAnim + RavenousReach1 + DramaticLysis0 + FourthWallFusion0)
        Status(25.0, 100, 4759u, true, dur: 12.0);
        Status(25.0, 101, 4760u, true, dur: 12.0);
        Status(25.0, 100, 3558u, true, extra: 1032, dur: 12.0);
        f.Actors.Add(Cll1Fixture.Actor(220, 0x1EBF1Au, new(90f, 0f, 100f)));
        EAnim(26.0, 220, 0x00100020u);
        FbStart(f, 26.5, 201, 46237u, 5.0);
        f.Frame(28.0, compare: true);
        Eff(31.5, 46239u, 201, 100, new Vector3(90f, 0f, 100f));
        FbFinish(f, 32.0, 201, 46237u);
        Eff(33.0, 46250u, 201, 100);
        Eff(33.1, 46254u, 201, 101);
        Eff(33.2, 46249u, 201, 100);
        Status(33.3, 100, 4759u, false);
        Status(33.3, 101, 4760u, false);
        Status(33.3, 100, 3558u, false);
        f.Frame(34.0, compare: true);

        // VisceralBurst / FourthWallFusion2 icons
        Icon(36.0, 100, 344u);
        Icon(36.1, 101, 161u);
        f.Frame(37.0, compare: true);
        Eff(41.0, 46294u, 201, 100);
        Eff(41.1, 47545u, 201, 101);
        f.Frame(42.0, compare: true);

        // GrotesquerieAct2 + CruelCoil + Constrictor
        f.Actors.Add(Cll1Fixture.Actor(230, 0x4A26u, new(92f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(231, 0x4A26u, new(108f, 0f, 92f)));
        Status(45.0, 100, 4752u, true, dur: 15.0);
        Status(45.0, 100, 3004u, true, dur: 15.0);
        EAnim(46.0, 1, 0x00100001u);
        Map(46.5, 11, 0x00020001u); // CruelCoil activate
        FbStart(f, 47.0, 201, 46274u, 5.0);
        f.Frame(48.0, compare: true);
        Eff(52.0, 46274u, 201, 100);
        Eff(53.0, 46268u, 201, 100);
        Eff(53.5, 46272u, 201, 100);
        f.Frame(54.0, compare: true);

        // GrotesquerieAct3 (GrandEntrance1 CardinalSafe)
        FbStart(f, 58.0, 201, 46241u, 3.0);
        Status(58.5, 100, 3558u, true, extra: 1078, dur: 15.0);
        Status(58.5, 100, 4764u, true, dur: 10.0);
        f.Frame(59.0, compare: true);
        FbFinish(f, 61.0, 201, 46241u);
        FbStart(f, 65.0, 201, 46244u, 4.0);
        f.Frame(66.0, compare: true);
        FbFinish(f, 69.0, 201, 46244u);

        // CurtainCall + Slaughtershed transition
        Status(72.0, 100, 4761u, true, dur: 8.0);
        Status(72.0, 101, 4763u, true, dur: 8.0);
        Status(72.0, 100, 4752u, true, dur: 10.0);
        Status(72.0, 100, 4753u, true, dur: 6.0);
        f.Frame(73.0, compare: true);
        Status(74.0, 100, 4761u, false);
        Status(74.0, 100, 4753u, false);
        Eff(75.0, 46293u, 201, 100);

        // Opening phase remaining mechanics (before Splattershed2 transitions to state 0x10000)
        FbStart(f, 77.0, 1, 46395u, 4.0);
        FbStart(f, 77.2, 201, 46304u, 4.0, target: 100);
        FbStart(f, 77.2, 201, 46374u, 4.0, target: 101);
        f.Frame(78.0, compare: true);
        FbFinish(f, 81.0, 1, 46395u);
        FbFinish(f, 81.1, 201, 46304u, target: 100);
        FbFinish(f, 81.2, 201, 46374u, target: 101);

        FbStart(f, 82.0, 201, 47559u, 3.0);
        f.Frame(83.0, compare: true);
        FbFinish(f, 85.0, 201, 47559u);
        Eff(85.1, 47559u, 201);

        // Splattershed2 (47558u) during Opening, then Slaughtershed2 (46278u) after 300s to transition to state 0x10000
        FbStart(f, 86.0, 1, 47558u, 5.0);
        f.Frame(87.0, compare: true);
        FbFinish(f, 91.0, 1, 47558u);

        FbStart(f, 340.0, 1, 46278u, 2.7);
        f.Frame(341.0, compare: true);
        FbFinish(f, 342.7, 1, 46278u);

        Eff(345.0, 46283u, 1); // Serpentine West->East
        f.Frame(346.0, compare: true);
        Eff(348.0, 47548u, 201);
        Eff(350.0, 47548u, 201);

        Eff(352.0, 46284u, 1); // Raptor West->East
        f.Frame(362.0, compare: true);
        Eff(367.1, 47559u, 201);
    }

    private static void M12S2TheLindwurmFullTest()
    {
        using var f = DtSavFixture(DawntrailSavageCatalog.M12S2TheLindwurm);
        var slots = new (ulong Id, Vector3 Pos, byte Job)[]
        {
            (100, new(98f, 0f, 92f), 19),
            (101, new(102f, 0f, 92f), 21),
            (102, new(94f, 0f, 98f), 24),
            (103, new(106f, 0f, 98f), 28),
            (104, new(94f, 0f, 102f), 31),
            (105, new(106f, 0f, 102f), 34),
            (106, new(98f, 0f, 108f), 38),
            (107, new(102f, 0f, 108f), 26),
        };
        foreach (var (id, pos, job) in slots)
            f.Change(id, a => a with { Position = pos, ClassJob = job });
        f.Actors.Add(Cll1Fixture.Actor(201, 0x233Cu, f.Center)); // Helper

        f.Frame(0);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "M12S2 active");

        var t = 0.0;
        void AdvanceTo(double at, bool compare = false) { t = at; f.Frame(t, compare: compare); }
        void Eff(uint aid, ulong caster, ulong target = 100, Vector3? point = null, float? rot = null, params ulong[] targets)
        {
            var tgt = targets.Length == 0 ? [target] : targets;
            if (rot is { } rv)
            {
                var pt = point ?? f.Center;
                var rInt = (ushort)Math.Clamp((int)MathF.Round((rv + MathF.PI) * (65535f / MathF.Tau)), 0, 65535);
                var atTime = t += 0.1;
                f.Frame(atTime,
                    packet: new MechanicEventActionEffect(caster, 1, aid, target, 0f, pt, 0u, 0u, rInt,
                        tgt.Select(id => new MechanicActionEffectTarget(id, new ulong[8])).ToArray()),
                    native: () => f.Region.Effect(caster, aid, target, pt, 0u, rInt, tgt.Length, tgt));
            }
            else
            {
                f.EffectAt(t += 0.1, aid, caster, target, point ?? f.Center, tgt);
            }
        }
        void Status(ulong actorId, uint sid, bool gain, double dur = 20.0)
        {
            var s = new ReplayStatus(sid, 0, 1, START.AddSeconds(t + dur));
            f.Change(actorId, a => gain
                ? a with { Statuses = [.. a.Statuses, s] }
                : a with { Statuses = [.. a.Statuses.Where(x => x.Id != sid)] });
            f.Frame(t += 0.05);
        }
        void Icon(ulong actorId, uint icon)
            => f.Frame(t += 0.1, packet: new MechanicEventIcon(icon, actorId, actorId),
                native: () => f.Region.Icon(actorId, icon, actorId));
        void Timeline(ulong actorId, ushort tid)
            => f.Frame(t += 0.05, packet: new MechanicEventPlayActionTimeline(actorId, tid),
                native: () => f.Region.PlayActionTimeline(actorId, tid));
        void TimelineSync(ulong actorId, params (ulong Child, ushort Id)[] events)
        {
            var list = events.ToList();
            t += 0.05;
            f.Frame(t, compare: false, native: () => f.Region.PlayActionTimelineSync(actorId, list));
            f.Session.World.Execute(new ActorState.OpPlayActionTimelineSync(actorId, list));
            f.Frame(t + 0.01, compare: true);
        }
        void Tether(ulong src, ulong dst, uint tid)
            => f.Frame(t += 0.05, packet: new MechanicEventTether(src, tid, dst),
                native: () => f.Region.Tether(src, tid, dst));
        void EAnim(ulong src, uint state)
            => f.Frame(t += 0.05, packet: new MechanicEventEObjAnimation(src, (ushort)(state >> 16), (ushort)(state & 0xFFFF)),
                native: () => f.Region.EAnim(src, state));
        void Map(byte idx, uint st)
            => f.Frame(t += 0.05, packet: new MechanicEventMapEffect(idx, st), native: () => f.Region.MapEffect(idx, st));

        // 1. Replication1
        AdvanceTo(10.2);
        FbStart(f, t, 1, 46376u, 5.0);
        f.Frame(t + 1.0, compare: true);
        FbFinish(f, t += 5.0, 1, 46376u);

        AdvanceTo(24.7);
        FbStart(f, t, 1, 46296u, 3.0);
        FbFinish(f, t += 3.0, 1, 46296u);

        // First wave clones
        f.Actors.Add(Cll1Fixture.Actor(300, 0x4B04u, new(90f, 0f, 100f))); // Fire stack clone
        f.Actors.Add(Cll1Fixture.Actor(301, 0x4B04u, new(110f, 0f, 92f))); // Dark spread clone 1
        f.Actors.Add(Cll1Fixture.Actor(302, 0x4B04u, new(110f, 0f, 108f))); // Dark spread clone 2
        f.Actors.Add(Cll1Fixture.Actor(303, 0x4B04u, new(100f, 0f, 88f))); // WingedScourge clone
        f.Actors.Add(Cll1Fixture.Actor(310, 0x4B04u, new(95f, 0f, 105f))); // Child clone after split
        f.Actors.Add(Cll1Fixture.Actor(313, 0x4B04u, new(105f, 0f, 88f))); // Child WS clone

        FbStart(f, t += 0.2, 300, 46301u, 3.0); // TopTierSlam
        FbStart(f, t, 301, 46303u, 3.0); // MightyMagic
        FbStart(f, t, 302, 46303u, 3.0);
        FbStart(f, t, 303, 46298u, 3.0); // WingedScourge vertical
        FbStart(f, t, 1, 46375u, 22.0); // SnakingKick (Risky = false initially)
        f.Frame(t += 1.0, compare: true);
        Status(100, 3323u, gain: true);
        Status(101, 2937u, gain: true);

        // Clone split transfer via PlayActionTimelineSync 0x11D3
        TimelineSync(300, (310, 0x11D3));
        TimelineSync(303, (313, 0x11D3));

        // First baits resolve
        Eff(46302u, 300, 100, new(98f, 0f, 92f));
        FbStart(f, t += 0.2, 201, 46300u, 4.0);
        f.Frame(t + 0.5, compare: true);
        FbFinish(f, t += 4.0, 201, 46300u);
        for (var i = 0; i < 4; ++i) Eff(46300u, 201);
        Eff(46304u, 201, 101);
        Eff(46304u, 201, 102);

        // SnakingKick becomes risky & resolves
        FbFinish(f, t += 4.6, 1, 46375u);
        Eff(46375u, 1);

        // Clones Dash -> WingedScourgeSecond + SecondBait
        Eff(46297u, 310, point: new(92f, 0f, 95f));
        Eff(46297u, 313, point: new(100f, 0f, 112f));
        f.Frame(t += 0.5, compare: true);

        // Wave 2 casts (4x 46300u so WingedScourgeCasts > 4 exits cleanly)
        FbStart(f, t += 2.0, 201, 46300u, 4.0);
        f.Frame(t + 0.5, compare: true);
        FbFinish(f, t += 4.0, 201, 46300u);
        for (var i = 0; i < 4; ++i) Eff(46300u, 201);
        Eff(46302u, 310, 101);
        Eff(46304u, 201, 103);
        Eff(46304u, 201, 104);

        void RunDoubleSobat(double delay)
        {
            FbStart(f, t += delay, 1, 46368u, 5.6);
            Icon(100, 598u);
            f.Frame(t += 1.0, compare: true);
            FbFinish(f, t += 4.6, 1, 46368u);
            Eff(46369u, 1);
            FbStart(f, t += 0.2, 201, 46373u, 4.4);
            f.Frame(t += 1.0, compare: true);
            FbFinish(f, t += 3.4, 201, 46373u);
            Eff(46373u, 201);
            f.Frame(t += 0.5, compare: true);
            Eff(46374u, 201, 100);
        }

        // 2. DoubleSobat 1
        RunDoubleSobat(2.4);

        // 3. Replication2 (0x10000)
        FbStart(f, t += 11.2, 1, 46305u, 3.0);
        FbFinish(f, t += 3.0, 1, 46305u);
        Check(f.Source!.StateMachine.ActiveState!.ID >= 0x10000u, $"Entered Replication2 state=0x{f.Source.StateMachine.ActiveState.ID:X}");
        // 8 player clones (0x4B0A) -> StagingPlayersAssigned
        for (var i = 0; i < 8; ++i)
        {
            var ang = (180f - i * 45f) * (MathF.PI / 180f);
            var (s, c) = MathF.SinCos(ang);
            var pid = (ulong)(400 + i);
            f.Actors.Add(Cll1Fixture.Actor(pid, 0x4B0Au, new(100f + 12f * s, 0f, 100f + 12f * c)));
            Timeline(pid, 0x11D2);
        }
        for (var i = 0; i < 8; ++i) Tether((ulong)(400 + i), (ulong)(100 + i), 373u);
        f.Frame(t += 0.5, compare: true);

        // 0x10010 Replication -> 6 wurm clones (0x4B04) + boss shape tether (374u) -> then 373u lock tethers
        FbStart(f, t += 3.3, 1, 46296u, 3.0);
        FbFinish(f, t += 3.0, 1, 46296u);
        var wurmShapes = new[] { 367u, 369u, 368u, 368u, 369u, 367u }; // Cone1, Stack1, Defam1, Defam2, Stack2, Cone2
        var wurmClock = new[] { 1, 2, 3, 5, 6, 7 };
        for (var i = 0; i < 6; ++i)
        {
            var ang = (180f - wurmClock[i] * 45f) * (MathF.PI / 180f);
            var (s, c) = MathF.SinCos(ang);
            var wid = (ulong)(420 + i);
            f.Actors.Add(Cll1Fixture.Actor(wid, 0x4B04u, new(100f + 16f * s, 0f, 100f + 16f * c)));
            Timeline(wid, 0x1E46);
            Tether(wid, (ulong)(100 + wurmClock[i]), wurmShapes[i]);
        }
        Tether(1, 100, 374u); // Boss tether -> Boss role
        for (var i = 0; i < 6; ++i) Tether((ulong)(420 + i), (ulong)(100 + wurmClock[i]), 373u);
        Tether(1, 100, 373u);
        f.Frame(t += 0.5, compare: true);

        FbStart(f, t += 1.0, 1, 46307u, 5.7);
        f.Frame(t += 1.0, compare: true);
        Eff(46308u, 1, point: new(100f, 0f, 82f));
        for (var i = 0; i < 4; ++i) Eff(46309u, 201, rot: i * 0.2f);
        Eff(46311u, 201, point: slots[3].Pos);
        Eff(46311u, 201, point: slots[4].Pos);
        Eff(46311u, 201, point: slots[5].Pos);
        Eff(46312u, 421, point: slots[2].Pos);
        Eff(46312u, 424, point: slots[6].Pos);
        Eff(46315u, 201);
        f.Frame(t += 1.0, compare: true);
        Eff(46375u, 1); // SnakingKick resolves (0x10120)

        // Reenactment + TimelessSpite
        FbStart(f, t += 7.2, 1, 46316u, 3.0);
        FbFinish(f, t += 3.0, 1, 46316u);
        FbStart(f, t += 3.2, 1, 46382u, 5.0);
        f.Frame(t += 0.5, compare: true);
        FbFinish(f, t += 4.5, 1, 46382u);
        Eff(46384u, 201, 100);
        Eff(46384u, 201, 101);
        Eff(47329u, 201);

        // 4. BloodMana (0x20000: Timeout 15f)
        AdvanceTo(t + 15.1, compare: true);
        FbStart(f, t += 5.1, 1, 46341u, 3.0);
        FbFinish(f, t += 3.0, 1, 46341u);
        Check(f.Source.StateMachine.ActiveState.ID >= 0x20000u, $"Entered BloodMana state=0x{f.Source.StateMachine.ActiveState.ID:X}");
        Status(100, 4769u, gain: true);
        Status(101, 4771u, gain: true);
        var sphereOids = new[] { 0x4B06u, 0x4B07u, 0x4B08u, 0x4B09u, 0x4B06u, 0x4B07u, 0x4B08u, 0x4B09u };
        var spherePositions = new Vector3[]
        {
            new(88f, 0f, 98f), new(88f, 0f, 102f), new(81f, 0f, 98f), new(81f, 0f, 102f),
            new(112f, 0f, 98f), new(112f, 0f, 102f), new(119f, 0f, 98f), new(119f, 0f, 102f),
        };
        for (var i = 0; i < 8; ++i)
        {
            var sid = (ulong)(450 + i);
            var pos = spherePositions[i];
            f.Actors.Add(Cll1Fixture.Actor(sid, sphereOids[i], pos));
            Eff(46333u, sid, point: pos);
        }
        Status(100, 4770u, gain: true);
        Eff(46334u, 201, 102);
        for (var i = 0; i < 8; ++i) Eff(46335u, (ulong)(450 + i));
        FbStart(f, t += 11.7, 1, 46336u, 3.0);
        f.Frame(t += 1.0, compare: true);
        FbFinish(f, t += 2.0, 1, 46336u);
        var bwAids = new[] { 46337u, 46338u, 46339u, 46340u };
        for (var i = 0; i < 12; ++i) Eff(bwAids[i % 4], 201);
        FbStart(f, t += 1.0, 1, 46379u, 4.3);
        f.Frame(t += 0.5, compare: true);
        FbFinish(f, t += 3.8, 1, 46379u);
        Eff(46381u, 201, 100);
        FbStart(f, t += 1.8, 1, 46376u, 5.0);
        FbFinish(f, t += 5.0, 1, 46376u);
        RunDoubleSobat(4.3);

        // 5. IdyllicDream + SplitArena + Meteors + HotBlooded + Doom (0x30000)
        FbStart(f, t += 11.2, 1, 46345u, 5.0);
        f.Frame(t += 1.0, compare: true);
        FbFinish(f, t += 4.0, 1, 46345u);
        Check(f.Source.StateMachine.ActiveState.ID >= 0x30000u, $"Entered IdyllicDream state=0x{f.Source.StateMachine.ActiveState.ID:X}");

        // Staging -> 8 player clones (0x4B0A)
        FbStart(f, t += 3.2, 1, 46305u, 3.0);
        FbFinish(f, t += 3.0, 1, 46305u);
        for (var i = 0; i < 8; ++i)
        {
            var ang = (180f - i * 45f) * (MathF.PI / 180f);
            var (s, c) = MathF.SinCos(ang);
            var pid = (ulong)(500 + i);
            f.Actors.Add(Cll1Fixture.Actor(pid, 0x4B0Au, new(100f + 12f * s, 0f, 100f + 12f * c)));
            Timeline(pid, 0x11D2);
            Tether(pid, (ulong)(100 + i), 373u);
        }
        f.Frame(t += 0.5, compare: true);

        // TwistedVision (red -> blue) + Replication + stored PowerGusher/SnakingKick
        FbStart(f, t += 5.8, 1, 48098u, 4.0);
        FbFinish(f, t += 4.0, 1, 48098u);
        FbStart(f, t += 3.1, 1, 46296u, 3.0);
        FbFinish(f, t += 3.0, 1, 46296u);
        f.Actors.Add(Cll1Fixture.Actor(510, 0x4B04u, new(92f, 0f, 92f)));
        FbStart(f, t += 0.2, 201, 46354u, 5.0);
        FbFinish(f, t += 5.0, 201, 46354u);

        // TwistedVision + Replication (8 wurm clones)
        FbStart(f, t += 3.3, 1, 48098u, 4.0);
        FbFinish(f, t += 4.0, 1, 48098u);
        FbStart(f, t += 3.2, 1, 46296u, 3.0);
        FbFinish(f, t += 3.0, 1, 46296u);
        for (var i = 0; i < 8; ++i)
        {
            var ang = (180f - i * 45f) * (MathF.PI / 180f);
            var (s, c) = MathF.SinCos(ang);
            var wid = (ulong)(530 + i);
            f.Actors.Add(Cll1Fixture.Actor(wid, 0x4B04u, new(100f + 16f * s, 0f, 100f + 16f * c)));
            Timeline(wid, 0x1E46);
            Tether(wid, (ulong)(100 + i), (i % 2 == 0) ? 368u : 369u);
        }
        f.Frame(t += 0.5, compare: true);

        // TwistedVision 0x30140 (Start -> 8 wurm 373 lock tethers -> End) + LindwurmsMeteor + PowerGusher trigger
        FbStart(f, t += 14.0, 1, 48098u, 4.0);
        for (var i = 0; i < 8; ++i) Tether((ulong)(530 + i), (ulong)(100 + i), 373u);
        FbFinish(f, t += 3.5, 1, 48098u);
        FbStart(f, t += 3.5, 1, 46322u, 5.0);
        f.Frame(t += 0.5, compare: true);
        Eff(46358u, 201);
        FbFinish(f, t += 4.5, 1, 46322u);

        // Downfall -> Split platforms (MapEffect 0x21 = 0x00800040)
        FbStart(f, t += 3.1, 1, 46323u, 3.1);
        Map(0x21, 0x00800040u);
        f.Actors.Add(Cll1Fixture.Actor(520, 0x1EBF25u, new(86f, 0f, 100f))); // Wind
        f.Actors.Add(Cll1Fixture.Actor(521, 0x1EBF28u, new(114f, 0f, 100f))); // Fire
        EAnim(520, 0x00010002u);
        EAnim(521, 0x00010002u);
        FbFinish(f, t += 3.0, 1, 46323u);
        f.Frame(t += 0.2, compare: true);

        // ArcadianArcanum -> TwistedVision (Platforms disappear + 8 clone mechanics)
        FbStart(f, t += 3.1, 1, 46377u, 3.0);
        FbFinish(f, t += 3.0, 1, 46377u);
        Eff(47577u, 201, 100);

        FbStart(f, t += 2.8, 1, 48098u, 4.0);
        Map(0x21, 0x01000001u); // State == 0
        FbFinish(f, t += 4.0, 1, 48098u);
        for (var i = 0; i < 8; ++i)
        {
            if (i % 2 == 0)
            {
                Eff(46359u, (ulong)(530 + i));
                Eff(46360u, 201, (ulong)(100 + i));
            }
            else
            {
                Eff(46361u, (ulong)(530 + i), (ulong)(100 + i));
            }
        }
        f.Frame(t += 0.5, compare: true);
        t += 1.6; // Timeout(id + 0x222, 1.5f) -> Predict(8.8d) + CreateTowers
        f.Frame(t, compare: true);

        // TwistedVision 0x30230 -> activates IdyllicDreamDoom, HotBlooded, ElementalMeteor, WindTower, LindwurmsDarkII, StoneIII
        FbStart(f, t += 3.6, 1, 48098u, 4.0);
        Map(0x21, 0x00800040u);
        EAnim(520, 0x00010002u);
        EAnim(521, 0x00010002u);
        FbFinish(f, t += 4.0, 1, 48098u);
        Check(f.Source.StateMachine.ActiveState.ID >= 0x30230u, $"Entered IdyllicDream 0x30230 state=0x{f.Source.StateMachine.ActiveState.ID:X}");

        Status(107, 3364u, gain: true); // Doom on slot 7 (non-auto diagnostic mask check)
        f.Change(100, a => a with { Position = new(114f, 0f, 100f) });
        f.Frame(t += 0.2, compare: true);
        Check((f.Native.m12s2DoomCleanseMask & (1UL << 7)) != 0, "M12S2 Doom diagnostic cleanse mask set");

        Status(100, 4768u, gain: true); // HotBlooded
        Eff(46324u, 201);
        Eff(46326u, 201);
        Eff(46327u, 201); // LindwurmsStoneIII -> activates LindwurmsPortent
        Status(100, 4766u, gain: true);
        f.Frame(t += 0.2, compare: true);
        Eff(46330u, 201);
        Map(0x21, 0x01000001u); // Restore arena
        f.Frame(t += 0.2, compare: true);

        // TemporalCurtain -> Reenactment -> IdyllicDream end -> DoubleSobat 3 -> ArcadianHell
        FbStart(f, t += 5.4, 1, 46364u, 3.0);
        FbFinish(f, t += 3.0, 1, 46364u);
        FbStart(f, t += 8.7, 1, 48098u, 4.0);
        Map(0x21, 0x01000001u);
        FbFinish(f, t += 4.0, 1, 48098u);
        FbStart(f, t += 1.9, 1, 46316u, 3.0);
        FbFinish(f, t += 3.0, 1, 46316u);
        for (var i = 0; i < 4; ++i) Eff(i % 2 == 0 ? 48099u : 48733u, (ulong)(500 + i));
        FbStart(f, t += 1.5, 1, 48098u, 4.0);
        Map(0x21, 0x00800040u);
        FbFinish(f, t += 4.0, 1, 48098u);
        FbStart(f, t += 2.3, 1, 48098u, 4.0);
        Eff(46358u, 201);
        Map(0x21, 0x01000001u);
        FbFinish(f, t += 4.0, 1, 48098u);
        for (var i = 0; i < 4; ++i) Eff(i % 2 == 0 ? 48099u : 48733u, (ulong)(504 + i));
        Eff(46358u, 201);
        FbStart(f, t += 1.0, 1, 46345u, 5.0);
        f.Frame(t += 0.5, compare: true);
        FbFinish(f, t += 4.5, 1, 46345u);

        // DoubleSobat 3 (0x40000)
        RunDoubleSobat(3.2);
        Check(f.Source.StateMachine.ActiveState.ID >= 0x40000u, $"Entered DoubleSobat3 state=0x{f.Source.StateMachine.ActiveState.ID:X}");

        // ArcadianHell (0x50000)
        FbStart(f, t += 8.4, 1, 46188u, 5.0);
        FbFinish(f, t += 5.0, 1, 46188u);
        Check(f.Source.StateMachine.ActiveState.ID >= 0x50000u, $"Entered ArcadianHell state=0x{f.Source.StateMachine.ActiveState.ID:X}");
        FbStart(f, t += 8.5, 1, 46387u, 5.0);
        f.Frame(t += 0.5, compare: true);
        FbFinish(f, t += 4.5, 1, 46387u);
        FbStart(f, t += 11.3, 1, 46387u, 5.0);
        f.Frame(t += 0.5, compare: true);
        FbFinish(f, t += 4.5, 1, 46387u);
        FbStart(f, t += 12.9, 1, 46391u, 10.0);
        f.Frame(t += 0.5, compare: true);
    }
}
