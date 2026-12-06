using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunUn1Ultima(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.un1-ultima";
        var center = Vector3.Zero;
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(bool combat = true, bool dead = false)
            => Actor(1, 0x385Bu, center, combat: combat, dead: dead, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(0u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Un1Ultima actual routing {at}: {manager.ErrorMessage}");
        }

        Check(!(bool)manager.IsScriptEnabled(ID), "Un1Ultima default disabled");
        try
        {
            load(ID,
            [
                Header(0u),
                World(0,
                [
                    Boss(combat: false),
                    Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                    Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                    Actor(20, 0x3867u, center, isEnemy: true),
                ], true),
                World(1, [Boss(combat: true), Actor(20, 0x3867u, center, cast: MakeCast(28402u, 1.0, 2.2f, center), isEnemy: true)]),
                World(9, [Boss(dead: true)]),
            ]);
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() == 0, "Un1Ultima MagitekRayCenter preview + 0 danger zones");
            Seek(10.0);
            Check(previews().Length == 0 && dangers() == 0, "Un1Ultima death releases outputs");
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() == 0, "Un1Ultima reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Un1Ultima stop cleans owner");
        }
        finally
        {
            manager.SetScriptEnabled(ID, false);
        }
        Console.WriteLine("PASS production Un1Ultima");
    }

    private static void RunUn2Sephirot(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.un2-sephirot";
        var center = Vector3.Zero;
        object Boss(bool combat = true, bool dead = false, ulong targetId = 100UL)
            => Actor(1, 0x39DAu, center, combat: combat, dead: dead, targetId: targetId, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(0u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Un2Sephirot actual routing {at}: {manager.ErrorMessage}");
        }

        Check(!(bool)manager.IsScriptEnabled(ID), "Un2Sephirot default disabled");
        try
        {
            load(ID,
            [
                Header(0u),
                World(0,
                [
                    Boss(combat: false),
                    Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                    Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                ], true),
                World(1, [Boss(combat: true)]),
                World(9, [Boss(dead: true)]),
            ]);
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un2Sephirot P1TripleTrial cleave preview + danger");
            Seek(10.0);
            Check(previews().Length == 0 && dangers() == 0, "Un2Sephirot death releases outputs");
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un2Sephirot reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Un2Sephirot stop cleans owner");
        }
        finally
        {
            manager.SetScriptEnabled(ID, false);
        }
        Console.WriteLine("PASS production Un2Sephirot");
    }

    private static void RunUn3Sophia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.un3-sophia";
        var center = Vector3.Zero;
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 3f)
            => Actor(1, 0x3E14u, center, combat: combat, dead: dead, cast: action == 0 ? null : MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(0u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Un3Sophia actual routing {at}: {manager.ErrorMessage}");
        }

        Check(!(bool)manager.IsScriptEnabled(ID), "Un3Sophia default disabled");
        try
        {
            load(ID,
            [
                Header(0u),
                World(0,
                [
                    Boss(combat: false),
                    Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                    Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                ], true),
                World(1, [Boss(32170u, 1.0, combat: true, total: 3f)]),
                World(9, [Boss(dead: true)]),
            ]);
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un3Sophia ThunderCone preview + danger");
            Seek(10.0);
            Check(previews().Length == 0 && dangers() == 0, "Un3Sophia death releases outputs");
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un3Sophia reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Un3Sophia stop cleans owner");
        }
        finally
        {
            manager.SetScriptEnabled(ID, false);
        }
        Console.WriteLine("PASS production Un3Sophia");
    }

    private static void RunUn4Zurvan(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.un4-zurvan";
        var center = Vector3.Zero;
        object Boss(bool combat = true, bool dead = false, ulong targetId = 100UL)
            => Actor(1, 0x3F66u, center, combat: combat, dead: dead, targetId: targetId, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(0u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Un4Zurvan actual routing {at}: {manager.ErrorMessage}");
        }

        Check(!(bool)manager.IsScriptEnabled(ID), "Un4Zurvan default disabled");
        try
        {
            load(ID,
            [
                Header(0u),
                World(0,
                [
                    Boss(combat: false),
                    Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                    Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                ], true),
                World(1, [Boss(combat: true)]),
                World(9, [Boss(dead: true)]),
            ]);
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un4Zurvan P1MetalCutter preview + danger");
            Seek(10.0);
            Check(previews().Length == 0 && dangers() == 0, "Un4Zurvan death releases outputs");
            Seek(2.0);
            Check(previews().Length >= 1 && dangers() >= 1, "Un4Zurvan reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Un4Zurvan stop cleans owner");
        }
        finally
        {
            manager.SetScriptEnabled(ID, false);
        }
        Console.WriteLine("PASS production Un4Zurvan");
    }
}
