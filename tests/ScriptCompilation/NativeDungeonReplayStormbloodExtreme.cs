using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx6Byakko(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex6-byakko";
        var center = Vector3.Zero;
        object Boss(bool combat = true, bool dead = false)
            => Actor(1, 0x20F3u, center, combat: combat, dead: dead, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(758u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex6Byakko actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex6Byakko default enabled");
        load(ID,
        [
            Header(758u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(combat: true), Actor(21, 0x20F5u, center + new Vector3(4f, 0f, 0f), isEnemy: false)]),
            World(6, [Boss(dead: true)]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex6Byakko UnrelentingAnguish preview + danger");
        Seek(7.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex6Byakko death releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex6Byakko reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex6Byakko stop cleans owner");
        Console.WriteLine("PASS production Ex6Byakko");
    }

    private static void RunEx7Suzaku(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex7-suzaku";
        var center = new Vector3(100f, 0f, 100f);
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
            return Actor(1, 0x2464u, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(811u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex7Suzaku actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex7Suzaku default enabled");
        load(ID,
        [
            Header(811u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(13010u, 1.0, combat: true, total: 1f)]),
            World(2.2, [Boss(combat: true)]),
            World(2.5, [Boss(13040u, 2.5, combat: true, total: 4f)]),
            World(8, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Suzaku Rout preview + danger");
        Seek(9.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex7Suzaku death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Suzaku reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex7Suzaku stop cleans owner");
        Console.WriteLine("PASS production Ex7Suzaku");
    }

    private static void RunEx8Seiryu(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex8-seiryu";
        var center = new Vector3(100f, 0f, 100f);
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
            return Actor(1, 0x25ECu, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(825u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex8Seiryu actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex8Seiryu default enabled");
        load(ID,
        [
            Header(825u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(14275u, 1.0, combat: true, total: 1f)]),
            World(2.2, [Boss(combat: true)]),
            JsonSerializer.Serialize(new { t = 2.4, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
                data = new { SourceId = 100UL, TargetId = 100UL, MarkerId = 169u, Timestamp = Start.AddSeconds(2.4) } }),
            World(2.5, [Boss(combat: true)]),
            JsonSerializer.Serialize(new
            {
                t = 2.8,
                kind = "ActionEffect",
                type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new
                {
                    SourceId = 1UL,
                    ActionType = (byte)1,
                    ActionId = 14301u,
                    MainTargetId = 100UL,
                    TargetPosition = Pose(center),
                    GlobalSequence = 1u,
                    Targets = new[] { 100UL },
                    Timestamp = Start.AddSeconds(2.8),
                },
            }),
            World(3.0, [Boss(14306u, 3.0, combat: true, total: 5f)]),
            World(9, [Boss(dead: true)]),
        ]);
        Seek(4.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex8Seiryu FortuneCalamityBladeSigil preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex8Seiryu death releases outputs");
        Seek(4.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex8Seiryu reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex8Seiryu stop cleans owner");
        Console.WriteLine("PASS production Ex8Seiryu");
    }
}
