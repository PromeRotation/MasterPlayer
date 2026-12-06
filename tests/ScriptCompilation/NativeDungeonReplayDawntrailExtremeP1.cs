using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx1Valigarmanda(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex1-valigarmanda";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x4118u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1196u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (uint)index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex1Valigarmanda actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex1Valigarmanda default enabled");
        load(ID,
        [
            Header(1196u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(36850u, 1.0, combat: true, total: 10f)]),
            Map(1.5, 4, 0x00020004u),
            Map(1.6, 5, 0x00020004u),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex1Valigarmanda Spikesicle preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex1Valigarmanda death releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex1Valigarmanda reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex1Valigarmanda stop cleans owner");
        Console.WriteLine("PASS production Ex1Valigarmanda");
    }

    private static void RunEx2ZoraalJa(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex2-zoraal-ja";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x42B5u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1201u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex2ZoraalJa actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex2ZoraalJa default enabled");
        load(ID,
        [
            Header(1201u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(37784u, 1.0, combat: true, total: 1f)]),
            World(2.2, [Boss(combat: true)]),
            World(3.0, [Boss(37794u, 3.0, combat: true, total: 5f)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex2ZoraalJa MultidirectionalDivide preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex2ZoraalJa death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex2ZoraalJa reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex2ZoraalJa stop cleans owner");
        Console.WriteLine("PASS production Ex2ZoraalJa");
    }
}
