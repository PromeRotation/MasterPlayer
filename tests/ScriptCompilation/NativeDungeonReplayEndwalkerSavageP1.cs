using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP1SErichthonios(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p1s";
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
            => Frame(1003, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/ewsav/", StringComparison.Ordinal)
                && !pid.Contains("bozja/ewsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/enemy/", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal)
                && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal)
                && !pid.Contains("/proj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal)
                && !pid.Contains("/p1s/", StringComparison.Ordinal);
        });
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P1SErichthonios actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P1SErichthonios default enabled before load");
        load(id,
        [
            Header(1003),
            World(0, [Npc(1, 0x3522u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3522u, action: 26153u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3522u, combat: true)]),
            World(7, [Npc(1, 0x3522u, action: 26149u, at: 7, total: 3f, combat: true)]),
            World(10.5, [Npc(1, 0x3522u, combat: true)]),
            World(11, [Npc(1, 0x3522u, action: 26154u, at: 11, total: 5f, combat: true)]),
            World(12, [Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21, stackedStatus: 2744u),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19, stackedStatus: 2745u)]),
            World(16.5, [Npc(1, 0x3522u, combat: true),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19)]),
            World(17, [Npc(1, 0x3522u, action: 26102u, at: 17, total: 11.5f, combat: true)]),
            World(29, [Npc(1, 0x3522u, combat: true)]),
            World(33, [Npc(1, 0x3522u, dead: true, combat: true)]),
            World(34, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && !Has("bozja/ewsav/fg/") && Has("bozja/ewsav/primary"), "P1SErichthonios pre-pull isolation");
        Seek(29.2);
        Check((bool)Boundary().Contains(new Vector3(119f, 0f, 119f), 0f) && !(bool)Boundary().Contains(new Vector3(121f, 0f, 121f), 0f),
            "P1SErichthonios active Square(20) corner inside bounds");
        Check(Aoes() > 0, $"P1SErichthonios Flails active (aoes={Aoes()})");
        Seek(33.2);
        Check(Aoes() == 0 && dangers() == 0, "P1SErichthonios cleanup on boss death");
        stop();
    }

    private static void RunP2SHippokampos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p2s";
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
            => Frame(1005, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "MapEffect",
            type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/ewsav/", StringComparison.Ordinal)
                && !pid.Contains("bozja/ewsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal)
                && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P2SHippokampos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P2SHippokampos default enabled before load");
        load(id,
        [
            Header(1005),
            World(0, [Npc(1, 0x359Bu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x359Bu, action: 26675u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x359Bu, combat: true)]),
            World(7, [Npc(1, 0x359Bu, action: 26674u, at: 7, total: 5f, target: 100, combat: true)]),
            World(12.5, [Npc(1, 0x359Bu, combat: true)]),
            Map(13.0, 2, 0x00200010u),
            Map(13.2, 0, 0x00200010u),
            Map(20.0, 0, 0x00020001u),
            World(22.0, [Npc(1, 0x359Bu, dead: true, combat: true)]),
            World(23.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && !Has("bozja/ewsav/fg/") && Has("bozja/ewsav/primary"), "P2SHippokampos pre-pull isolation");
        Seek(8.0);
        Check(Has("bozja/ewsav/fg/DoubledImpact"), "P2SHippokampos DoubledImpact tank foreground outline active");
        Seek(14.0);
        Check(dangers() > 0 && Has("SewageDeluge"), $"P2SHippokampos SewageDeluge publishes flood hazard (dangers={dangers()})");
        Seek(20.5);
        Check(!(bool)Boundary().Contains(new Vector3(109.5f, 0f, 90.5f), 0f), "P2SHippokampos SewageDeluge switches to flooded Clipper bounds");
        Seek(22.2);
        Check(Aoes() == 0 && dangers() == 0, "P2SHippokampos cleanup on boss death");
        stop();
    }

    private static void RunP3SPhoinix(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p3s";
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
            => Frame(1007, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string Effect(double at, ulong src, uint action, ulong mainTarget = 100, ulong[]? targets = null) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = src,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = mainTarget,
                GlobalSequence = (uint)(at * 100),
                Targets = targets ?? (ulong[])[100UL],
                Timestamp = Start.AddSeconds(at),
            },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/ewsav/", StringComparison.Ordinal)
                && !pid.Contains("bozja/ewsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P3SPhoinix actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P3SPhoinix default enabled before load");
        load(id,
        [
            Header(1007),
            World(0, [Npc(1, 0x353Fu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x353Fu, action: 26374u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x353Fu, combat: true)]),
            World(7, [Npc(1, 0x353Fu, action: 26368u, at: 7, total: 6f, combat: true)]),
            World(13.5, [Npc(1, 0x353Fu, combat: true)]),
            Effect(14.0, 201, 26369u, 100, [100]),
            World(14.5, [Npc(1, 0x353Fu, action: 26304u, at: 14.5, total: 5f, combat: true)]),
            World(19.7, [Npc(1, 0x353Fu, combat: true)]),
            World(20.0, [Npc(1, 0x353Fu, combat: true), Npc(201, 0x233Cu, pos: new(115f, 0f, 100f), action: 26305u, at: 20.0, total: 2f)]),
            World(24.0, [Npc(1, 0x353Fu, dead: true, combat: true)]),
            World(25.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && !Has("bozja/ewsav/fg/") && Has("bozja/ewsav/primary"), "P3SPhoinix pre-pull isolation");
        Seek(20.5);
        Check(dangers() > 0 && Has("Fireplume"), $"P3SPhoinix Multi-Fireplume active with danger zones (dangers={dangers()}, aoes={Aoes()})");
        Seek(24.2);
        Check(Aoes() == 0 && dangers() == 0, "P3SPhoinix cleanup on boss death");
        stop();
    }
}
