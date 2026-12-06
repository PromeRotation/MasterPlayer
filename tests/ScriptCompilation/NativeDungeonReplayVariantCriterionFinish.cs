using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunV20ShishuChochin(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.variant.v20shishuchochin";
        var center = new Vector3(709f, 0f, 15f);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object Npc(ulong id, uint oid, Vector3 pos, uint action = 0, double at = 0, bool combat = false, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 3, pos, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 3; }
            return Actor(id, oid, pos, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1137, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Map(double at, byte pos) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (int)pos, Param1 = 1, Param2 = 2 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"V20ShishuChochin routing {at}: {manager.ErrorMessage}");
        }
        bool Has(string key) => previews().Any(p => ((string)Read(p, "Id")!).Contains(key));

        Check((bool)manager.IsScriptEnabled(ID), "V20ShishuChochin default enabled");
        var records = new List<string>
        {
            Header(1137),
            World(0, [
                Npc(1, 0x3EFCu, new(700f, 0f, 35f)),
                Npc(2, 0x3EFCu, new(690f, 0f, 52f)),
                Actor(100, 0, new(695f, 0f, 40f), classJob: 19),
            ], true),
            World(1, [
                Npc(1, 0x3EFCu, new(700f, 0f, 35f), combat: true),
                Npc(2, 0x3EFCu, new(690f, 0f, 52f), combat: true),
            ]),
            World(2, [Npc(1, 0x3EFCu, new(700f, 0f, 35f), action: 33618u, at: 2, combat: true), Npc(2, 0x3EFCu, new(690f, 0f, 52f), combat: true)]),
            Map(4, 0x48),
            World(6, [Npc(1, 0x3EFCu, new(700f, 0f, 35f), dead: true, combat: true), Npc(2, 0x3EFCu, new(690f, 0f, 52f), combat: true)]),
            World(8, [Npc(1, 0x3EFCu, new(700f, 0f, 35f), dead: true, combat: true), Npc(2, 0x3EFCu, new(690f, 0f, 52f), dead: true, combat: true)]),
        };
        load(ID, records);
        Seek(1.5);
        Check(Has("shishuchochin/lantern/") && Has("shishuchochin/enemy/"), "V20ShishuChochin publishes lantern outlines and ghosts");
        Seek(2.5);
        Check(dangers() == 1 && Has("bozja/aoe/"), "V20ShishuChochin Illume AOE preview + 1 Illume danger (0 nav zones from lanterns)");
        Seek(6.5);
        Check(Has("shishuchochin/lantern/"), "V20ShishuChochin active after first 0x3EFC dies");
        Seek(8.5);
        Check(previews().Length == 0 && dangers() == 0, "V20ShishuChochin completes cleanly when both 0x3EFC die");
        Seek(2.5);
        Check(Has("bozja/aoe/"), "V20ShishuChochin reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "V20ShishuChochin stop cleans owner");
        Console.WriteLine("PASS production V20ShishuChochin");
    }

    private static void RunC011DaryaTheSeaMaid(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.criterion.c011daryatheseamaid";
        var center = new Vector3(375f, 0f, 530f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, Vector3? pos = null, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, pos ?? center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, pos ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1317u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string TargetVfx(double at, uint vfxId) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetVfx", type = "PromeRotation.LogSystem.LogSystemTargetVfxEvent",
            data = new { SourceId = 1UL, TargetId = 1UL, VfxId = vfxId, Param1 = 0u, Param2 = 0u },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"C011Darya actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "C011DaryaTheSeaMaid default enabled");
        var records = new List<string>
        {
            Header(1317u),
            World(0, [Npc(1, 0x4A99u), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, 0x4A99u, combat: true)]),
            World(7.3, [Npc(1, 0x4A99u, 45870u, 7.3, combat: true, total: 5f)]),
            World(12.4, [Npc(1, 0x4A99u, combat: true)]),
            World(22.8, [Npc(1, 0x4A99u, 45771u, 22.8, combat: true, total: 3f)]),
            World(26.0, [Npc(1, 0x4A99u, combat: true), Npc(40, 0x4A9Au, combat: false, pos: center + new Vector3(-16f, 0f, -18f))]),
            TargetVfx(27.0, 2741u),
            World(31.1, [Npc(1, 0x4A99u, 45773u, 31.1, combat: true, total: 8.5f), Npc(40, 0x4A9Au, pos: center + new Vector3(-16f, 0f, -18f))]),
            World(45.0, [Npc(1, 0x4A99u, dead: true, combat: true)]),
        };
        load(ID, records);
        Seek(32.0);
        Check(Has("c01amt/enemy") && Has("bozja/aoe/") && dangers() >= 1, "C011Darya EchoedSerenade TargetVfx published");
        Seek(46.0);
        Check(previews().Length == 0 && dangers() == 0, "C011Darya death releases outputs");
        Seek(32.0);
        Check(Has("bozja/aoe/") && dangers() >= 1, "C011Darya reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "C011Darya stop cleans owner");
        Console.WriteLine("PASS production C011DaryaTheSeaMaid");
    }

    private static void RunC013PariOfPlenty(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.criterion.c013pariofplenty";
        var center = new Vector3(-760f, 0f, -805f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, Vector3? pos = null, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, pos ?? center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, pos ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1317u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"C013Pari actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "C013PariOfPlenty default enabled");
        var records = new List<string>
        {
            Header(1317u),
            World(0, [Npc(1, 0x4A70u), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, 0x4A70u, combat: true)]),
            World(8.2, [Npc(1, 0x4A70u, 45517u, 8.2, combat: true, total: 5f)]),
            World(13.3, [Npc(1, 0x4A70u, combat: true)]),
            World(23.5, [Npc(1, 0x4A70u, 45436u, 23.5, combat: true, total: 10f)]),
            World(42.0, [Npc(1, 0x4A70u, dead: true, combat: true)]),
        };
        load(ID, records);
        Seek(24.0);
        Check(Has("c01amt/enemy") && Has("c01amt/pari/ss/FireflightStackSpread"), "C013Pari FireflightStackSpread published");
        Seek(43.0);
        Check(previews().Length == 0 && dangers() == 0, "C013Pari death releases outputs");
        Seek(24.0);
        Check(Has("c01amt/pari/ss/FireflightStackSpread"), "C013Pari reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "C013Pari stop cleans owner");
        Console.WriteLine("PASS production C013PariOfPlenty");
    }
}
