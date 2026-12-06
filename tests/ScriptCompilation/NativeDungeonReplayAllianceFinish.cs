using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunLlymlaen(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.llymlaen";
        var center = new Vector3(0f, 0f, -900f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1178u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Llymlaen actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Llymlaen default enabled");
        var records = new List<string>
        {
            Header(1178u),
            World(0, [Npc(1, 0x4024u), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1, [Npc(1, 0x4024u, combat: true)]),
            World(8.2, [Npc(1, 0x4024u, 34827u, 8.2, combat: true, total: 5f)]),
            World(13.3, [Npc(1, 0x4024u, combat: true)]),
            World(18.5, [Npc(1, 0x4024u, 34829u, 18.5, combat: true, total: 6f)]),
            World(26.0, [Npc(1, 0x4024u, dead: true, combat: true)]),
        };
        load(ID, records);
        Seek(19.5);
        Check(Has("bozja/af/enemy/") && Has("bozja/af/SeafoamSpiral") && dangers() >= 1, "Llymlaen SeafoamSpiral preview + danger");
        Seek(27.0);
        Check(previews().Length == 0 && dangers() == 0, "Llymlaen death releases outputs");
        Seek(19.5);
        Check(Has("bozja/af/SeafoamSpiral") && dangers() >= 1, "Llymlaen reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Llymlaen stop cleans owner");
        Console.WriteLine("PASS production Llymlaen");
    }

    private static void RunOschon(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.oschon";
        var center = new Vector3(0f, 0f, 750f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1178u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Oschon actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Oschon default enabled");
        var records = new List<string>
        {
            Header(1178u),
            World(0, [Npc(1, 0x406Du), Npc(20, 0x233Cu), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1, [Npc(1, 0x406Du, combat: true), Npc(20, 0x233Cu)]),
            World(11.2, [Npc(1, 0x406Du, 35225u, 11.2, combat: true, total: 4f), Npc(20, 0x233Cu)]),
            World(16.2, [Npc(1, 0x406Du, combat: true), Npc(20, 0x233Cu)]),
            World(20.6, [Npc(1, 0x406Du, 35213u, 20.6, combat: true, total: 6f), Npc(20, 0x233Cu, 35215u, 20.6, total: 9.5f)]),
            World(32.0, [Npc(1, 0x406Du, 35239u, 32.0, combat: true, total: 5f), Npc(90, 0x406Fu, combat: true)]),
            World(38.0, [Npc(90, 0x406Fu, dead: true, combat: true), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
        };
        load(ID, records);
        Seek(22.0);
        Check(Has("bozja/af/enemy/") && Has("bozja/af/P1TrekShotN") && dangers() >= 1, "Oschon P1 TrekShotN preview + danger");
        Seek(39.0);
        Check(previews().Length == 0 && dangers() == 0, "Oschon P2 completion releases outputs");
        Seek(22.0);
        Check(Has("bozja/af/P1TrekShotN") && dangers() >= 1, "Oschon reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Oschon stop cleans owner");
        Console.WriteLine("PASS production Oschon");
    }

    private static void RunEulogia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.eulogia";
        var center = new Vector3(945f, 0f, -945f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1178u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Map(double at, byte pos, uint p1 = 2, uint p2 = 1) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (int)pos, Param1 = p1, Param2 = p2 },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Eulogia actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "Eulogia default enabled");
        var records = new List<string>
        {
            Header(1178u),
            World(0, [Npc(1, 0x4086u), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1, [Npc(1, 0x4086u, combat: true)]),
            World(10.5, [Npc(1, 0x4086u, 35331u, 10.5, combat: true, total: 5f)]),
            World(15.6, [Npc(1, 0x4086u, combat: true)]),
            Map(18.0, 0x4C, p1: 1, p2: 2),
            World(25.6, [Npc(1, 0x4086u, 35338u, 25.6, combat: true, total: 7f)]),
            World(35.0, [Npc(1, 0x4086u, dead: true, combat: true)]),
        };
        load(ID, records);
        Seek(26.5);
        Check(Has("bozja/af/enemy/") && Has("bozja/af/Quintessence") && dangers() >= 1, "Eulogia Quintessence preview + danger");
        Seek(36.0);
        Check(previews().Length == 0 && dangers() == 0, "Eulogia death releases outputs");
        Seek(26.5);
        Check(Has("bozja/af/Quintessence") && dangers() >= 1, "Eulogia reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Eulogia stop cleans owner");
        Console.WriteLine("PASS production Eulogia");
    }

    private static void RunRedGirl(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.redgirl";
        var center = new Vector3(845f, 0f, -851f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, float total = 4f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, center, 0f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(966u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"RedGirl actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "RedGirl default enabled");
        var records = new List<string>
        {
            Header(966u),
            World(0, [Npc(1, 0x32BBu), Npc(20, 0x233Cu), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1, [Npc(1, 0x32BBu, combat: true), Npc(20, 0x233Cu)]),
            World(2, [Npc(1, 0x32BBu, combat: true), Npc(20, 0x233Cu, 24584u, 2, total: 4f)]),
            World(7.0, [Npc(50, 0x32E9u, combat: true), Npc(20, 0x233Cu), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(8.0, [Npc(50, 0x32E9u, combat: true), Npc(90, 0x32BDu, combat: true), Npc(20, 0x233Cu)]),
            World(9.0, [Npc(90, 0x32BDu, combat: true), Npc(20, 0x233Cu), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(12.0, [Npc(90, 0x32BDu, dead: true, combat: true), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
        };
        load(ID, records);
        Seek(3.0);
        Check(Has("bozja/af/enemy/") && Has("bozja/af/GenerateBarrier1") && dangers() >= 1, "RedGirl GenerateBarrier1 preview + danger");
        Seek(13.0);
        Check(previews().Length == 0 && dangers() == 0, "RedGirl P2 death releases outputs");
        Seek(3.0);
        Check(Has("bozja/af/GenerateBarrier1") && dangers() >= 1, "RedGirl reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "RedGirl stop cleans owner");
        Console.WriteLine("PASS production RedGirl");
    }
}
