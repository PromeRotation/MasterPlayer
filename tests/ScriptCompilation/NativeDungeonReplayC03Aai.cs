using System.Collections;
using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunC031NKetuduke(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiKetudukeCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC031SKetuduke(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiKetudukeCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC032NLala(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiLalaCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC032SLala(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiLalaCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC033NStatice(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiStaticeCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC033SStatice(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC03AaiStaticeCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static string C03AaiNativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 0, params ulong[] targets)
        => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = source,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                TargetPosition = Pose(point),
                GlobalSequence = seq,
                Targets = targets ?? Array.Empty<ulong>(),
                Timestamp = Start.AddSeconds(at),
            },
        });

    private static void RunC03AaiKetudukeCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1180u : 1179u;
        var id = savage ? "masterplayer.criterion.c031sketuduke" : "masterplayer.criterion.c031nketuduke";
        var oid = savage ? 0x40A3u : 0x409Cu;
        var rectOid = savage ? 0x40A5u : 0x409Eu;
        var center = new Vector3(0f, 0f, 0f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C031Ketuduke actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var net1Aoe = savage ? 35549u : 35502u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(9.4, [Npc(1, oid, 35540u, 9.4, combat: true, total: 5f)]),
            World(14.5, [Npc(1, oid, combat: true)]),
            C03AaiNativeEffect(15.5, 20, savage ? 35565u : 35541u, 1, center),
            World(24.0, [Npc(1, oid, 35496u, 24.0, combat: true, total: 2.2f)]),
            World(26.3, [Npc(1, oid, combat: true), Npc(40, rectOid, point: center + new Vector3(-15f, 0f, -15f))]),
            World(29.3, [Npc(1, oid, 35501u, 29.3, combat: true, total: 4.1f), Npc(40, rectOid, point: center + new Vector3(-15f, 0f, -15f))]),
            World(33.5, [Npc(1, oid, combat: true), Npc(40, rectOid, point: center + new Vector3(-15f, 0f, -15f))]),
            C03AaiNativeEffect(34.4, 20, net1Aoe, 2, center),
            World(34.6, [Npc(1, oid, combat: true), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24,
                stackedStatus: 3743u, statusParam: 0, statusExpiresAt: Start.AddSeconds(60))]),
            World(42.0, [Npc(1, oid, dead: true, combat: true)]),
        };
        load(id, records);
        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c03aai/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        Check(TimelineObj() != null && (bool)Boundary().Contains(center + new Vector3(19.5f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(20.5f, 0f, 0f), 0f), $"{id} timeline and square bounds mismatch");
        Seek(26.5);
        Check(Has("bozja/aoe/") && dangers() == 0, $"{id} SpringCrystalsRectMove non-risky visual preview mismatch");
        Seek(42.2);
        Check(dangers() == 0 && previews().Length == 0, $"{id} death cleanup mismatch");
        stop();
        Console.WriteLine($"PASS production C031{(savage ? "S" : "N")}Ketuduke: actual-DLL replay verified timeline, bounds, non-risky crystals, and reset");
    }

    private static void RunC03AaiLalaCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1180u : 1179u;
        var id = savage ? "masterplayer.criterion.c032slala" : "masterplayer.criterion.c032nlala";
        var oid = savage ? 0x40DCu : 0x403Eu;
        var center = new Vector3(200f, 0f, 0f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C032Lala actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var inferno = savage ? 35845u : 34990u;
        var add3 = savage ? 35808u : 34953u;
        var blightFront = savage ? 35810u : 34955u;
        var blightAoe = savage ? 35814u : 34959u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(5.4, [Npc(1, oid, inferno, 5.4, combat: true, total: 5f)]),
            World(10.5, [Npc(1, oid, combat: true)]),
            C03AaiNativeEffect(10.6, 1, inferno, 1, center),
            World(15.0, [Npc(1, oid, add3, 15.0, combat: true, total: 3f)]),
            World(18.1, [Npc(1, oid, combat: true)]),
            World(20.2, [Npc(1, oid, blightFront, 20.2, combat: true, total: 6f), Npc(20, 0x233Cu, blightAoe, 20.3, combat: true, total: 6f)]),
            World(27.0, [Npc(1, oid, dead: true, combat: true)]),
        };
        load(id, records);
        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c03aai/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        Check(TimelineObj() != null && (bool)Boundary().Contains(center + new Vector3(19.5f, 0f, 0f), 0f), $"{id} timeline/bounds mismatch");
        Seek(21.0);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} ArcaneBlight AOE missing");
        Seek(27.2);
        Check(dangers() == 0 && previews().Length == 0, $"{id} death cleanup mismatch");
        stop();
        Console.WriteLine($"PASS production C032{(savage ? "S" : "N")}Lala: actual-DLL replay verified timeline, bounds, ArcaneBlight, and reset");
    }

    private static void RunC03AaiStaticeCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1180u : 1179u;
        var id = savage ? "masterplayer.criterion.c033sstatice" : "masterplayer.criterion.c033nstatice";
        var oid = savage ? 0x4065u : 0x405Du;
        var center = new Vector3(-200f, 0f, 0f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C033Statice actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var aero = savage ? 35174u : 35145u;
        var reload = savage ? 35175u : 35146u;
        var trap1 = savage ? 36124u : 36122u;
        var trig = savage ? 35176u : 35147u;
        var trigAoe = savage ? 35177u : 35148u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(8.4, [Npc(1, oid, aero, 8.4, combat: true, total: 5f)]),
            World(13.5, [Npc(1, oid, combat: true)]),
            C03AaiNativeEffect(13.6, 1, aero, 1, center),
            World(19.3, [Npc(1, oid, reload, 19.3, combat: true, total: 4f)]),
            World(23.4, [Npc(1, oid, combat: true)]),
            C03AaiNativeEffect(24.4, 1, 35110u, 2, center),
            World(34.1, [Npc(1, oid, trap1, 34.1, combat: true, total: 4f)]),
            World(38.2, [Npc(1, oid, combat: true)]),
            C03AaiNativeEffect(42.3, 20, savage ? 35191u : 35162u, 3, center),
            World(44.4, [Npc(1, oid, trig, 44.4, combat: true, total: 4.3f), Npc(20, 0x233Cu, trigAoe, 44.5, combat: true, total: 5f)]),
            World(50.0, [Npc(1, oid, dead: true, combat: true)]),
        };
        load(id, records);
        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c03aai/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        Check(TimelineObj() != null && (int)Boundary().Kind == 0 && Math.Abs((float)Boundary().Radius - 20f) < 0.2f, $"{id} timeline/circle bounds mismatch");
        Seek(45.0);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} TriggerHappy AOE missing");
        Seek(50.2);
        Check(dangers() == 0 && previews().Length == 0, $"{id} death cleanup mismatch");
        stop();
        Console.WriteLine($"PASS production C033{(savage ? "S" : "N")}Statice: actual-DLL replay verified timeline, circle bounds, TriggerHappy, and reset");
    }
}
