using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM10STheXtremes(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.xtremessavage";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 101, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1323, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M10STheXtremes actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M10STheXtremes default enabled before load");
        load(id,
        [
            Header(1323),
            World(0, [Npc(1, 0x4B57u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 24),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 21),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4B57u, combat: true)]),
            World(9.3, [Npc(1, 0x4B57u, action: 46518u, at: 9.3, total: 5.0f, target: 101, combat: true)]),
            World(15.0, [Npc(1, 0x4B57u, combat: true)]),
            World(20.0, [Npc(1, 0x4B57u, dead: true, combat: true)]),
            World(22.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M10STheXtremes pre-pull isolation");
        Seek(11.0);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M10STheXtremes HotImpact publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 46518 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M10STheXtremes suppresses HotImpact cast while unrelated visual stays generic");
        Seek(10.5);
        Check(dangers() > 0 && Aoes() == 1, "M10STheXtremes reverse Seek restores active HotImpact danger");
        Seek(20.5);
        Check(Aoes() == 0 && dangers() == 0, "M10STheXtremes cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M10STheXtremes stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M10STheXtremes actual DLL entry boundary HotImpact dodge suppression reverse Seek death cleanup");
    }

    private static void RunM11STheTyrant(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.tyrantsavage";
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
            => Frame(1325, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M11STheTyrant actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M11STheTyrant default enabled before load");
        load(id,
        [
            Header(1325),
            World(0, [Npc(1, 0x4AECu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4AECu, combat: true)]),
            World(2.0, [Npc(1, 0x4AECu, action: 46086u, at: 2.0, total: 5.0f, combat: true)]),
            World(7.0, [Npc(1, 0x4AECu, combat: true)]),
            World(9.0, [Npc(201, 0x233Cu, action: 46099u, at: 9.0, total: 5.0f, combat: true)]),
            World(15.0, [Npc(1, 0x4AECu, dead: true, combat: true)]),
            World(17.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M11STheTyrant pre-pull isolation");
        Seek(10.5);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M11STheTyrant Cometite publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 46099 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M11STheTyrant suppresses Cometite cast while unrelated visual stays generic");
        Seek(10.0);
        Check(dangers() > 0 && Aoes() == 1, "M11STheTyrant reverse Seek restores active Cometite danger");
        Seek(15.5);
        Check(Aoes() == 0 && dangers() == 0, "M11STheTyrant cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M11STheTyrant stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M11STheTyrant actual DLL entry boundary Cometite dodge suppression reverse Seek death cleanup");
    }
}
