using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunHeavyFlightReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.heavyartillery905p";
        const string NAME = "905P：装备重型陆战装置";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(200, 0, -100);
        var point = center + Vector3.UnitX * 15;
        object? Read(object obj, string name)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(name, FLAGS) is { } property) return property.GetValue(obj);
                if (type.GetField(name, FLAGS) is { } field) return field.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, name);
        }
        object[] Items(object obj, string name) => ((IEnumerable)Read(obj, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object State() => Read(Model(), "HeavyFlight")!;
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Aoes() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena")
            && !((string)Read(p, "Id")!).Contains("/heavyflight/")).ToArray();
        object[] Markers(string kind) => previews().Where(p => ((string)Read(p, "Id")!).Contains("/heavyflight/" + kind)).ToArray();
        object Boss(bool combat = true, bool dead = false) => Actor(1, 0x2E6A, center, subKind: 5, combat: combat, dead: dead);
        object Player(ulong id = 100, Vector3? position = null, bool dead = false)
            => Actor(id, 0, position ?? point + Vector3.UnitZ * (id == 100 ? 0 : 10), subKind: 4, dead: dead);
        object Helper(ulong id = 20, uint action = 0, double at = 1, Vector3? location = null)
            => Actor(id, 0x233C, location ?? point, subKind: 5,
                cast: action == 0 ? null : Cast(action, 5.2f, location ?? point, .47f, 100, at));
        object Feature(ulong id = 30, Vector3? position = null) => Actor(id, 0x1EA1A1, position ?? point, subKind: 5);
        object Energy(ulong id = 32, Vector3? position = null) => Actor(id, 0x2E6C, position ?? point, subKind: 5);
        object Tower() => Actor(31, 0x1EB055, point, subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(917, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Event(double at, string kind, string type, object data)
            => JsonSerializer.Serialize(new { t = at, kind, type, data });
        string Anim(double at, uint state, ulong actor = 30) => Event(at, "EObjAnimation",
            "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            new { SourceId = actor, Param1 = (ushort)(state >> 16), Param2 = (ushort)state, Timestamp = Start.AddSeconds(at) });
        string Timeline(double at, ushort timeline, ulong actor = 32) => Event(at, "PlayActionTimeline",
            "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            new { SourceId = actor, TimelineId = timeline, Timestamp = Start.AddSeconds(at) });
        string Icon(double at, uint icon, ulong actor = 100, ulong target = 101) => Event(at, "TargetIcon",
            "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            new { SourceId = actor, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) });
        string Effect(double at, uint action, ulong actor = 20) => Event(at, "ActionEffect",
            "MasterPlayer.Scripting.NativeActionEffectEvent",
            new { SourceId = actor, ActionId = action, ActionType = 1, MainTargetId = 999UL, Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 1000) });
        string Director(double at, uint command = 0x40000005) => Event(at, "DirectorUpdate", "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            new { Command = command, Timestamp = Start.AddSeconds(at) });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "HeavyFlight actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "HeavyFlight replay facing target ACR never executed");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "HeavyFlight owner releases every output");
        }
        void Solve(Vector3 start)
        {
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            var snapshot = Snapshot();
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "HeavyFlight real solver obtains safe route");
            dynamic boundary = Read(snapshot, "ArenaBoundary")!;
            var last = start;
            foreach (var step in (IEnumerable)result.ExecutablePath)
            {
                var next = (Vector3)Read(step, "Position")!;
                for (var i = 0; i <= 24; ++i)
                    Check((bool)boundary.Contains(Vector3.Lerp(last, next, i / 24f), 0f), "HeavyFlight solver path avoids donut hole");
                last = next;
            }
            foreach (var area in Items(snapshot, "DangerAreas"))
                Check(!(bool)((dynamic)Read(area, "Geometry")!).Contains(last, 0f), "HeavyFlight solver endpoint clear of published danger");
        }

        foreach (var action in new[] { 20486u, 20476u, 20464u, 20465u })
        {
            load(ID, [Header(917), World(0, [Boss(false), Player(), Player(101), Helper(action: action, at: 0)], true),
                World(1, [Boss()]), World(2, []), World(7, [Helper()]), World(8, [])]);
            Seek(.3); Check(Aoes().Length == 0 && Markers("enemy").Length == 1, "HeavyFlight precombat enemy and arena only");
            Seek(2.1);
            Check(Aoes().Length == (action == 20486 ? 0 : 1), "HeavyFlight cold standard outputs " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }), "HeavyFlight NPC-only generic suppression");
            if (action == 20476) Solve(point);
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "HeavyFlight ordinary watched Finish clears standard");
            Release();
            Console.WriteLine("PASS native HeavyFlight actual standard cold raw watched Finish suppression " + action);
        }

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), Feature()], true),
            Anim(1, 0x00100020), Anim(1.1, 0x00800100), World(1.2, [Feature(33, center + Vector3.UnitZ * 20)]),
            Anim(1.3, 0x00800100, 33), World(1.4, [Feature(34, center - Vector3.UnitX * 20)]), Anim(1.5, 0x00800100, 34),
            .. Enumerable.Range(0, 18).Select(i => Effect(2 + .01 * i, 20470)),
            .. Enumerable.Range(0, 45).Select(i => Effect(3 + .01 * i, 20615)),
            World(4, [])]);
        Seek(1.6);
        // The first three-item query promotes A1/A2 before later appends sort
        // them into later waves. A1 remains risky after becoming item four.
        Check(Aoes().Length == 7 && dangers() == 5 && Items(State(), "Upper").Length == 9,
            $"HeavyFlight actual three upper waves hidden/risky and lower previews={Aoes().Length} dangers={dangers()} lower={Items(State(), "Lower").Length} upper={Items(State(), "Upper").Length}");
        Seek(2.3); Check(Items(State(), "Lower").Length == 0 && dangers() == 6, "HeavyFlight eighteenth Effect promotes all upper including hidden");
        var sectors = Items(Snapshot(), "DangerAreas").Where(a => Read(a, "Geometry")!.GetType().Name == "HeavyFlightSectorGeometry").ToArray();
        Check(sectors.Length == 3, "HeavyFlight real registry exact ring-sector geometries");
        Seek(3.5); Check(Aoes().Length == 0 && dangers() == 0, "HeavyFlight forty fifth Effect empties upper");
        Seek(1.6); Check(Aoes().Length == 7, "HeavyFlight inverse Seek rebuilds exact queues");
        manager.SetMechanismEnabled(ID, NAME, false); Seek(1.7);
        Check(previews().Length == 0 && dangers() == 0, "HeavyFlight mechanism switch removes every output");
        manager.SetMechanismEnabled(ID, NAME, true); Seek(1.6);
        Check(Aoes().Length == 7, "HeavyFlight mechanism switch restores reconstructed output");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual animation upper hidden promotion exact registry inverse Seek switch");

        var sectorStart = center + Vector3.UnitZ * 22;
        load(ID, [Header(917), World(0, [Boss(), Player(position: sectorStart), Player(101), Helper(),
                Feature(position: center + Vector3.UnitZ * 20)], true),
            Anim(1, 0x00800100), Anim(1.1, 0x00800100), Anim(1.2, 0x00800100),
            .. Enumerable.Range(0, 15).Select(i => Effect(2 + .01 * i, 20471)), World(11, []), World(12, [])]);
        Seek(11.1);
        Check(dangers() == 6 && Items(Snapshot(), "DangerAreas").All(a => Read(a, "Geometry")!.GetType().Name == "HeavyFlightSectorGeometry"),
            "HeavyFlight real solver fixture six ring sectors after first wave FIFO");
        Solve(sectorStart);
        Release();
        Console.WriteLine("PASS native HeavyFlight actual ring sector source SDF real solver escape avoids arena hole");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper()], true),
            World(1, [Helper(action: 20479)]), World(2, [Helper()]),
            World(3, [Helper(action: 20479, at: 3)]), World(4, [Helper()]),
            World(5, [Helper(action: 20479, at: 5)]), World(6, [Helper()]),
            Effect(7, 20478), Effect(8, 20480), Effect(9, 20478), Effect(10, 20480), World(11, [])]);
        Seek(6.1); Check(Aoes().Length == 4 && dangers() == 4, "HeavyFlight third Start adds donut ordinary Finish preserves all");
        Seek(8.1); Check(Aoes().Length == 2, "HeavyFlight mixed actual Effects global FIFO");
        Seek(10.1); Check(Aoes().Length == 0 && dangers() == 0, "HeavyFlight final actual Effects clear");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual Impact third append donut Finish retention FIFO");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), Energy()], true),
            Timeline(1, 0x11D2), Timeline(1.1, 0x11D2), Timeline(2, 0x11E7), World(3, [], removed: [32]),
            World(4, [Energy(position: point + Vector3.UnitZ * 3)]), Effect(5, 20474, 32),
            Timeline(6, 0x11D2), Effect(7, 20474, 32), World(8, [])]);
        Seek(.2); Check(Aoes().Length == 0, "HeavyFlight no Created Energy recovery");
        Seek(1.2); Check(Aoes().Length == 2 && dangers() > 0, "HeavyFlight real Timeline duplicates both visible and planned");
        Seek(2.1); Check(Aoes().Length == 1, "HeavyFlight Timeline end removes first reference");
        Seek(5.1); Check(Aoes().Length == 1 && (bool)Read(Items(Model(), "HeavyEnergy")[0], "Destroyed")!, "HeavyFlight new same ID Effect preserves destroyed old original");
        Seek(6.1); Check(Aoes().Length == 2, "HeavyFlight old and new Energy generations coexist");
        Seek(7.1); Check(Aoes().Length == 1, "HeavyFlight new Effect removes only current original");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual Timeline routing duplicates original Actor destruction generation isolation");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), Tower()], true),
            Anim(1, 0x00010002, 31), World(2, [Player(101, point)]), World(3, [Player(101, point, dead: true)]),
            Effect(4, 20469), Effect(5, 20468), World(6, [])]);
        Seek(1.1);
        Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Too few") == true && dangers() == 0, "HeavyFlight real 3/1 one soaker no invented tower movement");
        Check(Aoes().Length == 1 && (bool)Read(Aoes()[0], "OutlineOnly")!, "HeavyFlight single green tower outline");
        Seek(2.1); Check(dangers() == 1 && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("Too few") == true,
            "HeavyFlight 3/1 two soakers TooFew and avoid");
        Seek(3.1); Check(dangers() == 0, "HeavyFlight current dead member excluded from count");
        Seek(4.1); Check(Aoes().Length == 1, "HeavyFlight wrong failure action preserves tower");
        Seek(5.1); Check(Aoes().Length == 0, "HeavyFlight actual correct Effect clears tower");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual ChemicalBurn contradictory thresholds dynamic death outline navigation");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper()], true),
            Icon(1, 230), Icon(1.1, 172, 101, 100), Icon(1.2, 230, 101, 999),
            Effect(2, 20484), Effect(3, 20482), World(4, [Player(101, dead: true)]), World(5, [])]);
        Seek(1.3);
        Check(Items(Model(), "SeekerBaits").Length == 3 && Markers("priority").Length == 1, "HeavyFlight two distinct icon components and Interesting marker");
        Check(((string?)Read(Script(), "PredictedDamageText")) != null, "HeavyFlight both icon damage diagnostics published");
        Seek(2.1); Check(Items(Model(), "SeekerBaits").Length == 2, "HeavyFlight voltage consumes its own FIFO");
        Seek(3.1); Check(Items(Model(), "SeekerBaits").Length == 1, "HeavyFlight laser consumes its own FIFO");
        Seek(4.1); Check(Items(Model(), "SeekerBaits").Length == 0, "HeavyFlight dead target removed by Update");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual independent icons fallback priority damage real Effect Dead removal");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), Energy(), Feature()], true),
            Timeline(1, 0x11D2), Anim(1.1, 0x00100020), Director(2), Director(2.5, 0x40000011), World(3, []),
            World(4, [], removed: [1]), World(5, [Boss()]), Timeline(6, 0x11D2), World(7, [])]);
        Seek(1.2); Check(Aoes().Length == 2, "HeavyFlight lifecycle fixture live outputs");
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0, "HeavyFlight Director retires old owner model");
        Seek(5.1); Check(Aoes().Length == 0 && Items(Model(), "HeavyEnergy").Length == 0, "HeavyFlight new primary cold load recovers no history");
        Seek(6.1); Check(Aoes().Length == 1, "HeavyFlight fresh load handles new Timeline");
        Release();
        Console.WriteLine("PASS native HeavyFlight actual Director retired primary fresh Load no cold history replay isolation");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper()], true), Icon(1, 230), World(2, [])]);
        Seek(1.1);
        var marker = Markers("priority").Single();
        Check((Vector4?)Read(marker, "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f, "HeavyFlight Interesting MP point marker exact color");
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var registry = Read(plugin, "AoeVisibility")!;
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [point, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!.Invoke((object)runtime.Registry, [circle, binding])!;
        registry.GetType().GetMethod("AddPreview")!.Invoke(registry,
            ["heavyflight-other/shape", Read(marker, "Geometry"), false, 0f, "heavyflight-other", "other", false, 1f, false, null, null]);
        manager.SetScriptEnabled(ID, false);
        Check(dangers() == 1 && previews().Length == 1 && (string)Read(previews().Single(), "Id")! == "heavyflight-other/shape",
            "HeavyFlight teardown preserves unrelated owner navigation and preview");
        registry.GetType().GetMethod("RemovePreviews")!.Invoke(registry, ["heavyflight-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0, "HeavyFlight unrelated owner independently releases output");
        stop(); manager.SetScriptEnabled(ID, true);
        Console.WriteLine("PASS native HeavyFlight actual priority marker shared preview independent owner teardown");
    }
}
