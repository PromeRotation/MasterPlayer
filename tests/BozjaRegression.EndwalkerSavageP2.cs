using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP2(Action<string, Action> run)
    {
        run("EndwalkerSavageP2 Lumina CFC BNpcName Action CastTime and Arena Bounds parity", EndwalkerSavageP2Client);
        run("EndwalkerSavageP2 P4S1 Hesperos full mechanics Chlamys Directors BeloneCoils Pinax Shift Elemental Vengeful parity", P4S1HesperosFullTest);
        run("EndwalkerSavageP2 P4S2 Hesperos full mechanics Act1-6 Wreath1-5 NearFar Demigod HellsSting CurtainCall parity", P4S2HesperosFullTest);
        run("EndwalkerSavageP2 P5S ProtoCarbuncle full mechanics RubyGlow1-6 DoubleRush SquallSurge Towers ClawTail Stampede parity", P5SProtoCarbuncleFullTest);
    }

    private static CastrumFixture EwSav2Fixture(BozjaDefinition def, bool combat = true)
    {
        var f = EwSavFixture(def, combat);
        for (var i = 0; i < 8; ++i)
        {
            var name = $"P{i}";
            f.Change((ulong)(100 + i), a => a with { Name = name });
        }
        return f;
    }

    private static void EndwalkerSavageP2Client()
    {
        Initialize();

        var cfc801 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(801);
        Check(cfc801.HasValue && cfc801.Value.TerritoryType.RowId == 1009, "Lumina CFC 801 -> T1009 (P4S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10744) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 10744 Hesperos");

        var cfc873 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(873);
        Check(cfc873.HasValue && cfc873.Value.TerritoryType.RowId == 1082, "Lumina CFC 873 -> T1082 (P5S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(11440) is { } n5 && !string.IsNullOrEmpty(n5.Singular.ToString()), "Lumina BNpcName 11440 Proto-Carbuncle");

        Dictionary<uint, sbyte> expectedExtra = [];
        for (var aid = 26102u; aid <= 26107u; ++aid) expectedExtra[aid] = 5;
        for (var aid = 26114u; aid <= 26119u; ++aid) expectedExtra[aid] = 5;
        expectedExtra[30482u] = 5;

        foreach (var def in new[] { EndwalkerSavageCatalog.P4S1Hesperos, EndwalkerSavageCatalog.P4S2Hesperos, EndwalkerSavageCatalog.P5SProtoCarbuncle })
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        Check(MathF.Abs(EndwalkerSavageCatalog.ExtraCastTime(30482u) * 10f - 5f) < 0.01f, "Catalog ExtraCastTime 30482 == 0.5f");

        foreach (var def in new[] { EndwalkerSavageCatalog.P4S1Hesperos, EndwalkerSavageCatalog.P4S2Hesperos, EndwalkerSavageCatalog.P5SProtoCarbuncle })
        {
            using var fx = EwSav2Fixture(def);
            fx.Frame(0);
            for (var x = 75f; x <= 125f; x += 2.1f)
                for (var z = 75f; z <= 125f; z += 2.1f)
                    Check(fx.Source!.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{def.Key} InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void P4S1HesperosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P4S1Hesperos);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Decollation + Bloodrake 1 (tether TH=100,101,102,103) + AethericChlamys + Bloodrake 2 + DirectorsBelone + InversiveChlamys
        BossCast(27145u, 5f);
        t += 0.5;
        f.Frame(t, packet: new MechanicEventTether(100, 165u, 1), native: () => f.Region.Tether(100, 165u, 1));
        f.Frame(t += 0.05, packet: new MechanicEventTether(102, 165u, 1), native: () => f.Region.Tether(102, 165u, 1));
        BossCast(27096u, 4f);
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(100), native: () => f.Region.Tether(100, 0u, 0));
        f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(102), native: () => f.Region.Tether(102, 0u, 0));
        BossCast(27116u, 4f);
        BossCast(27096u, 4f);
        BossCast(27110u, 5f);
        // RoleCall debuffs on 104, 105; Chlamys tethers on 104 (valid) and 100 (forbidden); then swap and cancel
        f.Change(104, a => a with { Statuses = [new(2802u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Frame(t += 0.2);
        f.Change(100, a => a with { Position = c + new Vector3(0.5f, 0f, 0.5f) }); // stacked for AOE check
        f.Frame(t += 0.2, packet: new MechanicEventTether(100, 89u, 1), native: () => f.Region.Tether(100, 89u, 1));
        f.Frame(t += 0.1, packet: new MechanicEventTether(104, 89u, 1), native: () => f.Region.Tether(104, 89u, 1));
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(27117u, t, 7f) });
        f.Frame(t);
        t += 7.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.2, 27113u, 20, 104, c, 104);
        f.Change(104, a => a with { Statuses = [] });
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(100), native: () => f.Region.Tether(100, 0u, 0));
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(104), native: () => f.Region.Tether(104, 0u, 0));

        // Decollation + ElegantEvisceration
        BossCast(27145u, 5f);
        BossCast(27144u, 5f);
        f.EffectAt(t += 1.0, 26649u, 1, 100, c, 100);

        // Pinax 1 (keepScene=true)
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(110f, 0f, 90f)));  // NE
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, new(110f, 0f, 110f))); // SE
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, new(90f, 0f, 110f)));  // SW
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, new(90f, 0f, 90f)));   // NW
        f.Actors.Add(Cll1Fixture.Actor(25, 0x233Cu, new(120f, 0f, 100f))); // E shift
        BossCast(27083u, 4f);
        f.Frame(t += 0.5, packet: new MechanicEventMapEffect(5, 0x00020001u), native: () => f.Region.MapEffect(5, 0x00020001u));   // NE fire
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(10, 0x00020001u), native: () => f.Region.MapEffect(10, 0x00020001u)); // SE lightning
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(15, 0x00020001u), native: () => f.Region.MapEffect(15, 0x00020001u)); // SW acid
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(20, 0x00020001u), native: () => f.Region.MapEffect(20, 0x00020001u)); // NW water
        BossCast(27087u, 5f);
        // Corner 1: Lightning (SE=22) -> Corner 2: Fire (NE=21) -> Shift -> Corner 3: Water (NW=24) -> Corner 4: Acid (SW=23)
        t += 1.0;
        f.Change(22, a => a with { Cast = f.Spell(27095u, t, 3f) });
        f.Frame(t);
        t += 3.1;
        f.Change(22, a => a with { Cast = null });
        f.Frame(t);
        t += 0.5;
        f.Change(21, a => a with { Cast = f.Spell(27093u, t, 3f) });
        f.Frame(t);
        t += 3.1;
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(27135u, t, 8f) });
        f.Frame(t);
        t += 1.0;
        f.Change(24, a => a with { Cast = f.Spell(27094u, t, 3f) });
        f.Frame(t);
        t += 3.1;
        f.Change(24, a => a with { Cast = null });
        f.Change(25, a => a with { Rotation = -MathF.PI / 2f, Cast = f.Spell(27142u, t, 3f) with { Rotation = -MathF.PI / 2f } });
        f.Frame(t);
        t += 2.0;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 1.5;
        f.Change(25, a => a with { Cast = null });
        f.Change(23, a => a with { Cast = f.Spell(27092u, t, 3f) });
        f.Frame(t);
        t += 3.1;
        f.Change(23, a => a with { Cast = null });
        f.Frame(t);

        // ElegantEvisceration
        BossCast(27144u, 5f);
        f.EffectAt(t += 1.0, 26649u, 1, 100, c, 100);

        // VengefulElementalBelone: 3 corner helpers tethered with 165u; orb 0x35FFu with SID 2056
        f.Frame(t += 0.1, packet: new MechanicEventTether(21, 165u, 1), native: () => f.Region.Tether(21, 165u, 1));
        f.Frame(t += 0.05, packet: new MechanicEventTether(22, 165u, 1), native: () => f.Region.Tether(22, 165u, 1));
        f.Frame(t += 0.05, packet: new MechanicEventTether(23, 165u, 1), native: () => f.Region.Tether(23, 165u, 1)); // NW(24) safe = Water
        BossCast(27096u, 4f);
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(21), native: () => f.Region.Tether(21, 0u, 0));
        f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(22), native: () => f.Region.Tether(22, 0u, 0));
        f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(23), native: () => f.Region.Tether(23, 0u, 0));
        BossCast(27083u, 4f);
        f.Frame(t += 0.5, packet: new MechanicEventMapEffect(8, 0x00020001u), native: () => f.Region.MapEffect(8, 0x00020001u));   // NW fire
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(11, 0x00020001u), native: () => f.Region.MapEffect(11, 0x00020001u)); // SW lightning
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(14, 0x00020001u), native: () => f.Region.MapEffect(14, 0x00020001u)); // SE acid
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(17, 0x00020001u), native: () => f.Region.MapEffect(17, 0x00020001u)); // NE water
        BossCast(28194u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x35FFu, c + new Vector3(1f, 0f, 1f)));
        f.Change(30, a => a with { Statuses = [new(2056u, (ushort)0x13A, 0, f.Native.Now.AddSeconds(20))] }); // Tank orb
        f.Change(100, a => a with { Position = c + new Vector3(2f, 0f, 1f), Statuses = [new(2530u, 1, 0, f.Native.Now.AddSeconds(20)), new(2927u, 0, 0, f.Native.Now.AddSeconds(20))] });
        f.Change(102, a => a with { Position = c + new Vector3(2f, 0f, 1f) });
        BossCast(27122u, 4f);
        BossCast(27096u, 4f);
        BossCast(27097u, 5f);
        f.EffectAt(t += 1.0, 27098u, 30, 100, c, 100);
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(t += 0.2);
        f.Change(21, a => a with { Cast = f.Spell(27129u, t, 4f) });
        f.Change(1, a => a with { Cast = f.Spell(27124u, t, 5f) });
        f.Frame(t);
        t += 4.1;
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        t += 1.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);

        // BeloneCoils 1 & 2
        BossCast(27096u, 4f);
        BossCast(27101u, 4f);
        t += 0.5;
        f.Change(21, a => a with { Cast = f.Spell(27102u, t, 5f) }); // DD towers
        f.Frame(t);
        BossCast(27117u, 7f);
        t += 0.2;
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        BossCast(27116u, 4f);
        BossCast(27096u, 4f);
        BossCast(27101u, 4f);
        t += 0.5;
        f.Change(21, a => a with { Cast = f.Spell(27103u, t, 5f) }); // TH towers
        f.Frame(t);
        BossCast(27110u, 5f);
        f.EffectAt(t += 0.5, 27112u, 20, 104, c, 104);
        f.Change(21, a => a with { Cast = null });
        BossCast(27117u, 7f);

        // Finish phase by boss becoming untargetable (SimplePhase exit condition)
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t += 1.0);
        Check(f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null), "P4S1 exits cleanly when Primary becomes untargetable");
    }

    private static void P4S2HesperosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P4S2Hesperos);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Helpers for Acts
        Vector3[] helperPositions =
        [
            new(82f, 0f, 100f), new(118f, 0f, 100f),
            new(95f, 0f, 95f), new(105f, 0f, 95f), new(95f, 0f, 105f), new(105f, 0f, 105f),
            new(89f, 0f, 89f), new(111f, 0f, 89f), new(89f, 0f, 111f), new(111f, 0f, 111f),
            new(100f, 0f, 82f), new(100f, 0f, 118f),
        ];
        for (var i = 0; i < 12; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233Cu, helperPositions[i]));
        f.Frame(t += 0.1);

        // SearingStream + Act 1 (WreathOfThorns1) + FarNearSight (Nearsight)
        BossCast(27181u, 5f);
        BossCast(27148u, 5f);
        BossCast(27181u, 5f);
        BossCast(27183u, 8f);
        for (var i = 0; i < 12; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTether((ulong)(30 + i), 173u, 1), native: () => f.Region.Tether((ulong)(30 + i), 173u, 1));
        for (var i = 0; i < 12; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTetherCancel((ulong)(30 + i)), native: () => f.Region.Tether((ulong)(30 + i), 0u, 0));
        t += 0.5;
        f.Change(30, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Frame(t);
        t += 1.1; f.Change(30, a => a with { Cast = null }); f.Frame(t);
        f.Change(32, a => a with { Cast = f.Spell(27150u, t, 1f) });
        f.Frame(t += 0.1);
        t += 1.1; f.Change(32, a => a with { Cast = null }); f.Frame(t);
        f.Change(40, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Frame(t += 0.1);
        t += 1.1; f.Change(40, a => a with { Cast = null }); f.Frame(t);
        // Nearsight
        BossCast(27174u, 5f);
        f.EffectAt(t += 0.5, 27176u, 20, 100, c, 100, 101);

        // Act 2 (DemigodDouble + WreathOfThorns2)
        BossCast(28340u, 5f);
        BossCast(28280u, 5f, target: 100);
        f.EffectAt(t += 0.1, 28280u, 1, 100, c, 100);
        // Position 4 helpers for Act 2 IsAOE / IsTower checks
        f.Change(30, a => a with { Position = new(104f, 0f, 82f) }); // AOE 1
        f.Change(31, a => a with { Position = new(118f, 0f, 104f) }); // AOE 2
        f.Change(32, a => a with { Position = new(96f, 0f, 82f) }); // Tower 1
        f.Change(33, a => a with { Position = new(118f, 0f, 96f) }); // Tower 2
        f.Change(34, a => a with { Position = new(96f, 0f, 118f) }); // AOE 3
        f.Change(35, a => a with { Position = new(82f, 0f, 96f) }); // AOE 4
        f.Change(36, a => a with { Position = new(104f, 0f, 118f) }); // Tower 3
        f.Change(37, a => a with { Position = new(82f, 0f, 104f) }); // Tower 4
        BossCast(27184u, 6f);
        for (var i = 0; i < 8; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTether((ulong)(30 + i), 173u, 1), native: () => f.Region.Tether((ulong)(30 + i), 173u, 1));
        for (var i = 0; i < 8; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTetherCancel((ulong)(30 + i)), native: () => f.Region.Tether((ulong)(30 + i), 0u, 0));
        // Player pairs: 100-102 Dark, 101-103 FireTH, 104-106 FireDD, 105-107 Wind
        f.Frame(t += 0.1, packet: new MechanicEventIcon(301u, 100, 100), native: () => f.Region.Icon(100, 301u, 100));
        f.Frame(t += 0.05, packet: new MechanicEventIcon(303u, 101, 101), native: () => f.Region.Icon(101, 303u, 101));
        f.Frame(t += 0.05, packet: new MechanicEventIcon(303u, 104, 104), native: () => f.Region.Icon(104, 303u, 104));
        f.Frame(t += 0.05, packet: new MechanicEventIcon(302u, 105, 105), native: () => f.Region.Icon(105, 302u, 105));
        f.Frame(t += 0.05, packet: new MechanicEventTether(100, 173u, 102), native: () => f.Region.Tether(100, 173u, 102));
        f.Frame(t += 0.05, packet: new MechanicEventTether(101, 173u, 103), native: () => f.Region.Tether(101, 173u, 103));
        f.Frame(t += 0.05, packet: new MechanicEventTether(104, 173u, 106), native: () => f.Region.Tether(104, 173u, 106));
        f.Frame(t += 0.05, packet: new MechanicEventTether(105, 173u, 107), native: () => f.Region.Tether(105, 173u, 107));
        BossCast(27177u, 5f); // DarkDesign finishes -> FirstSet
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(100), native: () => f.Region.Tether(100, 0u, 0));
        t += 0.2;
        f.Change(30, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Change(31, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Frame(t);
        t += 1.1; f.Change(30, a => a with { Cast = null }); f.Change(31, a => a with { Cast = null }); f.Frame(t); // -> SecondSet
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(101), native: () => f.Region.Tether(101, 0u, 0));
        t += 0.2;
        f.Change(34, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Change(35, a => a with { Cast = f.Spell(27149u, t, 1f) });
        f.Frame(t);
        t += 1.1; f.Change(34, a => a with { Cast = null }); f.Change(35, a => a with { Cast = null }); f.Frame(t); // -> Done
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(104), native: () => f.Region.Tether(104, 0u, 0));
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(105), native: () => f.Region.Tether(105, 0u, 0));
        BossCast(27180u, 7f);

        // Act 3 (WreathOfThorns3 + Farsight + HeartStake)
        BossCast(28341u, 5f);
        BossCast(27185u, 8f);
        for (var i = 0; i < 9; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTether((ulong)(30 + i), 173u, 1), native: () => f.Region.Tether((ulong)(30 + i), 173u, 1));
        for (var i = 0; i < 9; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTetherCancel((ulong)(30 + i)), native: () => f.Region.Tether((ulong)(30 + i), 0u, 0));
        BossCast(27170u, 4.9f);
        f.EffectAt(t += 0.2, 27171u, 1, 105, c, 105);
        f.EffectAt(t += 1.0, 28276u, 1, 1, c);
        t += 0.2; f.Change(30, a => a with { Cast = f.Spell(27150u, t, 1f) }); f.Frame(t);
        t += 1.1; f.Change(30, a => a with { Cast = null }); f.Frame(t);
        t += 0.2; f.Change(34, a => a with { Cast = f.Spell(27152u, t, 1f) }); f.Frame(t);
        t += 1.1; f.Change(34, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.5, 27171u, 1, 104, c, 104);
        t += 0.2; f.Change(35, a => a with { Cast = f.Spell(27150u, t, 1f) }); f.Frame(t);
        t += 1.1; f.Change(35, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.5, 27172u, 1, 1, c);
        // Farsight + HeartStake
        BossCast(27175u, 5f);
        f.EffectAt(t += 0.5, 28123u, 20, 104, c, 104, 105);
        BossCast(27179u, 5f);
        f.EffectAt(t += 1.0, 28279u, 1, 100, c, 100);

        // Act 4 (WreathOfThorns4 + SearingStream + UltimateImpulse)
        f.Change(30, a => a with { Position = new(93f, 0f, 83f) });  // NW Dark
        f.Change(31, a => a with { Position = new(117f, 0f, 93f) }); // EN Dark
        f.Change(32, a => a with { Position = new(107f, 0f, 117f) }); // SE Dark
        f.Change(33, a => a with { Position = new(83f, 0f, 107f) }); // WS Dark
        f.Change(34, a => a with { Position = new(107f, 0f, 83f) }); // NE Water
        f.Change(35, a => a with { Position = new(117f, 0f, 107f) }); // SE Water
        f.Change(36, a => a with { Position = new(93f, 0f, 117f) }); // SW Water
        f.Change(37, a => a with { Position = new(83f, 0f, 93f) });  // NW Water
        BossCast(28342u, 5f);
        BossCast(27181u, 5f);
        BossCast(27186u, 5f);
        for (var i = 0; i < 4; ++i)
        {
            var pid = (ulong)(100 + i);
            var hid = (ulong)(30 + i);
            f.Frame(t += 0.05, packet: new MechanicEventIcon(301u, pid, pid), native: () => f.Region.Icon(pid, 301u, pid));
            f.Frame(t += 0.05, packet: new MechanicEventTether(hid, 173u, pid), native: () => f.Region.Tether(hid, 173u, pid));
        }
        for (var i = 4; i < 8; ++i)
        {
            var pid = (ulong)(100 + i);
            var hid = (ulong)(30 + i);
            f.Frame(t += 0.05, packet: new MechanicEventIcon(300u, pid, pid), native: () => f.Region.Icon(pid, 300u, pid));
            f.Frame(t += 0.05, packet: new MechanicEventTether(hid, 173u, pid), native: () => f.Region.Tether(hid, 173u, pid));
        }
        BossCast(27181u, 5f);
        for (var i = 4; i < 8; ++i)
        {
            var hid = (ulong)(30 + i);
            f.Frame(t += 0.05, packet: new MechanicEventTetherCancel(hid), native: () => f.Region.Tether(hid, 0u, 0));
            t += 0.1; f.Change(hid, a => a with { Cast = f.Spell(27150u, t, 1f) }); f.Frame(t);
            t += 1.1; f.Change(hid, a => a with { Cast = null }); f.Frame(t);
        }
        // Test dark tether #1 unexpected order branch by breaking #1 (31) before #0 (30)
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(31), native: () => f.Region.Tether(31, 0u, 0));
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(30), native: () => f.Region.Tether(30, 0u, 0));
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(32), native: () => f.Region.Tether(32, 0u, 0));
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(33), native: () => f.Region.Tether(33, 0u, 0));
        BossCast(27180u, 7f);

        // Act 5 (WreathOfThorns5 + FarSight)
        BossCast(27181u, 5f);
        BossCast(28343u, 5f);
        BossCast(27188u, 5f);
        BossCast(28344u, 4.9f);
        for (var i = 0; i < 8; ++i)
        {
            var pid = (ulong)(100 + i);
            f.EffectAt(t += 0.2, 27164u, 20, pid, c, pid);
        }
        for (var i = 0; i < 8; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTether((ulong)(30 + i), 173u, 1), native: () => f.Region.Tether((ulong)(30 + i), 173u, 1));
        for (var i = 0; i < 8; ++i)
            f.Frame(t += 0.05, packet: new MechanicEventTetherCancel((ulong)(30 + i)), native: () => f.Region.Tether((ulong)(30 + i), 0u, 0));
        BossCast(27189u, 6f);
        for (var i = 0; i < 8; ++i)
            f.EffectAt(t += 0.2, 27150u, (ulong)(30 + i), 100, c, 100);
        BossCast(27175u, 5f);
        f.EffectAt(t += 0.5, 28123u, 20, 104, c, 104, 105);

        // SearingStream + DemigodDouble + Act 6 (CurtainCall + HellsSting)
        BossCast(27181u, 5f);
        BossCast(28280u, 5f, target: 100);
        f.EffectAt(t += 0.1, 28280u, 1, 100, c, 100);
        BossCast(27190u, 5f);
        f.Frame(t += 0.1, packet: new MechanicEventTether(100, 173u, 101), native: () => f.Region.Tether(100, 173u, 101));
        f.Change(100, a => a with { Statuses = [new(2804u, 0, 0, f.Native.Now.AddSeconds(12))] });
        f.Change(104, a => a with { Statuses = [new(2804u, 0, 0, f.Native.Now.AddSeconds(12))] });
        f.Change(101, a => a with { Statuses = [new(2804u, 0, 0, f.Native.Now.AddSeconds(22))] });
        f.Frame(t += 0.2);
        // HellsSting
        t += 0.5;
        f.Change(1, a => a with { Cast = f.Spell(27166u, t, 2.4f) });
        for (var i = 0; i < 8; ++i)
            f.Change((ulong)(30 + i), a => a with { Rotation = i * MathF.PI / 4f, Cast = f.Spell(27168u, t, 3f) with { Rotation = i * MathF.PI / 4f } });
        f.Frame(t);
        t += 2.5;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.6;
        for (var i = 0; i < 8; ++i)
            f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.Frame(t);
        t += 1.0;
        for (var i = 0; i < 8; ++i)
            f.Change((ulong)(30 + i), a => a with { Cast = f.Spell(27169u, t, 0.6f) with { Rotation = i * MathF.PI / 4f + 22.5f * MathF.PI / 180f } });
        f.Frame(t);
        t += 0.7;
        for (var i = 0; i < 8; ++i)
            f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.Frame(t);
        // Second HellsSting + break debuff -> UltimateImpulse -> Enrage
        f.Change(100, a => a with { Statuses = [] });
        f.Frame(t += 0.2);
        f.Frame(t += 0.1, packet: new MechanicEventTetherCancel(100), native: () => f.Region.Tether(100, 0u, 0));
        BossCast(27166u, 2.4f);
        t += 0.5;
        for (var i = 0; i < 9; ++i) f.Change((ulong)(30 + (i % 8)), a => a with { Cast = f.Spell(27168u, t, 0.5f) });
        f.Frame(t);
        t += 0.6;
        for (var i = 0; i < 8; ++i) f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.Frame(t);
        t += 0.5;
        for (var i = 0; i < 9; ++i) f.Change((ulong)(30 + (i % 8)), a => a with { Cast = f.Spell(27169u, t, 0.5f) });
        f.Frame(t);
        t += 0.6;
        for (var i = 0; i < 8; ++i) f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.Frame(t);
        BossCast(27180u, 7f);
    }

    private static void P5SProtoCarbuncleFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P5SProtoCarbuncle);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, Vector3? pt = null)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, point: pt) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        void StoneEAnim(ulong id, uint state)
        {
            var p1 = (ushort)(state >> 16);
            var p2 = (ushort)(state & 0xFFFFu);
            f.Frame(t += 0.05, packet: new MechanicEventEObjAnimation(id, p1, p2), native: () => f.Region.EAnim(id, state));
        }

        // Spawn 9 stones for RubyGlow phases
        Vector3[] stonePos =
        [
            new(93f, 0f, 93f), new(107f, 0f, 93f), new(93f, 0f, 107f), new(107f, 0f, 107f),
            new(96f, 0f, 91f), new(91f, 0f, 96f), new(109f, 0f, 96f), new(104f, 0f, 109f), new(96f, 0f, 109f),
        ];
        for (var i = 0; i < 9; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), 0x1EB78Cu, stonePos[i]));
        f.Frame(t += 0.1);

        // SonicHowl + RubyGlow 1 (Cells)
        BossCast(30496u, 5f);
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        BossCast(30461u, 4f);
        StoneEAnim(50, 0x00010002u);
        StoneEAnim(51, 0x00010002u);
        StoneEAnim(52, 0x00100080u);
        StoneEAnim(53, 0x00100080u);
        t += 1.0;
        StoneEAnim(50, 0x00040400u);
        StoneEAnim(51, 0x00040400u);

        // VenomousMass + ToxicCrunch (clears RubyGlow1)
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        StoneEAnim(52, 0x00040200u);
        StoneEAnim(53, 0x00040200u);
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(2, 0x00080004u), native: () => f.Region.MapEffect(2, 0x00080004u));

        // VenomTowers
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => f.Region.MapEffect(3, 0x00020001u));
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(5, 0x00020001u), native: () => f.Region.MapEffect(5, 0x00020001u));
        t += 1.0;
        f.Frame(t, packet: new MechanicEventMapEffect(3, 0x00080004u), native: () => f.Region.MapEffect(3, 0x00080004u));
        f.Frame(t += 0.05, packet: new MechanicEventMapEffect(5, 0x00100004u), native: () => f.Region.MapEffect(5, 0x00100004u));

        // VenomousMass + ToxicCrunch
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);

        // RubyGlow 2 (DiagNE + DoubleRush)
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x00020001u), native: () => f.Region.MapEffect(0, 0x00020001u));
        BossCast(30461u, 4f);
        StoneEAnim(50, 0x00010002u);
        StoneEAnim(53, 0x00100080u);
        BossCast(30491u, 6f, pt: c + new Vector3(10f, 0f, 10f));
        f.EffectAt(t += 0.1, 30491u, 1, 100, c, 100);
        f.EffectAt(t += 1.5, 30492u, 1, 100, c, 100);
        StoneEAnim(50, 0x00040400u);
        BossCast(30496u, 5f); // SonicHowl clears RubyGlow2
        StoneEAnim(53, 0x00040200u);
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(0, 0x00080004u), native: () => f.Region.MapEffect(0, 0x00080004u));

        // RubyGlow 3 (TopazCluster)
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        BossCast(30466u, 4f);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(93f, 0f, 93f)));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, new(107f, 0f, 93f)));
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, new(93f, 0f, 107f)));
        t += 0.2;
        f.Change(21, a => a with { Cast = f.Spell(30467u, t, 4f) });
        f.Change(22, a => a with { Cast = f.Spell(30467u, t, 4f) });
        f.Change(23, a => a with { Cast = f.Spell(30469u, t, 9f) });
        f.Frame(t);
        t += 4.1; f.Change(21, a => a with { Cast = null }); f.Change(22, a => a with { Cast = null }); f.Frame(t);
        for (var k = 0; k < 10; ++k) f.Effect(t += 0.2, 30464u, 21);
        f.Change(23, a => a with { Cast = null });
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(2, 0x00080004u), native: () => f.Region.MapEffect(2, 0x00080004u));

        // VenomousMass + ToxicCrunch + VenomSquallSurge (VenomSurge reverse order) + ClawToTail
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        BossCast(30487u, 5f); // VenomSurge -> reverse
        f.EffectAt(t += 1.0, 30490u, 20, 102, c, 100);
        t += 0.5;
        f.Change(21, a => a with { Cast = f.Spell(30489u, t, 3f, point: c) });
        f.Frame(t);
        t += 3.1;
        f.Change(21, a => a with { Cast = null });
        f.EffectAt(t += 0.1, 30489u, 21, 100, c, 100);
        f.EffectAt(t += 1.0, 30488u, 20, 100, c, 100);
        t += 0.5;
        f.Change(1, a => a with { Cast = f.Spell(30478u, t, 6f) });
        f.Frame(t);
        f.Effect(t += 6.1, 30479u, 1);
        f.Change(1, a => a with { Cast = null });
        f.Frame(t += 0.1);
        for (var k = 0; k < 6; ++k) f.Effect(t += 0.3, 30480u, 1);
        f.Effect(t += 0.3, 30481u, 1);

        // StarvingStampede + VenomTowers + DevourBait
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t += 1.0);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(4, 0x00020001u), native: () => f.Region.MapEffect(4, 0x00020001u));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x39EBu, c));
        f.Frame(t += 0.1);
        f.EffectAt(t += 0.2, 30473u, 40, 1, c + new Vector3(5f, 0f, 5f));
        t += 0.2;
        f.Change(21, a => a with { Cast = f.Spell(31235u, t, 1.8f) });
        f.Frame(t);
        t += 1.9;
        f.Change(21, a => a with { Cast = null });
        f.Frame(t);
        f.Change(1, a => a with { Targetable = true });
        f.Frame(t += 0.5);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(4, 0x00080004u), native: () => f.Region.MapEffect(4, 0x00080004u));
        f.Effect(t += 0.5, 30793u, 1);

        // SonicHowl + RubyGlow 4 (DiagNW, 5 magic stones -> recolor + RagingClaw + SearingRay)
        BossCast(30496u, 5f);
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u));
        BossCast(30461u, 4f);
        StoneEAnim(50, 0x00010002u);
        StoneEAnim(51, 0x00010002u);
        StoneEAnim(54, 0x00010002u);
        StoneEAnim(55, 0x00010002u);
        StoneEAnim(56, 0x00010002u);
        BossCast(31202u, 5f);
        StoneEAnim(50, 0x00100020u);
        f.EffectAt(t += 0.2, 31203u, 20, 102, c, 100);
        StoneEAnim(51, 0x00040400u);
        BossCast(30458u, 5f); // RagingClaw
        BossCast(30493u, 5f); // VenomousMass clears RubyGlow4
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        StoneEAnim(50, 0x00040200u);
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(1, 0x00080004u), native: () => f.Region.MapEffect(1, 0x00080004u));

        // RubyGlow 5 (Cells + VenomSquall)
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        BossCast(30461u, 4f);
        StoneEAnim(50, 0x00010002u);
        StoneEAnim(52, 0x00100080u);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(30486u, t, 5f) });
        f.Frame(t);
        t += 4.9;
        StoneEAnim(50, 0x00040400u);
        t += 0.2;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.5, 30488u, 20, 100, c, 100);
        t += 0.5; f.Change(21, a => a with { Cast = f.Spell(30489u, t, 3f, point: c) }); f.Frame(t);
        t += 3.1; f.Change(21, a => a with { Cast = null });
        f.EffectAt(t += 0.1, 30489u, 21, 100, c, 100);
        StoneEAnim(52, 0x00040200u);
        f.EffectAt(t += 0.5, 30490u, 20, 102, c, 100);
        f.Frame(t += 0.1, packet: new MechanicEventMapEffect(2, 0x00080004u), native: () => f.Region.MapEffect(2, 0x00080004u));

        // VenomTowers + TailToClaw
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(6, 0x00020001u), native: () => f.Region.MapEffect(6, 0x00020001u));
        t += 0.5;
        f.Change(1, a => a with { Cast = f.Spell(30482u, t, 5.5f) });
        f.Frame(t);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(6, 0x00080004u), native: () => f.Region.MapEffect(6, 0x00080004u));
        f.Effect(t += 5.4, 31244u, 1);
        f.Change(1, a => a with { Cast = null });
        f.Frame(t += 0.1);
        for (var k = 0; k < 7; ++k) f.Effect(t += 0.3, 30484u, 1);

        // Mass/Crunch + SonicHowl + RubyGlow 6 (9 magic stones -> recolor) + SonicShatter
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        BossCast(30496u, 5f);
        BossCast(30451u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        BossCast(30461u, 4f);
        for (ulong s = 50; s < 59; ++s) StoneEAnim(s, 0x00010002u);
        BossCast(31202u, 5f);
        StoneEAnim(50, 0x00100020u);
        f.EffectAt(t += 0.2, 31203u, 20, 102, c, 100);
        for (ulong s = 51; s < 59; ++s) StoneEAnim(s, 0x00040400u);
        BossCast(30491u, 6f, pt: c + new Vector3(-10f, 0f, -10f));
        f.EffectAt(t += 1.0, 30492u, 1, 100, c, 100);
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        BossCast(30496u, 5f);
        BossCast(30486u, 5f);
        f.EffectAt(t += 0.5, 30488u, 20, 100, c, 100);
        t += 0.5; f.Change(21, a => a with { Cast = f.Spell(30489u, t, 3f, point: c) }); f.Frame(t);
        t += 3.1; f.Change(21, a => a with { Cast = null }); f.EffectAt(t += 0.1, 30489u, 21, 100, c, 100);
        f.EffectAt(t += 0.5, 30490u, 20, 102, c, 100);
        BossCast(30478u, 6f);
        for (var k = 0; k < 8; ++k) f.Effect(t += 0.3, k == 0 ? 30479u : k < 7 ? 30480u : 30481u, 1);
        BossCast(30493u, 5f);
        f.EffectAt(t += 0.5, 30494u, 20, 100, c, 100);
        BossCast(30794u, 5f);
        f.EffectAt(t += 0.3, 30495u, 1, 100, c, 100);
        BossCast(30497u, 5f);
        for (var k = 0; k < 4; ++k) f.Effect(t += 0.5, 30498u, 1);
    }
}
