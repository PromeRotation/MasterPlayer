using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDuel2Lyon(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.bozja.south";
        var center = new Vector3(211f, 0f, 380f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, uint stackedStatus = 0, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true, stackedStatus: stackedStatus, tethers: tethers);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(920, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Tether(double at, ulong source, uint tid, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = source, TargetId = target, TetherId = tid, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel2Lyon actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Duel2Lyon host script default enabled");
        load(id,
        [
            Header(920),
            World(0, [Npc(1, 0x2E8D), Actor(100, 0, new(211f, 0f, 390f))], true),
            World(1, [Npc(1, 0x2E8D, combat: true)]),
            World(2, [Npc(1, 0x2E8D, 20800, 2, combat: true, point: center, total: 5f, stackedStatus: 206u)]),
            World(3, [Npc(1, 0x2E8D, combat: true), Npc(25, 0x1EB02F, point: center)]),
            World(4, [Npc(1, 0x2E8D, 20811, 4, combat: true, point: center, total: 5f,
                tethers: [new { Id = 5u, TargetId = 100UL }])]),
            Tether(4.05, 1, 5u, 100),
            World(6, [Npc(1, 0x2E8D, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/duel/enemy"), "Duel2Lyon pre-pull isolation");
        Seek(1.2);
        Check((bool)Boundary().Contains(new Vector3(233f, 0f, 380f), 0f), "Duel2Lyon 24.5f start arena");
        Seek(2.2);
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 20800 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Duel2Lyon consumed Enaero/ArenaChange suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(!(bool)Boundary().Contains(new Vector3(233f, 0f, 380f), 0f) && (bool)Boundary().Contains(center, 0f),
            "Duel2Lyon 0x1EB02F shrinks arena to 20f");
        Seek(4.2);
        Check(Has("bozja/duel/movement/") && Has("bozja/duel/bait/") && dangers() >= 2,
            "Duel2Lyon WindsPeakKB movement and DynasticFlame bait published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Duel2Lyon death releases outputs");
        Seek(4.2);
        Check(Has("bozja/duel/movement/") && Has("bozja/duel/bait/")
            && !(bool)Boundary().Contains(new Vector3(233f, 0f, 380f), 0f), "Duel2Lyon reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Duel2Lyon stop cleans owner");
        Console.WriteLine("PASS production Duel2Lyon");
    }

    private static void RunDuel3Sartauvoir(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.bozja.south";
        var center = new Vector3(-15f, 0f, 145f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(920, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Obstacles() => ((IEnumerable)runtime.Manager.BuildSnapshot(runtime.CurrentTime).HardObstacles).Cast<object>().Count();
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel3Sartauvoir actual routing {at}: {manager.ErrorMessage}");
        }

        load(id,
        [
            Header(920),
            World(0, [Npc(1, 0x2E6E), Npc(28, 0x2E6F, point: center + new Vector3(2, 0, 2)), Actor(100, 0, new(-11f, 0f, 149f))], true),
            World(1, [Npc(1, 0x2E6E, combat: true), Actor(100, 0, new(-11f, 0f, 149f), stackedStatus: 18u)]),
            World(2, [Npc(1, 0x2E6E, 20635, 2, combat: true, point: center, total: 5f)]),
            World(4, [Npc(1, 0x2E6E, dead: true, combat: true)]),
            World(5, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Obstacles() == 0 && Has("bozja/duel/enemy"), "Duel3Sartauvoir pre-pull isolation");
        Seek(1.2);
        Check(Obstacles() == 1 && dangers() == 0 && Has("bozja/aoe/"), "Duel3Sartauvoir pre-existing SearingWind obstacle only");
        Seek(2.2);
        Check(Has("bozja/duel/movement/") && dangers() >= 1 && Obstacles() == 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 20635 }),
            "Duel3Sartauvoir Backdraft SDF movement and suppressed generic dodge");
        Seek(4.2);
        Check(previews().Length == 0 && dangers() == 0 && Obstacles() == 0, "Duel3Sartauvoir death releases outputs");
        Seek(2.2);
        Check(Has("bozja/duel/movement/") && Obstacles() == 1, "Duel3Sartauvoir reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0 && Obstacles() == 0, "Duel3Sartauvoir stop cleans owner");
        Console.WriteLine("PASS production Duel3Sartauvoir");
    }

    private static void RunDuel6Lyon(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.zadnor";
        var center = new Vector3(50f, 0f, -410f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, uint stackedStatus = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true, stackedStatus: stackedStatus);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(975, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel6Lyon actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Duel6Lyon Zadnor host script default enabled");
        load(id,
        [
            Header(975),
            World(0, [Npc(1, 0x31C1), Npc(21, 0x2E8F, point: center + new Vector3(-6, 0, -6)), Actor(100, 0, new(50f, 0f, -402f))], true),
            World(1, [Npc(1, 0x31C1, combat: true, stackedStatus: 2547u)]),
            World(2, [Npc(1, 0x31C1, 23850, 2, combat: true, point: center, total: 5f),
                Npc(21, 0x2E8F, 23854, 2, combat: true, point: center + new Vector3(-6, 0, -6), total: 11f)]),
            World(3, [Npc(1, 0x31C1, 23836, 3, combat: true, point: center, total: 6f)]),
            World(4, [Npc(1, 0x31C1, 23843, 4, combat: true, point: center, total: 2f)]),
            World(6, [Npc(1, 0x31C1, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/duel/enemy"), "Duel6Lyon pre-pull isolation");
        Seek(1.2);
        Check((bool)Boundary().Contains(center, 0f) && !(bool)Boundary().Contains(new Vector3(72f, 0f, -410f), 0f),
            "Duel6Lyon R20 circle arena");
        Seek(2.2);
        Check(Has("bozja/duel/movement/") && dangers() >= 2
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 23850 })
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 23854 }),
            "Duel6Lyon WindsPeakKB movement and FlamesMeet published");
        Seek(4.2);
        Check(Has("bozja/aoe/") && dangers() >= 1, "Duel6Lyon TasteOfBlood + DuelOrDie AOE");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Duel6Lyon death releases outputs");
        Seek(2.2);
        Check(Has("bozja/duel/movement/") && dangers() >= 2, "Duel6Lyon reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Duel6Lyon stop cleans owner");
        Console.WriteLine("PASS production Duel6Lyon");
    }
}
