using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDrs1(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(0f, 0f, 277.925f);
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
            return Actor(1, 0x3135u, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(937u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs1 actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Drs1 DelubrumSavage default enabled");
        load(ID,
        [
            Header(937u),
            World(0, [Boss(combat: false), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19), Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24)], true),
            World(1, [Boss(combat: true)]),
            World(2, [Boss(23251u, 2.0, combat: true, total: 5f)]),
            World(8, [Boss(dead: true)]),
        ]);
        Seek(3.0);
        Check(Has("bozja/drs/ArenaChange") && dangers() >= 1, "Drs1 ArenaChange preview + danger");
        Seek(9.0);
        Check(previews().Length == 0 && dangers() == 0, "Drs1 death releases outputs");
        Seek(3.0);
        Check(dangers() >= 1, "Drs1 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs1 stop cleans owner");
        Console.WriteLine("PASS production Drs1");
    }

    private static void RunDrs2(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(-160f, 0f, 78f);
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 4f)
        {
            object? cast = null;
            if (action != 0)
            {
                var node = JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at))!;
                node["IsSpell"] = true;
                node["TotalTime"] = total;
                cast = node;
            }
            return Actor(1, 0x30ABu, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(937u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs2 actual routing {at}: {manager.ErrorMessage}");
        }

        load(ID,
        [
            Header(937u),
            World(0, [Boss(combat: false), Actor(100, 0, center + new Vector3(0f, 0f, 4f), classJob: 19), Actor(101, 0, center + new Vector3(4f, 0f, 4f), classJob: 24)], true),
            World(1, [Boss(combat: true)]),
            World(2, [Boss(22409u, 2.0, combat: true, total: 4f)]),
            World(7, [Boss(dead: true)]),
        ]);
        Seek(3.0);
        Check(Has("bozja/drs/Devour") && dangers() >= 1, "Drs2 Devour preview + danger");
        Seek(8.0);
        Check(previews().Length == 0 && dangers() == 0, "Drs2 death releases outputs");
        Seek(3.0);
        Check(dangers() >= 1, "Drs2 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs2 stop cleans owner");
        Console.WriteLine("PASS production Drs2");
    }

    private static void RunDrs7(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.foray.delubrum.savage";
        var center = new Vector3(-416f, 0f, -184f);
        object Boss(bool targetable = true, bool combat = true, bool dead = false)
            => Actor(1, 0x30B2u, center, combat: combat, targetable: targetable, dead: dead, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(937u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Drs7 actual routing {at}: {manager.ErrorMessage}");
        }

        load(ID,
        [
            Header(937u),
            World(0, [Boss(combat: false), Actor(100, 0, center + new Vector3(0f, 0f, 5f), classJob: 19), Actor(101, 0, center + new Vector3(5f, 0f, 5f), classJob: 24)], true),
            World(1, [Boss(combat: true)]),
            World(2, [Boss(targetable: false)]),
            World(4, [Boss(targetable: true)]),
            World(6, [Boss(targetable: true, dead: true)]),
        ]);
        Seek(2.5);
        Check(Has("bozja/drs/Border") && dangers() >= 1, "Drs7 P1 Border preview + danger");
        Seek(7.0);
        Check(previews().Length == 0 && dangers() == 0, "Drs7 P2 death releases outputs");
        Seek(2.5);
        Check(dangers() >= 1, "Drs7 reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Drs7 stop cleans owner");
        Console.WriteLine("PASS production Drs7");
    }
}
