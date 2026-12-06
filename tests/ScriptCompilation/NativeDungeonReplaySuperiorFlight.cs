using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunSuperiorFlightReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const string ID = "masterplayer.alliance.superiorflightunits";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object? Read(object obj, string key)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(key, FLAGS) is { } p) return p.GetValue(obj);
                if (type.GetField(key, FLAGS) is { } f) return f.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, key);
        }
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Aoes() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena")
            && !((string)Read(p, "Id")!).Contains("/superior/enemy/")
            && !((string)Read(p, "Id")!).Contains("/superior/priority/")).ToArray();
        var definition = assembly.GetType("MasterPlayer.Mechanics.Bozja.SuperiorFlightCatalog")!
            .GetField("Definition", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var center = (Vector3)Read(definition, "Center")!;
        object Boss(bool combat = true, bool dead = false, ulong actor = 1, uint oid = 0x2E10)
            => Actor(actor, oid, center, subKind: 5, combat: combat, dead: dead, objectIndex: (ushort)(actor * 2), isEnemy: true);
        object Player(ulong actor = 100, Vector3? point = null, uint protocol = 0, ulong target = 0)
            => Actor(actor, 0, point ?? center + Vector3.UnitX * (actor == 100 ? 15 : 25), subKind: 4,
                stackedStatus: protocol, targetId: target);
        object Npc(uint action = 0, double at = 1, ulong actor = 20, Vector3? point = null, ulong target = 100)
            => Actor(actor, 0x233C, point ?? center, subKind: 5, cast: action == 0 ? null : Cast(action, 5.2f, point ?? center, .47f, target, at));
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(917, at, actors, full, removed, party:
                [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }, new { Slot = 2, EntityId = 102UL }]);
        string HighWorld(double at, IEnumerable<object> actors, bool full = false)
            => Frame(917, at, actors, full, party:
                [new { Slot = 0, EntityId = 100UL }, new { Slot = 24, EntityId = 101UL }, new { Slot = 2, EntityId = 102UL }]);
        string Effect(double at, uint action, ulong target = 0, ulong source = 20) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, MainTargetId = target, ActionId = action, ActionType = 1,
                TargetPosition = Pose(center), Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 100000) + action },
        });
        string Icon(double at, ulong actor) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 999UL, MarkerId = 23, Timestamp = Start.AddSeconds(at) },
        });
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at, bool shieldDiagnostic = false)
        {
            controller.Seek(at);
            var error = (string)manager.ErrorMessage;
            var expectedError = shieldDiagnostic
                ? error.StartsWith("ShieldProtocol source alliance slot out of range: 24", StringComparison.Ordinal)
                : error == "";
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && expectedError,
                "SuperiorFlight actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release(bool clearShieldDiagnostic = false)
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "SuperiorFlight replay never executes facing target ACR");
            stop();
            Check(Read(model, "SuperiorBeta") == null && Read(model, "SuperiorChi") == null
                && Items(Read(model, "SuperiorLines")!, "Lines").Length == 0
                && Items(Read(model, "SuperiorBait")!, "Baits").Length == 0
                && Items(Read(model, "SuperiorAoes")!, "Turns").Length == 0,
                "SuperiorFlight stopped production model releases original mechanism references");
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "SuperiorFlight owner releases all outputs");
            if (clearShieldDiagnostic)
            {
                Check(((string)manager.ErrorMessage).StartsWith("ShieldProtocol source alliance slot out of range: 24", StringComparison.Ordinal),
                    "SuperiorFlight expected Shield error was reported through real manager diagnostic");
                // The production manager retains its last log across sessions.
                // Clear only this asserted fixture-owned diagnostic.
                managerObject.GetType().GetProperty("ErrorMessage")!.SetValue(managerObject, "");
            }
        }
        void Solver(Vector3 start)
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
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "SuperiorFlight real solver safe route");
            var last = start;
            foreach (var point in (IEnumerable)result.ExecutablePath) last = (Vector3)Read(point, "Position")!;
            foreach (var area in Items(snapshot, "DangerAreas"))
            {
                dynamic geometry = Read(area, "Geometry")!;
                Check(!(bool)geometry.Contains(last, 0f), "SuperiorFlight solver finishes outside forbidden complement");
            }
        }

        foreach (var (action, count) in new[] { (20401u, 1), (20402u, 1), (20403u, 1), (20408u, 1), (20410u, 1), (20411u, 1), (20421u, 1) })
        {
            load(ID, [Header(917), World(0, [Boss(false), Player(), Player(101), Player(102), Npc(action, 0)], true),
                World(1, [Boss()]), World(2, []), World(7, [Npc()]), World(8, [])]);
            Seek(.3);
            Check(Aoes().Length == 0 && dangers() == 0, "SuperiorFlight precombat does not publish cold cast");
            Seek(2.1);
            Check(Aoes().Length == count && dangers() > 0, "SuperiorFlight actual cold standard " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "SuperiorFlight exact NPC native suppression");
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "SuperiorFlight actual ordinary watched Finish");
            Release();
            Console.WriteLine("PASS native SuperiorFlight actual standard cold watched Finish suppression " + action);
        }

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Npc()], true), Icon(1, 100), Icon(1.1, 100),
            World(2, []), World(3, [Npc(20409, 3)]), World(4, []), World(9, [Npc()]), Effect(10, 20409, 100),
            World(11, [Actor(70, 0x1EAEC8, center + Vector3.UnitX * 15)]), World(12, [])]);
        Seek(2.1);
        Check(Aoes().Length == 2 && dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 0
            && Items(Script(), "PredictedDamage").Length == 0, "SuperiorFlight actual own bait outlines only one inner forbidden polygon no damage");
        Solver(center);
        Seek(3.1); Check(Aoes().Length == 1 && Items(Read(Model(), "SuperiorBait")!, "Baits").Length == 0, "SuperiorFlight cast clears all duplicate icon baits");
        Seek(10.1); Check(Aoes().Length == 1, "SuperiorFlight frozen event prediction survives actual Finish");
        Seek(11.1); Check(Aoes().Length == 1, "SuperiorFlight real ground consumes event prediction and remains");
        Seek(2.1); Check(Aoes().Length == 2 && dangers() == 1, "SuperiorFlight reverse Seek rebuilds old Icon state");
        Release(); Console.WriteLine("PASS native SuperiorFlight actual bait inset solver voidzone ground original owner reverse Seek");

        var left = center + new Vector3(-5, 0, -20);
        var right = center + new Vector3(5, 0, -20);
        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101, left + Vector3.UnitZ * 40), Player(102, right + Vector3.UnitZ * 40),
                Npc(point: left), Npc(actor: 21, point: right)], true),
            Effect(1, 20406, 101), Effect(1.1, 20406, 102, 21), World(2, []), Effect(3, 20405, 101),
            Effect(4, 20405, 102), World(5, [])]);
        Seek(2.1);
        Check(Aoes().Length == 2 && dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 0,
            "SuperiorFlight actual lines draw separately one exact complement no goal union");
        dynamic complement = Read(Items(Snapshot(), "DangerAreas").Single(), "Geometry")!;
        Check((bool)complement.Contains(center, 0f) && !(bool)complement.Contains(center - Vector3.UnitX * 5, 0f),
            "SuperiorFlight actual line overlap dangerous exactly one safe");
        Solver(center + Vector3.UnitX * 15);
        Seek(3.1); Check(Aoes().Length == 1 && dangers() == 1, "SuperiorFlight actual first target Effect keeps other line");
        Seek(4.1); Check(Aoes().Length == 0 && dangers() == 0, "SuperiorFlight actual last line consumed by real Effect");
        Release(); Console.WriteLine("PASS native SuperiorFlight actual line exact one complement overlap solver and real target Effects");

        load(ID, [Header(917), World(0, [Boss(), Boss(actor: 30, oid: 0x2E11), Boss(actor: 31, oid: 0x2E12),
                Player(protocol: 2288, target: 30), Player(101), Npc()], true),
            World(1, [Npc(20413)]), World(2, [Npc()]), Effect(3, 20414), Effect(4, 20414),
            World(5, [Boss(dead: true)]), World(6, [Boss(dead: true, actor: 30, oid: 0x2E11)]),
            World(7, [Boss(dead: true, actor: 31, oid: 0x2E12)]), World(8, [])]);
        Seek(2.1);
        Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Target ") == true
            && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("Raidwide x3") == true
            && (ulong)Read(Script(), "PlannedTargetId")! == 1, "SuperiorFlight actual protocol target and single delayed raidwide");
        Check(Items(Script(), "PredictedDamage").Length == 1, "SuperiorFlight no invented triple damage clock");
        Seek(4.1); Check(Items(Script(), "PredictedDamage").Length == 0 && (int)Read(Model(), "SuperiorRaidwideCasts")! == 2,
            "SuperiorFlight first actual impact clears clock");
        Seek(5.1); Check((bool)Read(Model(), "Active")!, "SuperiorFlight actual primary dead keeps other bosses");
        Seek(7.1); Check(!(bool)Read(Model(), "Active")!, "SuperiorFlight actual final original boss dead completes");
        Release(); Console.WriteLine("PASS native SuperiorFlight actual Shield target raidwide first impact three boss lifecycle replay isolation");

        load(ID, [Header(917), World(0, [Boss(), Player(), Npc()], true), World(1, [Npc(20416), Npc(20393, actor: 21), Npc(20396, actor: 22)]),
            World(2, [Npc(), Npc(actor: 21), Npc(actor: 22)]), World(3, [Npc(21774, 3, actor: 22)]),
            World(4, [Npc(actor: 22)]), Effect(10, 20417), Effect(11, 20417), Effect(12, 20589), Effect(13, 20591), Effect(14, 20592), World(15, [])]);
        Seek(2.1);
        Check(Items(Read(Model(), "SuperiorAoes")!, "Crosses").Length == 2 && Items(Read(Model(), "SuperiorAoes")!, "Turns").Length == 1
            && Items(Read(Model(), "SuperiorAoes")!, "Swipes").Length == 1, "SuperiorFlight actual independent queues survive ordinary Finish");
        Seek(4.1); Check(Items(Read(Model(), "SuperiorAoes")!, "Swipes").Length == 2, "SuperiorFlight actual multiple swipe prefix");
        Seek(12.1); Check(Items(Read(Model(), "SuperiorAoes")!, "Crosses").Length == 0 && Items(Read(Model(), "SuperiorAoes")!, "Turns").Length == 0,
            "SuperiorFlight actual matching cross pops and sharp all clear");
        Seek(14.1); Check(Aoes().Length == 0 && dangers() == 0, "SuperiorFlight actual final swipe Effect releases navigation");
        Release(); Console.WriteLine("PASS native SuperiorFlight actual Cross Sharp Sliding queues sticky risk and separate real Effects");

        load(ID, [Header(917), World(0, [Boss(), Player(), Npc(20393, 0)], true), Director(1, 0x40000005),
            World(1.1, []), Director(2, 0x40000011), World(2.1, []), World(3, [], removed: [1]),
            World(4, [Boss()]), World(5, [])]);
        Seek(.3); Check(Aoes().Length == 1, "SuperiorFlight cold current Sharp queue");
        Seek(1.2); Check(Aoes().Length == 0 && dangers() == 0, "SuperiorFlight Director retires phase");
        Seek(2.2); Check(!(bool)Read(Model(), "Active")!, "SuperiorFlight unlock cannot revive retired primary");
        Seek(4.1); Check((bool)Read(Model(), "Active")! && Aoes().Length == 1, "SuperiorFlight fresh primary cold replays current cast exactly once");
        Release(); Console.WriteLine("PASS native SuperiorFlight actual Director retired unlock fresh Load no duplicate queue");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Npc()], true), Icon(.5, 101), World(1, []), World(2, [])]);
        Seek(1.1);
        var marker = previews().Single(p => ((string)Read(p, "Id")!).Contains("/superior/priority/"));
        Check((Vector4?)Read(marker, "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f, "SuperiorFlight original bait target Interesting gray point");
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var registry = Read(plugin, "AoeVisibility")!;
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [center, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!.Invoke((object)runtime.Registry, [circle, binding])!;
        registry.GetType().GetMethod("AddPreview")!.Invoke(registry, ["superior-other/shape",
            Read(marker, "Geometry"), false, 0f, "superior-other", "other", false, 1f, false, null, null]);
        manager.SetScriptEnabled(ID, false);
        Check(dangers() == 1 && previews().Length == 1 && (string)Read(previews().Single(), "Id")! == "superior-other/shape",
            "SuperiorFlight disable preserves unrelated owner danger and preview");
        registry.GetType().GetMethod("RemovePreviews")!.Invoke(registry, ["superior-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0, "SuperiorFlight independent owner releases own outputs");
        stop(); manager.SetScriptEnabled(ID, true);
        Console.WriteLine("PASS native SuperiorFlight actual Interesting marker independent owner disable teardown");

        load(ID, [Header(917), HighWorld(0, [Boss(false), Player(), Player(101, protocol: 2288), Player(102), Npc(20393, 0)], true),
            HighWorld(1, [Boss()]), HighWorld(2, []), HighWorld(3, [])]);
        Seek(2.1, shieldDiagnostic: true);
        Check(Read(Model(), "Primary") == null && !(bool)Read(Model(), "Active")!
            && Read(Model(), "SuperiorLoadError") != null && Read(Model(), "SequenceError") == null
            && Aoes().Length == 0 && dangers() == 0 && Items(Script(), "pendingEvents").Length == 0
            && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("ShieldProtocol") == true,
            "SuperiorFlight actual cold high-slot Shield isolated unload diagnostic no later Sharp activation");
        Seek(3.1, shieldDiagnostic: true); Check(Read(Model(), "Primary") == null, "SuperiorFlight actual cold failed original stays retired");
        Release(clearShieldDiagnostic: true); Console.WriteLine("PASS native SuperiorFlight actual cold Shield failure retires module retains diagnostic script alive");

        load(ID, [Header(917), HighWorld(0, [Boss(), Player(), Player(101), Player(102), Npc(20393, 0)], true),
            HighWorld(1, []), HighWorld(3, []), World(4, []), World(5, [])]);
        Seek(1.1);
        Check(Read(Model(), "SequenceError") == null && (bool)Read(Model(), "Active")!,
            "SuperiorFlight fresh hot scenario starts active without inherited cold module error");
        // Playback intentionally updates after every recorded event. Dispatch
        // through the real router without intervening updates to construct a
        // single Framework packet batch and verify its successful prefix retry.
        var routerEntry = Items(controllerObject, "_routers").Single(r => (string)Read(r, "Item1")! == ID);
        var router = Read(routerEntry, "Item2")!;
        void RaiseEffect(uint action)
        {
            using var json = JsonDocument.Parse(Effect(1.1, action));
            var effect = JsonSerializer.Deserialize(json.RootElement.GetProperty("data").GetRawText(),
                assembly.GetType("MasterPlayer.Scripting.NativeActionEffectEvent")!)!;
            router.GetType().GetMethod("Raise")!.Invoke(router, [effect]);
        }
        void UpdateBatch() => managerObject.GetType().GetMethod("UpdateReplayScripts", FLAGS)!.Invoke(managerObject, [0f]);
        RaiseEffect(20414);
        router.GetType().GetMethod("Raise")!.Invoke(router,
            [new LogSystemTetherEvent { SourceId = 101, TargetId = 1, TetherId = 7, Timestamp = Start.AddSeconds(1.1) }]);
        RaiseEffect(20589);
        Check(Items(Script(), "pendingEvents").Length == 3, "SuperiorFlight real router accumulated all three packets before Framework update");
        UpdateBatch();
        Check((bool)Read(Model(), "Active")! && Read(Model(), "SequenceError") != null
            && Items(Read(Model(), "SuperiorAoes")!, "Turns").Length == 1
            && Items(Script(), "pendingEvents").Length == 3 && Aoes().Length == 0 && dangers() == 0,
            $"SuperiorFlight actual hot failure withdraws entire frame keeps script model and exact pending batch: active={Read(Model(), "Active")} error={Read(Model(), "SequenceError")} turns={Items(Read(Model(), "SuperiorAoes")!, "Turns").Length} pending={Items(Script(), "pendingEvents").Length} aoes={Aoes().Length} dangers={dangers()}");
        var failedPrefix = (int)Read(Model(), "SuperiorRaidwideCasts")!;
        UpdateBatch();
        Check((int)Read(Model(), "SuperiorRaidwideCasts")! == failedPrefix + 1 && Items(Script(), "pendingEvents").Length == 3,
            "SuperiorFlight actual retry consumes successful prefix again without clearing later queue");
        controller.Play(); controller.Update(3f); controller.Pause();
        Check(Read(Model(), "SequenceError") == null && Items(Script(), "pendingEvents").Length == 0
            && Items(Read(Model(), "SuperiorAoes")!, "Turns").Length == 0 && (bool)Read(Model(), "Active")!
            && (int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID),
            "SuperiorFlight actual valid Party commits then unlocks complete batch and later Sharp clear");
        Release(clearShieldDiagnostic: true); Console.WriteLine("PASS native SuperiorFlight actual hot Shield retained batch prefix retry and valid input recovery");
    }
}
