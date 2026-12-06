using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM04SWickedThunder(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.wickedthundersavage";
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
            => Frame(1232, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M04SWickedThunder actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M04SWickedThunder default enabled before load");
        load(id,
        [
            Header(1232),
            World(0, [Npc(1, 0x43AAu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x43AAu, combat: true)]),
            World(10.5, [Npc(1, 0x43AAu, action: 38383u, at: 10.5, total: 5f, combat: true)]),
            World(15.6, [Npc(1, 0x43AAu, combat: true)]),
            World(32.5, [Npc(1, 0x43AAu, action: 36335u, at: 32.5, total: 6f, combat: true),
                Npc(201, 0x233Cu, action: 38377u, at: 32.5, total: 7f, pos: new Vector3(95f, 0f, 80f), combat: true)]),
            World(42.0, [Npc(1, 0x43AAu, dead: true, combat: true)]),
            World(44.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M04SWickedThunder pre-pull isolation");
        Seek(34.0);
        Check(Boundary() != null && Aoes() == 1 && dangers() > 0,
            $"M04SWickedThunder BewitchingFlight publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 38377 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M04SWickedThunder suppresses BewitchingFlight cast while unrelated visual stays generic");
        Seek(33.5);
        Check(dangers() > 0 && Aoes() == 1, "M04SWickedThunder reverse Seek restores active BewitchingFlight danger");
        Seek(42.5);
        Check(Aoes() == 0 && dangers() == 0, "M04SWickedThunder cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M04SWickedThunder stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M04SWickedThunder actual DLL entry boundary BewitchingFlight dodge suppression reverse Seek death cleanup");
    }

    private static void RunM06SSugarRiot(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.sugarriotsavage";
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
            => Frame(1259, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"M06SSugarRiot actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M06SSugarRiot default enabled before load");
        load(id,
        [
            Header(1259),
            World(0, [Npc(1, 0x479Fu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(3f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 12f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x479Fu, combat: true)]),
            World(6.2, [Npc(1, 0x479Fu, action: 42684u, at: 6.2, total: 5f, combat: true)]),
            World(11.3, [Npc(1, 0x479Fu, combat: true)]),
            World(18.0, [Npc(1, 0x479Fu, action: 42641u, at: 18.0, total: 5f, combat: true)]),
            World(26.0, [Npc(1, 0x479Fu, dead: true, combat: true)]),
            World(28.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M06SSugarRiot pre-pull isolation");
        Seek(19.5);
        Check(Boundary() != null && Aoes() == 2 && dangers() > 0,
            $"M06SSugarRiot ColorRiot publishes boundary and 2 tankbuster bait AOEs (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 42641 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M06SSugarRiot suppresses ColorRiot cast while unrelated visual stays generic");
        Seek(19.0);
        Check(dangers() > 0 && Aoes() == 2, "M06SSugarRiot reverse Seek restores active ColorRiot danger");
        Seek(26.5);
        Check(Aoes() == 0 && dangers() == 0, "M06SSugarRiot cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M06SSugarRiot stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M06SSugarRiot actual DLL entry boundary ColorRiot dodge suppression reverse Seek death cleanup");
    }
}
