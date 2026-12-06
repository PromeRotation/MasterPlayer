using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx6GuardianArkveld(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex6-guardian-arkveld";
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
            => Actor(1, 0x48E5u, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        object Helper(uint action = 0, double at = 0, float total = 7.2f, float rotation = 0f, Vector3? pos = null)
            => Actor(20, 0x233Cu, pos ?? center, combat: true, cast: MakeCast(action, at, total, pos ?? center, 0, rotation), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1306u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, ulong source = 1UL) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = 1, ActionId = action, GlobalSequence = (uint)(at * 100), TargetIndex = 0, MainTargetId = 0UL },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex6GuardianArkveld actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex6GuardianArkveld default enabled");
        load(ID,
        [
            Header(1306u),
            World(0,
            [
                Boss(combat: false),
                Helper(),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(43950u, 1.0, combat: true, total: 5f), Helper()]),
            World(6.0, [Boss(combat: true), Helper()]),
            Effect(6.0, 43950u),
            World(6.5,
            [
                Boss(combat: true),
                Helper(43891u, 6.5, 7.2f, 0f, new Vector3(100f, 0f, 80f)),
            ]),
            World(15.0, [Boss(dead: true), Helper()]),
        ]);
        Seek(8.0);
        Check(previews().Length >= 1 && dangers() >= 1, $"Ex6GuardianArkveld preview + danger: p={previews().Length} d={dangers()}");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)43891u })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)43891u }),
            "Ex6GuardianArkveld generic dodge suppression");
        Seek(16.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex6GuardianArkveld death releases outputs");
        Seek(8.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex6GuardianArkveld reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex6GuardianArkveld stop cleans owner");
        Console.WriteLine("PASS production Ex6GuardianArkveld");
    }

    private static void RunInconstantGardener(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.fate.inconstantgardener";
        var center = new Vector3(100f, 0f, 100f);
        var burstPos = new Vector3(108f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, 100, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Primary(uint action = 0, double at = 0, bool combat = true, bool dead = false)
            => Actor(20, 0x4C41u, center, combat: combat, dead: dead, cast: MakeCast(action, at, 4.0f, center), subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(21, 0x4C42u, burstPos, combat: true, cast: MakeCast(action, at, 8.0f, burstPos), subKind: 5, isEnemy: true);
        object Seed()
            => Actor(22, 0x4C43u, burstPos, combat: true, subKind: 5, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => JsonSerializer.Serialize(new
            {
                t = at,
                kind = "WorldFrame",
                data = new
                {
                    Full = full,
                    Territory = 1346,
                    LocalPlayerId = 100,
                    SourcePlayerId = 100,
                    AllowedFateId = 2079,
                    ActiveFate = new { Id = 2079, Center = Pose(center), Radius = 40 },
                    Actors = actors.ToArray(),
                    Party = new[] { new { Slot = 0, EntityId = 100UL } },
                },
            });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"InconstantGardener actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "InconstantGardener default enabled");
        load(ID,
        [
            Header(1346u),
            World(0,
            [
                Primary(combat: false),
                Helper(),
                Seed(),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
            ], true),
            World(1.0,
            [
                Primary(48032u, 1.0, combat: true),
                Helper(48033u, 1.0),
                Seed(),
            ]),
            World(10.0,
            [
                Primary(dead: true),
                Helper(),
            ]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, $"InconstantGardener preview + danger: p={previews().Length} d={dangers()}");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)48032u })
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = (ushort)48033u })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)48032u }),
            "InconstantGardener generic dodge suppression");
        Seek(11.0);
        Check(previews().Length == 0 && dangers() == 0, "InconstantGardener death releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "InconstantGardener reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "InconstantGardener stop cleans owner");
        Console.WriteLine("PASS production InconstantGardener");
    }

    private static void RunFTMN4Index(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.crescent.ftmn4index";
        var center = new Vector3(0f, 0f, -628f);
        object? MakeCast(uint action, double at, float total, Vector3 point)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, 0, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x4B5Fu, center, combat: combat, dead: dead, cast: MakeCast(action, at, total, center), isEnemy: true);
        object Helper(uint action = 0, double at = 0, float total = 7f)
            => Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1346u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"FTMN4Index actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "FTMN4Index default enabled");
        load(ID,
        [
            Header(1346u),
            World(0,
            [
                Boss(combat: false),
                Helper(),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1.0, [Boss(48415u, 1.0, combat: true, total: 5f), Helper()]),
            World(6.5, [Boss(48384u, 6.5, combat: true, total: 5f), Helper(48385u, 6.5, 7f)]),
            World(15.0, [Boss(dead: true), Helper()]),
        ]);
        Seek(8.0);
        Check(previews().Length >= 1 && dangers() >= 1, $"FTMN4Index preview + danger: p={previews().Length} d={dangers()}");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)48385u })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)48385u }),
            "FTMN4Index generic dodge suppression");
        Seek(16.0);
        Check(previews().Length == 0 && dangers() == 0, "FTMN4Index death releases outputs");
        Seek(8.0);
        Check(previews().Length >= 1 && dangers() >= 1, "FTMN4Index reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "FTMN4Index stop cleans owner");
        Console.WriteLine("PASS production FTMN4Index");
    }
}
