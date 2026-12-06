using System.Collections;
using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunC011NSilkie(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssSilkieCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC011SSilkie(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssSilkieCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC012NGladiator(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssGladiatorCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC012SGladiator(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssGladiatorCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC013NShadowcaster(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssShadowcasterCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC013SShadowcaster(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC01AssShadowcasterCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static string C01AssNativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 100, ulong[]? targets = null)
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

    private static void RunC01AssSilkieCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1076u : 1075u;
        var id = savage ? "masterplayer.criterion.c011ssilkie" : "masterplayer.criterion.c011nsilkie";
        var oid = savage ? 0x39F5u : 0x39F2u;
        var puffOid = savage ? 0x39F6u : 0x39F3u;
        var center = new Vector3(-335f, 0f, -155f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100, uint status = 0, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                stackedStatus: status, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        var plugin = manager.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var vis = plugin.GetType().GetProperty("AoeVisibility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(plugin)!;
        bool HasLine(string key) => ((IEnumerable)vis.GetType().GetMethod("GetLines")!.Invoke(vis, null)!).Cast<object>()
            .Any(l => ((string)ReadQuestReplay(l, "Id")!).Contains(key));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C011Silkie actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var fizzleAid = savage ? 30589u : 30554u;
        var coneAid = savage ? 30592u : 30557u;
        var dustAid = savage ? 30607u : 30572u;
        var puffPos = center + new Vector3(-6f, 0f, -6f);
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Npc(30, puffOid, point: puffPos), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true), Npc(30, puffOid, point: puffPos, status: 3305u)]),
            World(2, [Npc(1, oid, savage ? 30588u : 30553u, 2, combat: true, total: 3f)]),
            CastEvent(2, 1, savage ? 30588u : 30553u, 3f, center),
            World(5.1, [Npc(1, oid, combat: true)]),
            World(6.0, [Npc(1, oid, fizzleAid, 6, combat: true, total: 4f), Npc(20, 0x233Cu, coneAid, 6, combat: true, total: 5f)]),
            CastEvent(6, 1, fizzleAid, 4f, center),
            CastEvent(6, 20, coneAid, 5f, center),
            C01AssNativeEffect(11.1, 20, coneAid, 1, center),
            World(11.2, [Npc(1, oid, combat: true)]),
            World(12.0, [Npc(1, oid, dustAid, 12, combat: true, total: 5f), Actor(100, 0, center + new Vector3(0f, 0f, 10f), classJob: 24)]),
            CastEvent(12, 1, dustAid, 5f, center),
            World(18.0, [Npc(1, oid, dead: true, combat: true)]),
            World(19.0, []),
        };
        load(id, records);

        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c01ass/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        var tl = TimelineObj();
        Check((bool)Boundary().Contains(center, 0f) && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death")
            && ((ICollection)ReadQuestReplay(tl, "Entries")!).Count > 0 && Has("bozja/c01ass/silkie/puff/"),
            $"{id} active timeline & PuffTracker preview");
        Seek(6.2);
        Check(Has("bozja/aoe/") && dangers() >= 1, $"{id} FizzlingDuster AOE & danger zone");
        Seek(12.2);
        Check(HasLine("bozja/c01ass/silkie/kb/"), $"{id} DustBluster knockback line preview");
        Seek(18.2);
        Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
        Seek(6.2);
        Check(Has("bozja/aoe/") && dangers() >= 1, $"{id} reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
        Console.WriteLine($"PASS production {(savage ? "C011SSilkie" : "C011NSilkie")}");
    }

    private static void RunC01AssGladiatorCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1076u : 1075u;
        var id = savage ? "masterplayer.criterion.c012sgladiator" : "masterplayer.criterion.c012ngladiator";
        var oid = savage ? 0x3A10u : 0x39A5u;
        var center = new Vector3(-35f, 0f, -271f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C012Gladiator actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var flashAid = savage ? 30643u : 30321u;
        var specterAid = savage ? 30645u : 30323u;
        var frontAid = savage ? 30621u : 30299u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19), Actor(101, 0, center + new Vector3(3f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(2, [Npc(1, oid, flashAid, 2, combat: true, total: 4f)]),
            CastEvent(2, 1, flashAid, 4f, center),
            World(6.5, [Npc(1, oid, combat: true)]),
            World(7.0, [Npc(1, oid, specterAid, 7, combat: true, total: 3f)]),
            CastEvent(7, 1, specterAid, 3f, center),
            World(10.5, [Npc(1, oid, combat: true), Npc(20, 0x233Cu, frontAid, 10.5, combat: true, total: 5f)]),
            CastEvent(10.5, 20, frontAid, 5f, center),
            World(17.0, [Npc(1, oid, dead: true, combat: true)]),
            World(18.0, []),
        };
        load(id, records);

        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c01ass/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        var tl = TimelineObj();
        Check((bool)Boundary().Contains(center, 0f) && !(bool)Boundary().Contains(center + new Vector3(25f, 0f, 0f), 0f)
            && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death"),
            $"{id} R19.5 square arena & active timeline");
        Seek(10.7);
        Check(Has("bozja/aoe/") && dangers() >= 1, $"{id} RushOfMightFront AOE & danger");
        Seek(17.2);
        Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
        Seek(10.7);
        Check(Has("bozja/aoe/") && dangers() >= 1, $"{id} reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
        Console.WriteLine($"PASS production {(savage ? "C012SGladiator" : "C012NGladiator")}");
    }

    private static void RunC01AssShadowcasterCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1076u : 1075u;
        var id = savage ? "masterplayer.criterion.c013sshadowcaster" : "masterplayer.criterion.c013nshadowcaster";
        var oid = savage ? 0x39E1u : 0x39AAu;
        var ballOid = savage ? 0x39E4u : 0x39B0u;
        var center = new Vector3(289f, 0f, -105f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100, ulong targetId = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, targetId: targetId, subKind: 5, isEnemy: true);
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
                && (string)manager.ErrorMessage == "", $"C013Shadowcaster actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var showAid = savage ? 30405u : 29871u;
        var fractureAid = savage ? 30404u : 29869u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid, targetId: 100), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1, [Npc(1, oid, combat: true, targetId: 100)]),
            World(2, [Npc(1, oid, showAid, 2, combat: true, total: 4f, targetId: 100)]),
            CastEvent(2, 1, showAid, 4f, center),
            World(6.5, [Npc(1, oid, combat: true, targetId: 100)]),
            World(7.0, [Npc(1, oid, 29841u, 7, combat: true, total: 3f, targetId: 100)]),
            CastEvent(7, 1, 29841u, 3f, center),
            World(10.5, [Npc(1, oid, combat: true, targetId: 100)]),
            World(11.0, [Npc(1, oid, 29844u, 11, combat: true, total: 3f, targetId: 100)]),
            CastEvent(11, 1, 29844u, 3f, center),
            World(14.5, [Npc(1, oid, combat: true, targetId: 100), Npc(30, ballOid, point: center + new Vector3(-5f, 0f, -5f))]),
            World(15.0, [Npc(1, oid, 29872u, 15, combat: true, total: 3f, targetId: 100)]),
            CastEvent(15, 1, 29872u, 3f, center),
            World(19.0, [Npc(1, oid, combat: true, targetId: 100)]),
            C01AssNativeEffect(19.1, 1, savage ? 30406u : 29873u, 1, center, targets: [100UL]),
            C01AssNativeEffect(19.2, 30, savage ? 30395u : 29840u, 2, center),
            C01AssNativeEffect(19.3, 1, savage ? 30407u : 29874u, 3, center, targets: [100UL]),
            World(20.0, [Npc(1, oid, 29875u, 20, combat: true, total: 2f, targetId: 100)]),
            CastEvent(20, 1, 29875u, 2f, center),
            World(22.5, [Npc(1, oid, combat: true, targetId: 100)]),
            C01AssNativeEffect(22.6, 1, savage ? 30408u : 29876u, 4, center, targets: [100UL]),
            C01AssNativeEffect(22.7, 1, savage ? 30409u : 29877u, 5, center, targets: [100UL]),
            World(23.0, [Npc(1, oid, fractureAid, 23, combat: true, total: 4f, targetId: 100)]),
            CastEvent(23, 1, fractureAid, 4f, center),
            World(28.0, [Npc(1, oid, dead: true, combat: true)]),
            World(29.0, []),
        };
        load(id, records);

        Seek(0.1);
        Check(dangers() == 0 && Has("bozja/c01ass/enemy"), $"{id} pre-pull isolation");
        Seek(1.2);
        var tl = TimelineObj();
        Check((bool)Boundary().Contains(center, 0f) && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death"),
            $"{id} active arena & timeline");
        Seek(23.2);
        Check(Has("bozja/c01ass/shadow/fracture/") && dangers() >= 1, $"{id} FiresteelFracture outline & danger");
        Seek(28.2);
        Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
        Seek(23.2);
        Check(Has("bozja/c01ass/shadow/fracture/") && dangers() >= 1, $"{id} reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
        Console.WriteLine($"PASS production {(savage ? "C013SShadowcaster" : "C013NShadowcaster")}");
    }
}
