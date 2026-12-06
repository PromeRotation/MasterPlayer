using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunKnaveReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.knaveofhearts";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(-800, 0, -724.40625f);
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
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
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string PreviewId(object obj) => (string)Read(obj, "Id")!;
        object[] Aoes() => previews().Where(p => !PreviewId(p).EndsWith("bozja/arena") && !PreviewId(p).Contains("/knave/")).ToArray();
        object[] Blocks() => previews().Where(p => PreviewId(p).Contains("/knave/safewall/")).ToArray();
        object[] Markers() => previews().Where(p => PreviewId(p).Contains("/knave/priority/")).ToArray();
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object Boss(bool combat = true, bool dead = false, ulong id = 1, Vector3? position = null)
            => Actor(id, 0x31B8, position ?? center, subKind: 5, combat: combat, dead: dead);
        object Player(Vector3? position = null, ulong id = 100, bool immune = false, bool dead = false, bool targetable = true)
            => Actor(id, 0, position ?? center, subKind: 4, dead: dead, targetable: targetable,
                stackedStatus: immune ? 160u : 0, statusExpiresAt: Start.AddSeconds(10));
        object Helper(uint action = 0, double at = 1, Vector3? point = null, float rotation = 0, ulong id = 20, ulong target = 100)
            => Actor(id, 0x233C, point ?? center, subKind: 5,
                cast: action == 0 ? null : Cast(action, 5.2f, point ?? center, rotation, target, at));
        object Energy(ulong id = 50, Vector3? point = null)
            => Actor(id, 0x322E, point ?? center + Vector3.UnitX * 10, rotation: .7f, subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(966, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Event(double at, string kind, string type, object data) => JsonSerializer.Serialize(new { t = at, kind, type, data });
        string Animation(double at, uint state) => Event(at, "EObjAnimation", "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            new { SourceId = 40UL, Param1 = (ushort)(state >> 16), Param2 = (ushort)state, Timestamp = Start.AddSeconds(at) });
        string Effect(double at, uint action, ulong source = 20) => Event(at, "ActionEffect", "MasterPlayer.Scripting.NativeActionEffectEvent",
            new { SourceId = source, ActionId = action, ActionType = 1, Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 1000) });
        string Director(double at, uint command) => Event(at, "DirectorUpdate", "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            new { Command = command, Timestamp = Start.AddSeconds(at) });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Knave actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Knave replay facing target ACR never executed");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "Knave owner releases all outputs");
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
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Knave real solver obtains safe route");
            var end = start;
            foreach (var step in (IEnumerable)result.ExecutablePath) end = (Vector3)Read(step, "Position")!;
            Check((bool)((dynamic)Read(snapshot, "ArenaBoundary")!).Contains(end, 0f), "Knave solver endpoint inside dynamic arena");
            foreach (var area in Items(snapshot, "DangerAreas"))
                Check(!(bool)((dynamic)Read(area, "Geometry")!).Contains(end, 0f), "Knave solver endpoint avoids published danger");
        }

        foreach (var action in new uint[] { 24245, 24774, 24775, 24776, 24229, 24230, 24231, 24243, 24235, 24239, 24240, 24236 })
        {
            load(ID, [Header(966), World(0, [Boss(false), Player(), Player(center + Vector3.UnitX * 20, 101), Helper(action, 0)], true),
                World(1, [Boss()]), World(2, []), World(7, [Helper()]), World(8, [])]);
            Seek(.3);
            Check(Aoes().Length == 0 && previews().Any(p => PreviewId(p).Contains("/knave/enemy")), "Knave precombat arena enemy");
            Seek(2.1);
            Check(Aoes().Length == (action == 24245 ? 0 : 1), "Knave actual cold standard output " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "Knave matching NPC suppression");
            if (action == 24235) Check(Read(Script(), "PredictedDamageText") == null, "Knave Alpha has no damage prediction");
            if (action == 24243) Check(Read(Script(), "PredictedDamageText") != null, "Knave Beta tankbuster diagnostic");
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "Knave ordinary watched Finish clears");
            Release();
            Console.WriteLine("PASS native Knave actual standard cold watched Finish suppression " + action);
        }

        var box = center + Vector3.UnitZ * 18;
        var edge = center + new Vector3(12, 0, -15);
        load(ID, [Header(966), World(0, [Boss(), Player(edge), Helper(),
                Actor(40, 0x1EA1A1, center, subKind: 5)], true),
            World(1, [Helper(24240, 1, box)]), World(1.1, [Helper(point: box)]), Animation(1.2, 0x00010002),
            World(2, [Helper(24241, 2)]), Effect(3, 24241), World(4, []), World(8, [Helper()]), World(9, [])]);
        Seek(1.3);
        Check(!(bool)((dynamic)Read(Snapshot(), "ArenaBoundary")!).Contains(box, 0f), "Knave actual dynamic arena hole");
        Seek(2.1);
        Check(Blocks().Length == 1 && Lines().Length == 1 && dangers() == 1, "Knave actual safe block movement line and constraint");
        Check(Read(Items(Snapshot(), "DangerAreas").Single(), "Geometry")!.GetType().Name == "KnaveLungeGeometry",
            "Knave exact complement reaches real registry");
        Solve(edge);
        Seek(3.1); Check(Lines().Length == 1 && dangers() == 1, "Knave Effect does not consume Lunge");
        Seek(8.1); Check(Lines().Length == 0 && Blocks().Length == 0 && dangers() == 0, "Knave Finish releases Lunge");
        Seek(2.1); Check(Lines().Length == 1 && Blocks().Length == 1, "Knave inverse Seek reconstructs wall snapshot");
        Release();
        Console.WriteLine("PASS native Knave actual dynamic arena safe wall Lunge solver Effect Finish inverse Seek");

        load(ID, [Header(966), World(0, [Boss(), Player(), Helper()], true), World(1, [Energy()]),
            Effect(2, 24244), World(3, [Energy(point: center + Vector3.UnitX * 12)]),
            Effect(4, 24244, 50), World(5, []), World(6, [], removed: [50]), World(7, [Energy()]), World(8, [], removed: [50]), World(9, [])]);
        Seek(1.1); Check(Aoes().Length == 1 && dangers() > 0, "Knave actual Energy capsule and two-clock navigation");
        Seek(3.1); Check(Aoes().Length == 1 && (Vector3)Read(Read(Aoes().Single(), "Geometry")!, "Position")! == center + Vector3.UnitX * 12,
            "Knave Energy original moves unrelated source Effect retained");
        Seek(4.1); Check(Aoes().Length == 0 && dangers() == 0, "Knave original Burst consumes");
        Seek(7.1); Check(Aoes().Length == 1, "Knave same-ID new generation independent");
        Seek(8.1); Check(Aoes().Length == 0 && dangers() == 0, "Knave Destroy consumes");
        Release();
        Console.WriteLine("PASS native Knave actual Energy Created original movement Effect Destroy generation");

        load(ID, [Header(966), World(0, [Boss(), Player(), Player(center + Vector3.UnitX * 40, 101), Helper(), Helper(id: 21)], true),
            World(1, [Helper(24243, target: 101)]), World(2, [Helper(24235, 2, id: 21, target: 101)]),
            World(3, [Player(id: 101, targetable: false)]), World(4, [Player(id: 101, dead: true)]),
            World(5, [], removed: [101]), World(6, [Player(id: 101)]), World(7, [])]);
        Seek(1.1);
        Check(Markers().Length == 1 && (Vector4?)Read(Markers().Single(), "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(Markers().Single(), "Geometry")!, "Radius")! == .5f
            && (Vector3)Read(Read(Markers().Single(), "Geometry")!, "Position")! == center + Vector3.UnitX * 30,
            "Knave actual Interesting marker exact color size wall clamp own exclusion");
        Seek(2.1);
        Check(Markers().Length == 1 && (Vector4?)Read(Markers().Single(), "Color") == new Vector4(1, 1, 0, 1),
            "Knave actual Alpha Danger overrides Beta Interesting");
        Seek(3.1); Check(Markers().Length == 0, "Knave untargetable marker excluded");
        Seek(4.1); Check(Markers().Length == 0, "Knave dead marker excluded");
        Seek(6.1); Check(Markers().Length == 0, "Knave same ID replacement does not inherit original target marker");
        Release();
        Console.WriteLine("PASS native Knave actual priority colors clamp filters original generation");

        load(ID, [Header(966), World(0, [Boss(false), Player(immune: true), Helper(24241, 0)], true),
            World(1, [Boss()]), World(2, []), World(3, [Player()]), World(4, []), World(7, [Helper()]), World(8, [])]);
        Seek(2.1);
        Check(Read(Model(), "KnaveLunge") != null && Lines().Length == 0 && dangers() == 0, "Knave actual cold immunity suppresses output only");
        Seek(3.1); Check(Lines().Length == 1 && dangers() == 1 && Blocks().Length == 0, "Knave real status loss reveals retained no-wall KB");
        manager.SetMechanismEnabled(ID, "杰克", false); Seek(3.2);
        Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0, "Knave mechanism switch releases every output");
        manager.SetMechanismEnabled(ID, "杰克", true); Seek(3.1);
        Check(Lines().Length == 1, "Knave mechanism reenable reconstructs output");
        Release();
        Console.WriteLine("PASS native Knave actual cold immunity status loss no-wall navigation mechanism switch");

        load(ID, [Header(966), World(0, [Boss(), Player(), Helper()], true),
            World(1, [Energy()]), Director(2, 0x40000005), Director(2.5, 0x40000011), World(3, []),
            World(4, [], removed: [1, 50]), World(5, [Boss(), Energy()]), World(6, []), World(7, [])]);
        Seek(1.1); Check(Aoes().Length == 1, "Knave Energy before Director");
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0 && !(bool)Read(Model(), "Active")!, "Knave Director retires old primary");
        Seek(6.1); Check((bool)Read(Model(), "Active")! && Aoes().Length == 1, "Knave fresh primary cold Created new generation");
        Release();
        Console.WriteLine("PASS native Knave actual Director unlock fresh Load and cold Created");

        load(ID, [Header(966), World(0, [Boss(), Player(), Helper()], true), World(1, [Energy()]), World(2, [])]);
        Seek(1.1);
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [center, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!.Invoke((object)runtime.Registry, [circle, binding])!;
        visibility.GetType().GetMethod("AddPreview")!.Invoke(visibility,
            ["knave-other/shape", Read(Aoes().Single(), "Geometry"), false, 0f, "knave-other", "other", false, 1f, false, null, null]);
        manager.SetScriptEnabled(ID, false);
        Check(dangers() == 1 && previews().Length == 1 && PreviewId(previews().Single()) == "knave-other/shape"
            && Lines().Length == 0, "Knave disable preserves independent owner");
        visibility.GetType().GetMethod("RemovePreviews")!.Invoke(visibility, ["knave-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0, "Knave independent owner releases separately");
        stop();
        Console.WriteLine("PASS native Knave actual owner isolated disable teardown");
    }
}
