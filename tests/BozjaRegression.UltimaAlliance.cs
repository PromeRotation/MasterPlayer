using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunUltimaAlliance(Action<string, Action> run)
    {
        foreach (var definition in UltimaAllianceCatalog.Definitions)
        {
            run($"Ultima source {definition.Key} actual final component order client square lifecycle", () => UltimaManifest(definition));
            foreach (var rule in definition.Rules.Where(r => r.Component is not ("TimeEruption" or "Cataclysm")))
                run($"Ultima source {definition.Key} standard {rule.Component} hot cold duplicate raw Finish",
                    () => AllianceStandard(definition, rule, rule.Actions.Single()));
            run($"Ultima source {definition.Key} original Spread reference high Party slot priority",
                () => UltimaSpread(definition));
        }
        var p1 = UltimaAllianceCatalog.Definitions[0];
        var p2 = UltimaAllianceCatalog.Definitions[1];
        run("Ultima source TimeEruption strict unsorted prefix nine ten sorting unrelated hidden Finish", () => RidoranaTimeWindow(p1));
        run("Ultima source TimeEruption cold ten casters current snapshots only", () => RidoranaColdTimeWindow(p1));
        run("Ultima source Cataclysm slot59 cold raw target cast expiry dead query", () => OzmaBombStates(p2));
        run("Ultima source Cataclysm cold Pet restore hot Pet Lose ignored", () => OzmaBombPet(p2));
        run("Ultima source Cataclysm old Party commit Gain Lose slot history", () => OzmaBombSlots(p2));
        run("Ultima source Cataclysm physical60 duplicate last Gain expiry delta and unconditional Lose", UltimaBombPhysical);
        run("Ultima source Cataclysm Party64 independent slot history current identity", UltimaBombParty);
        run("Ultima source Cataclysm 1000s hint window independent AI previous NaN self comparison", UltimaBombWindow);
        run("Ultima source Cataclysm Director distance HP0 Clear releases original Actor references", UltimaBombRelease);
        run("Ultima source P2 repeated activation replaces HolyIV instances cold simultaneous cast order", UltimaColdOrder);
        run("Ultima source P1 separate ExtremeEdge lists unrelated watched Finish does not cross consume", UltimaEdgeLists);
        var redemption = p2.Rules[0];
        run("Ultima source Redemption raw original caster multiple clocks", () => AlliancePilotDamage(p2, redemption));
    }

    private static void UltimaManifest(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition); f.Frame(0);
        Check(f.Native.HasUltimaDrawing && !f.Native.Active, "Ultima Primary precombat drawing");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(636)?.TerritoryType.RowId == 826
            && Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7909)?.Singular.ToString() == definition.Name,
            "Ultima client identity");
        foreach (var action in definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0,
                "Ultima real consumed action extra0 " + action);
        Check(Service.LuminaRow<Lumina.Excel.Sheets.Status>(1072) != null, "Ultima status1072 exists");
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Source!.Components.Count() == (definition == UltimaAllianceCatalog.Definitions[0] ? 13 : 11)
            && f.Source.Components.Select(c => c.GetType().Name).SequenceEqual(definition.Rules.Select(r => r.Component)),
            "Ultima final source order after repeated ActivateComponent");
        for (var i = 0; i < 1000; ++i)
        {
            var point = f.Center + new Vector3(-40 + i * .137f, 0, -39 + i * .0731f);
            Check(f.Source.Arena.InBounds(new(point.X, point.Z)) == f.Native.Arena.Contains(point, 0)
                && f.Source.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3() == f.Native.RidoranaMarkerPoint(point),
                "Ultima exact zero-rotation square clamp and bounds");
        }
        f.Frame(12000);
        Check(f.Native.Active, "Ultima WIP trivial has no timeout");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(12001);
        Check(f.Native.Completed && !f.Native.HasUltimaDrawing, "Ultima default HP0 completion");
    }

    private static void UltimaSpread(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        f.Party.Add(new(63, "", 300));
        f.Actors.Add(Cll1Fixture.Actor(300, 0, f.Center + Vector3.UnitX * 40) with { Kind = 1, SubKind = 4 });
        f.Frame(.1);
        f.Change(20, a => a with { Cast = f.Spell(14491, 1, target: 300) }); f.Frame(1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(14491, 1, target: 300) }); f.Frame(1);
        Check(f.Native.OrbonnePriorityPlayers(f.NativeViewer).Single().Slot == 63
            && f.Native.Casts.Count == 2 && f.Native.DamageForHost(f.NativeViewer).Length == 0,
            "Ultima duplicate original high slot Danger with no damage prediction");
        var old = f.Actors.Single(a => a.Id == 300); f.Actors.Remove(old); f.Frame(2); f.Actors.Add(old); f.Frame(3);
        Check(!f.Native.OrbonnePriorityPlayers(f.NativeViewer).Any(), "Ultima replacement does not inherit target reference");
        var component = f.Source!.Components.OfType<SpreadFromCastTargets>().Single();
        for (var remaining = 1; remaining >= 0; --remaining)
        {
            component.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 14491), TargetID = 300 });
            f.Native.Finish(f.NativeViewer, f.Spell(14491, target: 300)); f.Compare();
            Check(f.Native.Casts.Count == remaining, "Ultima third caster TargetID Finish consumes first original target only");
        }
    }

    private static StayMove UltimaStay(CastrumFixture f) => f.Source!.Components.OfType<StayMove>().Single();

    private static void UltimaBombPhysical()
    {
        using var f = new CastrumFixture(false, alliance: UltimaAllianceCatalog.Definitions[1]);
        var first = new ReplayStatus(1072, 0, 1, START.AddSeconds(10)) { SlotIndex = 0 };
        var last = first with { ExpiresAt = START.AddSeconds(20), SlotIndex = 59 };
        f.Change(100, a => a with { Statuses = [first, last] }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        void State(DateTime expected)
        {
            Check(UltimaStay(f).PlayerStates[0].Activation == expected && f.Native.OzmaBomb[0] == expected,
                $"Ultima exact cached Activation expected={expected:O} source={UltimaStay(f).PlayerStates[0].Activation:O} native={f.Native.OzmaBomb[0]:O}");
        }
        State(last.ExpiresAt);
        last = last with { ExpiresAt = last.ExpiresAt.AddSeconds(1) };
        f.Change(100, a => a with { Statuses = [first, last] }); f.Frame(2); State(START.AddSeconds(20));
        last = last with { ExpiresAt = last.ExpiresAt.AddSeconds(1.00001) };
        f.Change(100, a => a with { Statuses = [first, last] }); f.Frame(3);
        State(START.AddSeconds(3).AddSeconds((float)(last.ExpiresAt - START.AddSeconds(3)).TotalSeconds));
        f.Change(100, a => a with { Statuses = [first] }); f.Frame(4); State(default);
        Check(f.NativeViewer.Statuses[0] != null, "Ultima other physical1072 retained after unconditional Lose");
        first = first with { Param = 1 };
        f.Change(100, a => a with { Statuses = [first] }); f.Frame(5); State(first.ExpiresAt);
        first = first with { SourceId = 2 };
        f.Change(100, a => a with { Statuses = [first] }); f.Frame(6); State(first.ExpiresAt);
    }

    private static void UltimaBombParty()
    {
        using var f = new CastrumFixture(false, alliance: UltimaAllianceCatalog.Definitions[1]);
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(300 + slot);
            f.Party.Add(new(slot, "", id));
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center) with { Kind = 1, SubKind = 4,
                Statuses = [new(1072, 0, 1, START.AddSeconds(slot)) { SlotIndex = 59 }] });
        }
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        foreach (var slot in new[] { 8, 23, 24, 63 })
            Check(UltimaStay(f).PlayerStates[slot].Activation == f.Native.OzmaBomb[slot]
                && f.Native.OzmaBomb[slot] == START.AddSeconds(slot), "Ultima cold true Party slot " + slot);
        f.Party.RemoveAll(p => p.Slot == 63); f.Party.Add(new(63, "", 101)); f.Frame(2);
        Check(f.Native.OzmaBomb[63] == START.AddSeconds(63), "Ultima Party replacement inherits slot history");
        f.Actors.RemoveAll(a => a.Id == 363); f.Frame(3);
        Check(f.Native.OzmaBomb[63] == START.AddSeconds(63), "Ultima departed Actor Lose no longer has a Party slot");
        Check(UltimaStay(f).PlayerStates[63].Activation == f.Native.OzmaBomb[63], "Ultima source slot remains exact");
    }

    private static void UltimaBombWindow()
    {
        using var f = new CastrumFixture(alliance: UltimaAllianceCatalog.Definitions[1]); f.Frame(0);
        var status = new ReplayStatus(1072, 0, 1, START.AddSeconds(1002)) { SlotIndex = 59 };
        f.Change(100, a => a with { Statuses = [status] }); f.Frame(1);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!")
            && f.Native.OzmaSpecialMode(f.NativeViewer)?.Activation == status.ExpiresAt, "Ultima AI independent from >1000s display window");
        f.Frame(2);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!"), "Ultima inclusive 1000s boundary");
        // Supply a real changed Feed snapshot, so its committed position and the
        // Actor agree when the following BeginFrame samples the old position.
        f.Change(100, a => a with { Position = new(float.NaN, 0, f.Center.Z) }); f.Frame(3);
        f.Change(100, a => a with { Position = f.Center }); f.Frame(4);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!" && h.Risky), "Ultima previous NaN self comparison");
        f.Frame(5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stop everything!" && !h.Risky), "Ultima following finite previous position");
    }

    private static void UltimaBombRelease()
    {
        foreach (var mode in new[] { "director", "distance", "hp0", "clear" })
        {
            using var f = new CastrumFixture(alliance: UltimaAllianceCatalog.Definitions[1]);
            f.Change(100, a => a with { Statuses = [new(1072, 0, 1, START.AddSeconds(10)) { SlotIndex = 59 }] }); f.Frame(0);
            Check(f.Native.OzmaBomb[0] != default, "Ultima pre-release real bomb");
            if (mode == "director")
                f.Frame(1, packet: new MechanicEventDirectorUpdate(0, 0x40000005, 0, 0, 0, 0), native: () => f.Region.Director(0x40000005));
            else if (mode == "distance")
            {
                f.Change(1, a => a with { InCombat = false, Hp = 0 });
                f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 600 }); f.Frame(1);
            }
            else if (mode == "hp0") { f.Change(1, a => a with { Hp = 0 }); f.Frame(1); }
            else f.Native.Clear();
            if (mode != "clear") f.Frame(2);
            Check(f.Native.OzmaBomb.All(t => t == default)
                && ((System.Collections.IDictionary)typeof(BozjaEncounter).GetField("ozmaPrevious", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(f.Native)!).Count == 0, "Ultima release cached states and original Actor references " + mode);
        }
    }

    private static void UltimaColdOrder()
    {
        using var f = new CastrumFixture(false, alliance: UltimaAllianceCatalog.Definitions[1]);
        var actions = new uint[] { 14507, 14490, 14491, 14509 };
        for (var i = 0; i < actions.Length; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                with { Cast = f.Spell(actions[i], target: 101) });
        f.Frame(0); f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Source!.Components.Count() == 11 && f.Native.Casts.Count == 4
            && f.Native.Casts.Select(c => c.Rule.Component).SequenceEqual(new[] { "Holy", "HolyIVBait", "HolyIVSpread", "Plummet" }),
            "Ultima cold replay final replacement order without stale HolyIV instance queues");
    }

    private static void UltimaEdgeLists()
    {
        using var f = new CastrumFixture(alliance: UltimaAllianceCatalog.Definitions[0]); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(14554, 1) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(14555, 1) }); f.Frame(1);
        foreach (var component in f.Source!.Components)
            component.OnCastFinished(f.Session.World.Actors.Find(20)!, new() { Action = new(ActionType.Spell, 14555) });
        f.Native.Finish(f.Native.Actors[20], f.Spell(14555)); f.Compare();
        Check(f.Native.Casts.Count == 2, "Ultima distinct ExtremeEdge watched AIDs remain independent");
    }
}
