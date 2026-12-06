using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDrs4(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(244f, 0f, -162f);
        object Boss(uint oid = 0x30C3u, ulong id = 1, uint action = 0, double at = 0, bool combat = true, bool targetable = true, bool dead = false, float total = 5f)
        {
            object? cast = null;
            if (action != 0)
            {
                var node = JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at))!;
                node["IsSpell"] = true;
                node["TotalTime"] = total;
                cast = node;
            }
            return Actor(id, oid, center, combat: combat, targetable: targetable, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(937u, at, actors, full, removed: removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs4 actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Drs4 DelubrumSavage default enabled");
        load(ID,
        [
            Header(937u),
            World(0,
            [
                Boss(0x30C3u, 1, combat: false),
                Boss(0x30C7u, 21, combat: false),
                Boss(0x30CBu, 22, combat: false),
                Boss(0x30CFu, 23, combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(0x30C3u, 1, combat: true)]),
            World(2, [Actor(40, 0x1EA1A1u, new Vector3(244f, 0f, -129f), eventState: 0, isEnemy: false), Boss(0x30C3u, 1, 22546u, 2.0, combat: true, total: 5f)]),
            World(8, [Boss(0x30C3u, 1, targetable: false), Boss(0x30C7u, 21, targetable: false), Boss(0x30CBu, 22, targetable: false), Boss(0x30CFu, 23, targetable: false)]),
            World(10, [], removed: [1UL]),
        ]);
        Seek(3.0);
        Check(Has("bozja/drs2/ArenaChange") && dangers() >= 1, "Drs4 ArenaChange preview + danger");
        Seek(10.5);
        Check(previews().Length == 0 && dangers() == 0, "Drs4 Primary destroyed releases outputs");
        Seek(3.0);
        Check(dangers() >= 1, "Drs4 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs4 stop cleans owner");
        Console.WriteLine("PASS production Drs4");
    }

    private static void RunDrs6(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(-272f, 0f, -82f);
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
        {
            object? cast = null;
            if (action != 0)
            {
                var node = JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at))!;
                node["IsSpell"] = true;
                node["TotalTime"] = total;
                cast = node;
            }
            return Actor(1, 0x30DCu, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(937u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs6 actual routing {at}: {manager.ErrorMessage}");
        }

        load(ID,
        [
            Header(937u),
            World(0, [Boss(combat: false), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19), Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24)], true),
            World(1, [Boss(combat: true)]),
            World(2, [Boss(22863u, 2.0, combat: true, total: 5f)]),
            World(8, [Boss(dead: true)]),
        ]);
        Seek(3.0);
        Check(Has("bozja/drs2/ArenaChanges") && dangers() >= 1, "Drs6 ArenaChanges preview + danger");
        Seek(9.0);
        Check(previews().Length == 0 && dangers() == 0, "Drs6 death releases outputs");
        Seek(3.0);
        Check(dangers() >= 1, "Drs6 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs6 stop cleans owner");
        Console.WriteLine("PASS production Drs6");
    }

    private static void RunDrs8(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(-272f, 0f, -415f);
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
        {
            object? cast = null;
            if (action != 0)
            {
                var node = JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at))!;
                node["IsSpell"] = true;
                node["TotalTime"] = total;
                cast = node;
            }
            return Actor(1, 0x3114u, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(937u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs8 actual routing {at}: {manager.ErrorMessage}");
        }

        load(ID,
        [
            Header(937u),
            World(0, [Boss(combat: false), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19), Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24)], true),
            World(1, [Boss(combat: true)]),
            World(2, [Boss(23415u, 2.0, combat: true, total: 5f)]),
            World(8, [Boss(23034u, 8.0, combat: true, total: 5f)]),
            World(14, [Boss(dead: true)]),
        ]);
        Seek(3.0);
        Check(Has("bozja/drs2/ArenaChange") && dangers() >= 1, "Drs8 ArenaChange preview + danger");
        Seek(15.0);
        Check(previews().Length == 0 && dangers() == 0, "Drs8 death releases outputs");
        Seek(3.0);
        Check(dangers() >= 1, "Drs8 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs8 stop cleans owner");
        Console.WriteLine("PASS production Drs8");
    }
}
