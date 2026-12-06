using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFaithboundKirin(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.faithbound-kirin";
        var center = new Vector3(-850, 0, 780);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1304, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"FaithboundKirin actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "FaithboundKirin default enabled before load");
        load(id,
        [
            Header(1304),
            World(0, [Npc(1, 0x493C), Npc(20, 0x233C), Npc(25, 0x4A21, point: new(-860, 0, 780)),
                Actor(100, 0, new(-845, 0, 780), classJob: 19), Actor(101, 0, new(-840, 0, 780), classJob: 24)], true),
            World(1, [Npc(1, 0x493C, combat: true)]),
            World(2, [Npc(1, 0x493C, 45044, 2, combat: true, total: 5f)]),
            Map(3, 0x3E, 0x00020001u),
            Map(3.5, 0x52, 0x00020001u),
            World(4, [Npc(1, 0x493C, combat: true), Npc(20, 0x233C, 44337, 4, point: center, total: 5f)]),
            World(6, [Npc(1, 0x493C, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/kirin/enemy/"), "FaithboundKirin pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 45044 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "FaithboundKirin consumed CrimsonRiddle suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(!(bool)Boundary().Contains(new Vector3(-850, 0, 752.5f), 0f)
            && (bool)Boundary().Contains(center, 0f), "FaithboundKirin Byakko bounds applied");
        Seek(4.2);
        Check(Has("bozja/aoe/") && dangers() >= 2, "FaithboundKirin DeadlyHold and MidwinterMarch published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "FaithboundKirin death releases outputs");
        Seek(4.2);
        Check(Has("bozja/aoe/") && dangers() >= 2, "FaithboundKirin reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "FaithboundKirin stop cleans owner");
        Console.WriteLine("PASS production FaithboundKirin");
    }

    private static void RunEaldnarche(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.ealdnarche";
        var center = new Vector3(800, 0, -800);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1304, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong source, uint marker, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = source, TargetId = target, MarkerId = marker, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ealdnarche actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Ealdnarche default enabled before load");
        load(id,
        [
            Header(1304),
            World(0, [Npc(1, 0x460F), Npc(20, 0x233C),
                Actor(100, 0, new(805, 0, -800)), Actor(101, 0, new(792, 0, -800))], true),
            World(1, [Npc(1, 0x460F, combat: true)]),
            World(2, [Npc(1, 0x460F, 44365, 2, combat: true, total: 5f)]),
            Map(3, 0x1A, 0x02000004u),
            World(3.5, [Npc(1, 0x460F, 44395, 3.5, combat: true, total: 5f),
                Npc(20, 0x233C, 44384, 3.5, point: center + new Vector3(12, 0, 0), total: 5f)]),
            Icon(4, 1, 608, 101),
            World(6, [Npc(1, 0x460F, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/eald/enemy"), "Ealdnarche pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 44365 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Ealdnarche consumed CronosSlingCircle suppressed while unconsumed stays generic");
        Seek(3.8);
        Check(!(bool)Boundary().Contains(new Vector3(784, 0, -816), 0f)
            && (bool)Boundary().Contains(center, 0f)
            && Has("bozja/eald/movement/")
            && dangers() >= 2,
            "Ealdnarche tile removal bounds and TornadoPull published");
        Seek(4.2);
        Check(Has("bozja/eald/bait/StellarBurst/") && dangers() >= 2, "Ealdnarche StellarBurst published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Ealdnarche death releases outputs");
        Seek(3.8);
        Check(Has("bozja/eald/movement/") && !(bool)Boundary().Contains(new Vector3(784, 0, -816), 0f),
            "Ealdnarche reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ealdnarche stop cleans owner");
        Console.WriteLine("PASS production Ealdnarche");
    }
}
