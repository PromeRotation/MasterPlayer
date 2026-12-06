using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx5Necron(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex5-necron";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0, float rotation = 0f)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, rotation, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f, ulong targetId = 0)
            => Actor(1, 0x490Bu, center, combat: combat, dead: dead, targetId: targetId, cast: MakeCast(action, at, total, center, targetId), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1296u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex5Necron actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex5Necron default enabled");
        load(ID,
        [
            Header(1296u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(44592u, 1.0, combat: true, total: 6f, targetId: 101u)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex5Necron BlueShockwave preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex5Necron death releases outputs");
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex5Necron reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex5Necron stop cleans owner");
        Console.WriteLine("PASS production Ex5Necron");
    }

    private static void RunEx7Doomtrain(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex7-doomtrain";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0, float rotation = 0f)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, rotation, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 4f)
            => Actor(1, 0x4A37u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1308u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex7Doomtrain actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex7Doomtrain default enabled");
        load(ID,
        [
            Header(1308u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(45664u, 1.0, combat: true, total: 4f)]),
            World(5.1, [Boss(combat: true)]),
            World(6.0, [Boss(combat: true), Actor(30, 0x4A38u, new(97.5f, 0f, 86f), combat: true, cast: MakeCast(45671u, 6.0, 3f, new(97.5f, 0f, 86f), 30u), isEnemy: true)]),
            World(12.0, [Boss(dead: true)]),
        ]);
        Seek(6.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Doomtrain PlasmaBeam preview + danger");
        Seek(13.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex7Doomtrain death releases outputs");
        Seek(6.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Doomtrain reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex7Doomtrain stop cleans owner");
        Console.WriteLine("PASS production Ex7Doomtrain");
    }

    private static void RunEx8Enuo(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex8-enuo";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0, float rotation = 0f)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, rotation, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x4DC1u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1362u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex8Enuo actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex8Enuo default enabled");
        load(ID,
        [
            Header(1362u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(50049u, 1.0, combat: true, total: 5f)]),
            World(2.0, [Boss(50049u, 1.0, combat: true, total: 5f), Actor(20, 0x4DC2u, center + new Vector3(0f, 0f, 6f), combat: true, cast: MakeCast(49977u, 2.0, 8f, center + new Vector3(0f, 0f, 6f), 20u), isEnemy: true)]),
            World(12.0, [Boss(dead: true)]),
        ]);
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex8Enuo NaughtGrowsCircle preview + danger");
        Seek(13.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex8Enuo death releases outputs");
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex8Enuo reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex8Enuo stop cleans owner");
        Console.WriteLine("PASS production Ex8Enuo");
    }
}
