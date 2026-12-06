using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM08SHowlingBlade(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.howlingsavage";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1263, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/dtsav/", StringComparison.Ordinal) && !pid.Contains("bozja/dtsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"M08SHowlingBlade actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M08SHowlingBlade default enabled before load");
        load(id,
        [
            Header(1263),
            World(0, [Npc(1, 0x4727u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4727u, combat: true)]),
            World(10.6, [Npc(1, 0x4727u, action: 41946u, at: 10.6, total: 1.6f, combat: true)]),
            World(12.2, [Npc(1, 0x4727u, combat: true)]),
            World(17.0, [Npc(1, 0x4727u, action: 41890u, at: 17.0, total: 6.0f, combat: true),
                Npc(201, 0x233Cu, action: 41904u, at: 17.0, total: 6.0f, combat: true)]),
            World(24.0, [Npc(1, 0x4727u, dead: true, combat: true)]),
            World(26.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M08SHowlingBlade pre-pull isolation");
        Seek(18.0);
        Check(Boundary() != null && Aoes() >= 1 && dangers() > 0,
            $"M08SHowlingBlade WindfangStonefang publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 41904 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M08SHowlingBlade suppresses WindfangCross cast while unrelated visual stays generic");
        Seek(17.5);
        Check(dangers() > 0 && Aoes() >= 1, "M08SHowlingBlade reverse Seek restores active WindfangStonefang danger");
        Seek(24.5);
        Check(Aoes() == 0 && dangers() == 0, "M08SHowlingBlade cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M08SHowlingBlade stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M08SHowlingBlade actual DLL entry boundary WindfangStonefang dodge suppression reverse Seek death cleanup");
    }

    private static void RunM09SVampFatale(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.vampfatalesavage";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1321, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/dtsav/", StringComparison.Ordinal) && !pid.Contains("bozja/dtsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"M09SVampFatale actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M09SVampFatale default enabled before load");
        load(id,
        [
            Header(1321),
            World(0, [Npc(1, 0x4ADFu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4ADFu, combat: true)]),
            World(5.5, [Npc(1, 0x4ADFu, action: 45956u, at: 5.5, total: 5.0f, combat: true)]),
            World(10.5, [Npc(1, 0x4ADFu, combat: true)]),
            World(15.6, [Npc(1, 0x4ADFu, action: 45914u, at: 15.6, total: 3.0f, combat: true),
                Npc(201, 0x233Cu, action: 45951u, at: 15.6, total: 5.0f, target: 101, combat: true)]),
            World(22.0, [Npc(1, 0x4ADFu, dead: true, combat: true)]),
            World(24.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M09SVampFatale pre-pull isolation");
        Seek(17.0);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M09SVampFatale Hardcore publishes boundary and tankbuster bait AOE (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 45951 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M09SVampFatale suppresses Hardcore cast while unrelated visual stays generic");
        Seek(16.5);
        Check(dangers() > 0 && Aoes() == 1, "M09SVampFatale reverse Seek restores active Hardcore danger");
        Seek(22.5);
        Check(Aoes() == 0 && dangers() == 0, "M09SVampFatale cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M09SVampFatale stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M09SVampFatale actual DLL entry boundary Hardcore dodge suppression reverse Seek death cleanup");
    }
}
