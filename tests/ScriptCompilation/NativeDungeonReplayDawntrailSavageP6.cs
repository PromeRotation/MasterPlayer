using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM12SLindwurm(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.lindwurmsavage";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false, bool targetable = true)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1327, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M12SLindwurm actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M12SLindwurm default enabled before load");
        load(id,
        [
            Header(1327),
            World(0, [Npc(1, 0x4AFBu), Npc(2, 0x4B02u, targetable: false), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, 4f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 21),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4AFBu, combat: true), Npc(2, 0x4B02u, targetable: false)]),
            World(2.0, [Npc(1, 0x4AFBu, action: 46237u, at: 2.0, total: 5.0f, combat: true), Npc(2, 0x4B02u, targetable: false)]),
            World(8.0, [Npc(1, 0x4AFBu, combat: true)]),
            World(10.0, [Npc(1, 0x4AFBu, dead: true, combat: true)]),
            World(12.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M12SLindwurm pre-pull isolation (P1 selected over untargetable P2)");
        Seek(2.5);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M12SLindwurm RavenousReach1 publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 46237 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M12SLindwurm suppresses RavenousReach1 cast while unrelated visual stays generic");
        Seek(2.1);
        Check(dangers() > 0 && Aoes() == 1, "M12SLindwurm reverse Seek restores active RavenousReach1 danger");
        Seek(10.5);
        Check(Aoes() == 0 && dangers() == 0, "M12SLindwurm cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M12SLindwurm stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M12SLindwurm actual DLL entry boundary RavenousReach1 dodge suppression reverse Seek death cleanup");
    }

    private static void RunM12S2TheLindwurm(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.lindwurmsavage";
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
            => Frame(1327, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M12S2TheLindwurm actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M12S2TheLindwurm default enabled before load");
        load(id,
        [
            Header(1327),
            World(0, [Npc(1, 0x4B02u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 21),
                Actor(102, 0, center + new Vector3(0f, 0f, -12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x4B02u, combat: true)]),
            World(10.2, [Npc(1, 0x4B02u, action: 46376u, at: 10.2, total: 5.0f, combat: true)]),
            World(15.2, [Npc(1, 0x4B02u, combat: true)]),
            World(24.7, [Npc(1, 0x4B02u, action: 46296u, at: 24.7, total: 3.0f, combat: true)]),
            World(27.7, [Npc(1, 0x4B02u, combat: true)]),
            World(28.0, [Npc(201, 0x233Cu, action: 46300u, at: 28.0, total: 3.0f, rot: 0f, combat: true)]),
            World(31.5, [Npc(1, 0x4B02u, combat: true)]),
            World(33.0, [Npc(1, 0x4B02u, dead: true, combat: true)]),
            World(35.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M12S2TheLindwurm pre-pull isolation");
        Seek(28.8);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M12S2TheLindwurm WingedScourge publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 46300 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M12S2TheLindwurm suppresses WingedScourge cast while unrelated visual stays generic");
        Seek(28.4);
        Check(dangers() > 0 && Aoes() == 1, "M12S2TheLindwurm reverse Seek restores active WingedScourge danger");
        Seek(33.5);
        Check(Aoes() == 0 && dangers() == 0, "M12S2TheLindwurm cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M12S2TheLindwurm stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M12S2TheLindwurm actual DLL entry boundary WingedScourge dodge suppression reverse Seek death cleanup");
    }
}
