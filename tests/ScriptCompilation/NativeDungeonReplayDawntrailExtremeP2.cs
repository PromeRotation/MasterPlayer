using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx3QueenEternal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex3-queen-eternal";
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
            => Actor(1, 0x4677u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1243u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (uint)index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex3QueenEternal actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex3QueenEternal default enabled");
        load(ID,
        [
            Header(1243u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(40972u, 1.0, combat: true, total: 3f)]),
            World(4.1, [Boss(combat: true)]),
            Map(5.0, 0x00, 0x04000100u),
            World(12.0, [Boss(dead: true)]),
        ]);
        Seek(5.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex3QueenEternal Aethertithe preview + danger");
        Seek(13.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex3QueenEternal death releases outputs");
        Seek(5.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex3QueenEternal reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex3QueenEternal stop cleans owner");
        Console.WriteLine("PASS production Ex3QueenEternal");
    }

    private static void RunEx4Zelenia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex4-zelenia";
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
            => Actor(1, 0x47C6u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1271u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex4Zelenia actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex4Zelenia default enabled");
        load(ID,
        [
            Header(1271u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(43189u, 1.0, combat: true, total: 3f)]),
            World(2.0, [Boss(combat: true), Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(43187u, 2.0, 2.2f, center + new Vector3(-8f, 0f, 0f), 20u), isEnemy: true)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex4Zelenia SpearpointPushAOE preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex4Zelenia death releases outputs");
        Seek(2.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex4Zelenia reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex4Zelenia stop cleans owner");
        Console.WriteLine("PASS production Ex4Zelenia");
    }
}
