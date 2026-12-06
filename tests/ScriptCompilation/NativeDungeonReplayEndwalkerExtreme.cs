using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEx1Zodiark(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex1-zodiark";
        var center = new Vector3(100f, 0f, 100f);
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
            return Actor(1, 0x324Du, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(993u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex1Zodiark actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex1Zodiark default enabled");
        load(ID,
        [
            Header(993u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(27744u, 1.0, combat: true, total: 1f)]),
            World(2.2, [Boss(combat: true)]),
            World(2.5, [Boss(26559u, 2.5, combat: true, total: 1f)]),
            World(3.6, [Boss(combat: true)]),
            JsonSerializer.Serialize(new { t = 3.8, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
                data = new { SourceId = 100UL, TargetId = 100UL, MarkerId = 316u, Timestamp = Start.AddSeconds(3.8) } }),
            World(4.0, [Boss(26611u, 4.0, combat: true, total: 5f)]),
            World(10, [Boss(dead: true)]),
        ]);
        Seek(4.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex1Zodiark Styx preview + danger");
        Seek(11.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex1Zodiark death releases outputs");
        Seek(4.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex1Zodiark reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex1Zodiark stop cleans owner");
        Console.WriteLine("PASS production Ex1Zodiark");
    }

    private static void RunEx2Hydaelyn(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex2-hydaelyn";
        var center = new Vector3(100f, 0f, 100f);
        object Boss(bool combat = true, bool dead = false, uint stance = 0, ushort param = 0)
            => Actor(1, 0x34EDu, center, combat: combat, dead: dead, stackedStatus: stance, statusParam: param, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(996u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex2Hydaelyn actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex2Hydaelyn default enabled");
        load(ID,
        [
            Header(996u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(combat: true, stance: 2273u, param: 0x1B4)]),
            World(7, [Boss(dead: true)]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex2Hydaelyn WeaponTracker preview + danger");
        Seek(8.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex2Hydaelyn death releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex2Hydaelyn reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex2Hydaelyn stop cleans owner");
        Console.WriteLine("PASS production Ex2Hydaelyn");
    }

    private static void RunEx3Endsinger(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex3-endsinger";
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
            return Actor(1, 0x38BFu, center, combat: combat, dead: dead, cast: cast, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(998u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex3Endsinger actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex3Endsinger default enabled");
        load(ID,
        [
            Header(998u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                Actor(24, 0x38C2u, center, isEnemy: true),
            ], true),
            World(1, [Boss(28662u, 1.0, combat: true, total: 1f)]),
            World(2.1, [Boss(combat: true)]),
            EffectEvent(2.2, 1UL, 28663u, 1u, center),
            World(2.4, [Boss(combat: true)]),
            EffectEvent(2.5, 24UL, 28664u, 2u, center, 0f),
            World(3.0, [Boss(combat: true)]),
            World(8, [Boss(dead: true)]),
        ]);
        Seek(3.2);
        Check(previews().Length >= 1, "Ex3Endsinger Planets preview active");
        Seek(9.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex3Endsinger death releases outputs");
        Seek(3.2);
        Check(previews().Length >= 1, "Ex3Endsinger reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex3Endsinger stop cleans owner");
        Console.WriteLine("PASS production Ex3Endsinger");
    }

    private static void RunEx4Barbariccia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex4-barbariccia";
        var center = new Vector3(100f, 0f, 100f);
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x39CEu, center, combat: combat, dead: dead, cast: action == 0 ? null : MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1072u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 1UL, ActionType = (byte)1, ActionId = action, MainTargetId = target,
                GlobalSequence = (uint)(at * 10), Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex4Barbariccia actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex4Barbariccia default enabled");
        load(ID,
        [
            Header(1072u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                Actor(21, 0x233Cu, center, isEnemy: true),
            ], true),
            World(1, [Boss(30064u, 1.0, combat: true, total: 1f), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(2.2, [Boss(combat: true), Actor(21, 0x233Cu, center, isEnemy: true)]),
            Effect(2.5, 30066u, 1u),
            World(2.7, [Boss(combat: true), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(3.0, [Boss(30067u, 3.0, combat: true, total: 5f), Actor(21, 0x233Cu, center, cast: MakeCast(30068u, 3.0, 5f, center), isEnemy: true)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex4Barbariccia SavageBarbery preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex4Barbariccia death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex4Barbariccia reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex4Barbariccia stop cleans owner");
        Console.WriteLine("PASS production Ex4Barbariccia");
    }

    private static void RunEx5Rubicante(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex5-rubicante";
        var center = new Vector3(100f, 0f, 100f);
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x3D8Cu, center, combat: combat, dead: dead, cast: action == 0 ? null : MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1096u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (uint)index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 1UL, ActionType = (byte)1, ActionId = action, MainTargetId = target,
                GlobalSequence = (uint)(at * 10), Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex5Rubicante actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex5Rubicante default enabled");
        load(ID,
        [
            Header(1096u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
            ], true),
            World(1, [Boss(32006u, 1.0, combat: true, total: 1f)]),
            World(2.2, [Boss(combat: true)]),
            Effect(2.4, 32007u, 1u),
            World(2.6, [Boss(combat: true)]),
            World(2.8, [Boss(32019u, 2.8, combat: true, total: 4f)]),
            Map(3.0, 4, 0x00010001u),
            World(3.2, [Boss(32019u, 2.8, combat: true, total: 4f)]),
            World(10.0, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex5Rubicante Flamerake preview + danger");
        Seek(11.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex5Rubicante death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex5Rubicante reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex5Rubicante stop cleans owner");
        Console.WriteLine("PASS production Ex5Rubicante");
    }

    private static void RunEx6Golbez(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex6-golbez";
        var center = new Vector3(100f, 0f, 100f);
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x3F57u, center, combat: combat, dead: dead, cast: action == 0 ? null : MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1141u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex6Golbez actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex6Golbez default enabled");
        load(ID,
        [
            Header(1141u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                Actor(21, 0x233Cu, center, isEnemy: true),
            ], true),
            World(1, [Boss(33892u, 1.0, combat: true, total: 1f), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(2.5, [Boss(combat: true), Actor(21, 0x233Cu, center, cast: MakeCast(33894u, 2.5, 5f, center), isEnemy: true)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex6Golbez Terrastorm preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex6Golbez death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex6Golbez reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex6Golbez stop cleans owner");
        Console.WriteLine("PASS production Ex6Golbez");
    }

    private static void RunEx7Zeromus(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.trial.ex7-zeromus";
        var center = new Vector3(100f, 0f, 100f);
        object MakeCast(uint action, double at, float total, Vector3 point, ulong target = 0)
        {
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(uint action = 0, double at = 0, bool combat = true, bool dead = false, float total = 5f)
            => Actor(1, 0x40ADu, center, combat: combat, dead: dead, cast: action == 0 ? null : MakeCast(action, at, total, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1169u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Ex7Zeromus actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Ex7Zeromus default enabled");
        load(ID,
        [
            Header(1169u),
            World(0,
            [
                Boss(combat: false),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24),
                Actor(21, 0x233Cu, center, isEnemy: true),
            ], true),
            World(1, [Boss(35853u, 1.0, combat: true, total: 1f), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(1.5, [Boss(35870u, 1.5, combat: true, total: 10f), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(2.0, [Boss(35870u, 1.5, combat: true, total: 10f), Actor(21, 0x233Cu, center, isEnemy: true)]),
            World(2.5, [Boss(35870u, 1.5, combat: true, total: 10f), Actor(21, 0x233Cu, center, cast: MakeCast(35662u, 2.5, 5f, center), isEnemy: true)]),
            World(9.0, [Boss(dead: true)]),
        ]);
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Zeromus BigBangPuddle preview + danger");
        Seek(10.0);
        Check(previews().Length == 0 && dangers() == 0, "Ex7Zeromus death releases outputs");
        Seek(3.5);
        Check(previews().Length >= 1 && dangers() >= 1, "Ex7Zeromus reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ex7Zeromus stop cleans owner");
        Console.WriteLine("PASS production Ex7Zeromus");
    }
}
