using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunPrishe(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.prishe";
        var center = new Vector3(800, 0, 400);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1248, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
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
                && (string)manager.ErrorMessage == "", $"Prishe actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Prishe default enabled before load");
        load(id,
        [
            Header(1248),
            World(0, [Npc(1, 0x4673), Npc(20, 0x233C),
                Actor(100, 0, new(805, 0, 400), classJob: 19), Actor(101, 0, new(795, 0, 400), classJob: 25)], true),
            World(1, [Npc(1, 0x4673, combat: true)]),
            World(2, [Npc(1, 0x4673, 40963, 2, combat: true, point: center, total: 5f)]),
            Map(3, 0x01, 0x00020001u),
            Map(3.5, 0x01, 0x00200010u),
            World(4, [Npc(1, 0x4673, 40950, 4, combat: true, point: center, total: 5f)]),
            World(6, [Npc(1, 0x4673, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/prishe/enemy"), "Prishe pre-pull isolation");
        Seek(2.2);
        Check(dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 40963 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Prishe consumed Holy suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(Has("bozja/aoe/"), "Prishe ArenaChanges warning published");
        Seek(4.2);
        Check(!(bool)Boundary().Contains(new Vector3(768, 0, 432), 0f)
            && (bool)Boundary().Contains(center, 0f)
            && Has("bozja/prishe/movement/")
            && dangers() >= 1,
            "Prishe ENVC00020001 bounds and AuroralUppercut published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Prishe death releases outputs");
        Seek(4.2);
        Check(Has("bozja/prishe/movement/") && !(bool)Boundary().Contains(new Vector3(768, 0, 432), 0f),
            "Prishe reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Prishe stop cleans owner");
        Console.WriteLine("PASS production Prishe");
    }

    private static void RunFafnir(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.fafnir";
        var center = new Vector3(-500, 0, 600);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1248, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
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
                && (string)manager.ErrorMessage == "", $"Fafnir actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Fafnir default enabled before load");
        load(id,
        [
            Header(1248),
            World(0, [Npc(1, 0x41E5), Npc(20, 0x233C), Npc(50, 0x41E9, point: center + new Vector3(10, 0, 0)),
                Actor(100, 0, new(-495, 0, 600)), Actor(101, 0, new(-505, 0, 600))], true),
            World(1, [Npc(1, 0x41E5, combat: true)]),
            World(1.2, [Npc(1, 0x41E5, 41114, 1.2, combat: true, point: center, total: 5f)]),
            Map(2, 0x22, 0x00020001u),
            Icon(3, 1, 568, 101),
            Icon(4, 1, 342, 101),
            World(6, [Npc(1, 0x41E5, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/fafnir/enemy/"), "Fafnir pre-pull isolation");
        Seek(1.5);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 41114 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Fafnir consumed SpikeFlail suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(!(bool)Boundary().Contains(new Vector3(-467, 0, 600), 0f)
            && (bool)Boundary().Contains(center, 0f)
            && Has("bozja/fafnir/baleful/")
            && dangers() >= 1,
            "Fafnir DefaultArena bounds and BalefulBreath published");
        Seek(4.2);
        Check(Has("bozja/fafnir/spike/") && dangers() >= 2, "Fafnir SharpSpike published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Fafnir death releases outputs");
        Seek(3.2);
        Check(Has("bozja/fafnir/baleful/") && !(bool)Boundary().Contains(new Vector3(-467, 0, 600), 0f),
            "Fafnir reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Fafnir stop cleans owner");
        Console.WriteLine("PASS production Fafnir");
    }
}
