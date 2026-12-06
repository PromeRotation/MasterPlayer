using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunPhronesis(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.phronesis";
        var center = new Vector3(-256, 0, -284);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        var plugin = runtimeObject.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Boss(bool dead = false) => Actor(1, 0x29C5, center, combat: true, dead: dead, subKind: 5);
        object Npc(uint action = 0, double at = 0)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5,
                center + Vector3.UnitZ * 3, .47f, 101, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5f; }
            return Actor(20, 0x233C, center - Vector3.UnitZ * 10, cast: cast, subKind: 5);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(872, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 63, EntityId = 101UL }], sourcePlayerId: 100);
        string Tether(double at, ulong source, uint id, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = source, TargetId = target, TetherId = id },
        });
        object[] Initial() => [Boss(), Npc(), Actor(2, 0x29C3, center + Vector3.UnitX * 5, subKind: 5),
            Actor(100, 0, center + Vector3.UnitX * 8), Actor(101, 0, center + Vector3.UnitX * 12)];
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"Phronesis actual DLL routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                "Phronesis replay prohibits PR execution");
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(dangers() == 0 && previews().Length == 0 && Lines().Length == 0
                && Items(snapshot, "HardObstacles").Length == 0 && Read(snapshot, "ArenaBoundary") == null,
                "Phronesis owner releases display navigation obstacles arena");
        }
        Check((bool)manager.IsScriptEnabled(ID), "Phronesis entry discovered and enabled by default");
        var actions = new uint[] { 17036, 17045, 17038, 17039, 17044, 17047 };
        var records = new List<string> { Header(872), World(0, Initial(), true) };
        for (var i = 0; i < actions.Length; ++i)
        {
            records.Add(World(1 + 2 * i, [Npc(actions[i], 1 + 2 * i)]));
            records.Add(World(2 + 2 * i, [Npc()]));
        }
        records.Add(World(20, []));
        load(ID, records);
        for (var i = 0; i < actions.Length; ++i)
        {
            Seek(1.1 + 2 * i);
            Check(dangers() > 0 && previews().Length > 0, "Phronesis ordinary and custom stack output " + actions[i]);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)actions[i] }),
                "Phronesis six action takeovers " + actions[i]);
            Seek(2.1 + 2 * i);
            Check(dangers() == 0, "Phronesis Finish releases ordinary output");
        }
        Release();
        load(ID, [Header(872), World(0, Initial(), true),
            World(.5, [Actor(30, 0x29C6, center + Vector3.UnitZ * 4, dead: true, subKind: 5)]),
            Tether(1, 20, 6, 100),
            World(2, [Actor(100, 0, center + Vector3.UnitX * 8, tethers: [new { Id = 1U, TargetId = 101UL }])]),
            Tether(2, 100, 1, 101), Tether(3, 20, 6, 100),
            World(4, [Actor(100, 0, center + Vector3.UnitX * 8)]),
            Tether(4, 100, 0, 0), World(5, [Npc()]), World(6, [Boss(true)]), World(10, [])]);
        Seek(.6);
        object snapshot0 = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(Items(snapshot0, "HardObstacles").Length == 1 && dangers() == 0,
            "Phronesis dead hollow is obstacle without invented ball hazard");
        Seek(1.1);
        Check(Items(Model(), "PhronesisBalls").Length == 1 && Read(Model(), "PhronesisSight") != null
            && Lines().Any(l => ((string)Read(l, "Id")!).Contains("/phronesis/ball/")),
            "Phronesis globe tether reaches safe shadow and danger line");
        Seek(2.1);
        Check(Lines().Any(l => ((string)Read(l, "Id")!).Contains("/seeker/chain"))
            && previews().Any(p => ((string)Read(p, "Id")!).Contains("/control/priority/63")),
            "Phronesis high-slot original chain and Danger marker lines="
            + string.Join(",", Lines().Select(l => Read(l, "Id")))
            + " previews=" + string.Join(",", previews().Select(p => Read(p, "Id")))
            + " party=" + string.Join(",", Items(Model(), "Party").Select(p => Read(p, "Slot"))));
        Seek(3.1);
        Check(Items(Model(), "PhronesisBalls").Length == 2
            && Lines().Count(l => ((string)Read(l, "Id")!).Contains("/phronesis/ball/")) == 2,
            "Phronesis repeated real tether retains duplicate foreground lines");
        Seek(4.1);
        Check(!Lines().Any(l => ((string)Read(l, "Id")!).Contains("/seeker/chain")), "Phronesis Untether releases chain");
        Seek(6.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && Lines().Length == 0, "Phronesis Primary death ends phase");
        Seek(2.1);
        Check(Items(Model(), "PhronesisBalls").Length == 1
            && Lines().Any(l => ((string)Read(l, "Id")!).Contains("/seeker/chain")), "Phronesis reverse Seek rebuilds original histories");
        Release();
        load(ID, [Header(872), World(0, [
            Actor(1, 0x29C5, center, combat: false, subKind: 5),
            Actor(20, 0x233C, center - Vector3.UnitZ * 10, subKind: 5,
                tethers: [new { Id = 6U, TargetId = 0UL }]),
            Actor(100, 0, center + Vector3.UnitX * 8),
            Actor(101, 0, center + Vector3.UnitX * 12)], true),
            World(1, [Boss()]), World(3, [])]);
        Seek(1.1);
        Check(Items(Model(), "PhronesisBalls").Length == 1
            && Lines().Count(l => ((string)Read(l, "Id")!).Contains("/phronesis/ball/")) == 1,
            "Phronesis cold ID6 target0 snapshot replays globe without hot tether");
        Release();
        Console.WriteLine("PASS native Phronesis actual DLL nine components");
    }
}
