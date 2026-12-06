using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM01SBlackCat(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.blackcatsavage";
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
            => Frame(1226, at, actors, full,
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
            return pid.Contains("bozja/dtsav/", StringComparison.Ordinal) && !pid.Contains("bozja/dtsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"M01SBlackCat actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M01SBlackCat default enabled before load");
        load(id,
        [
            Header(1226),
            World(0, [Npc(1, 0x4329u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x4329u, action: 37948u, at: 1, total: 5f, combat: true)]),
            Map(1.5, 0x05, 0x00200010u),
            World(6, [Npc(1, 0x4329u, combat: true)]),
            Effect(6.8, 201, 37951u, 100, [100]),
            Effect(6.85, 201, 37951u, 101, [101]),
            Effect(6.9, 201, 37951u, 102, [102]),
            Effect(6.95, 201, 37951u, 103, [103]),
            World(7.0, [Npc(1, 0x4329u, action: 37949u, at: 7.0, total: 1f, combat: true)]),
            World(8.0, [Npc(1, 0x4329u, combat: true)]),
            Effect(8.2, 201, 37951u, 100, [100]),
            Effect(8.25, 201, 37951u, 101, [101]),
            Effect(8.3, 201, 37951u, 102, [102]),
            Effect(8.35, 201, 37951u, 103, [103]),
            World(8.5, [Npc(1, 0x4329u, action: 37949u, at: 8.5, total: 1f, combat: true)]),
            World(9.5, [Npc(1, 0x4329u, combat: true)]),
            Effect(9.8, 201, 37952u, 100, [100]),
            Effect(9.85, 201, 37952u, 101, [101]),
            Effect(9.9, 201, 37952u, 102, [102]),
            Effect(9.95, 201, 37952u, 103, [103]),
            World(10.0, [Npc(1, 0x4329u, action: 37950u, at: 10.0, total: 1f, combat: true)]),
            World(11.0, [Npc(1, 0x4329u, combat: true)]),
            Effect(11.3, 201, 37952u, 100, [100]),
            Effect(11.35, 201, 37952u, 101, [101]),
            Effect(11.4, 201, 37952u, 102, [102]),
            Effect(11.45, 201, 37952u, 103, [103]),
            World(12.0, [Npc(1, 0x4329u, action: 38037u, at: 12.0, total: 5f, target: 100, combat: true)]),
            World(17.0, [Npc(1, 0x4329u, combat: true)]),
            Effect(17.2, 1, 38037u, 100, [100]),
            Effect(18.0, 1, 38038u, 100, [100]),
            World(18.5, [Npc(1, 0x4329u, action: 37985u, at: 18.5, total: 3f, combat: true)]),
            World(21.5, [Npc(1, 0x4329u, combat: true)]),
            World(22.0, [Npc(1, 0x4329u, action: 37942u, at: 22.0, total: 5f, combat: true),
                Npc(201, 0x233Cu, action: 37943u, at: 22.0, total: 6f, rot: MathF.PI / 2f)]),
            World(28.5, [Npc(1, 0x4329u, dead: true, combat: true), Npc(201, 0x233Cu)]),
            World(30, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && !Has("bozja/dtsav/fg/") && dangers() == 0 && Has("bozja/dtsav/primary"), "M01SBlackCat pre-pull isolation");
        Seek(1.8);
        Check(!(bool)Boundary().Contains(new Vector3(95f, 0f, 95f), 0f), "M01SBlackCat MapEffect breaks tile 0x05");
        Seek(7.2);
        Check(dangers() > 0 && Has("bozja/dtsav/fg/"), $"M01SBlackCat QuadrupleCrossingAOE publishes danger (aoes={Aoes()}, dangers={dangers()})");
        Seek(22.5);
        Check(dangers() > 0 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 37943 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 6499 }),
            "M01SBlackCat OneTwoPaw publishes danger and suppresses consumed cast while unrelated visual stays generic");
        Seek(7.2);
        Check(dangers() > 0, "M01SBlackCat reverse Seek restores active danger");
        stop();
        Check(dangers() == 0 && previews().Length == 0, "M01SBlackCat stop releases dangers and previews");
        Console.WriteLine("PASS native M01SBlackCat actual DLL entry MapEffect boundary QuadrupleCrossing OneTwoPaw dodge suppression reverse Seek");
    }

    private static void RunM02SHoneyBLovely(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.honeysavage";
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
            => Frame(1228, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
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
                && (string)manager.ErrorMessage == "", $"M02SHoneyBLovely actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M02SHoneyBLovely default enabled before load");
        load(id,
        [
            Header(1228),
            World(0, [Npc(1, 0x422Du), Npc(201, 0x233Cu),
                Actor(100, 0, center, classJob: 21), Actor(101, 0, center + new Vector3(4f, 0f, 0f), classJob: 19)], true),
            World(5.2, [Npc(1, 0x422Du, action: 37251u, at: 5.2, total: 5f, combat: true)]),
            World(10.2, [Npc(1, 0x422Du, combat: true)]),
            World(12.3, [Npc(1, 0x422Du, action: 37253u, at: 12.3, total: 5f, combat: true)]),
            World(17.3, [Npc(1, 0x422Du, combat: true)]),
            World(22.8, [Npc(1, 0x422Du, action: 37255u, at: 22.8, total: 5.5f, combat: true)]),
            World(23.3, [Npc(1, 0x422Du, action: 37255u, at: 22.8, total: 5.5f, combat: true),
                Npc(201, 0x233Cu, action: 39625u, at: 23.3, total: 5.5f)]),
            World(29.5, [Npc(1, 0x422Du, dead: true, combat: true), Npc(201, 0x233Cu)]),
            World(31, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M02SHoneyBLovely pre-pull isolation");
        Seek(24.0);
        Check(Boundary() != null && dangers() > 0 && Aoes() > 0,
            $"M02SHoneyBLovely HoneyBeeline publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 39625 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 6499 }),
            "M02SHoneyBLovely suppresses HoneyBeeline AOE cast while unrelated visual stays generic");
        Seek(23.8);
        Check(dangers() > 0, "M02SHoneyBLovely reverse Seek restores active danger");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M02SHoneyBLovely stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M02SHoneyBLovely actual DLL entry boundary HoneyBeeline dodge suppression reverse Seek");
    }

    private static void RunM03SBruteBomber(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.bombersavage";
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
            => Frame(1230, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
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
                && (string)manager.ErrorMessage == "", $"M03SBruteBomber actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M03SBruteBomber default enabled before load");
        load(id,
        [
            Header(1230),
            World(0, [Npc(1, 0x42C6u), Npc(201, 0x233Cu),
                Actor(100, 0, center, classJob: 19), Actor(101, 0, center + new Vector3(4f, 0f, 0f), classJob: 21)], true),
            World(6.2, [Npc(1, 0x42C6u, action: 37925u, at: 6.2, total: 5f, combat: true)]),
            World(11.2, [Npc(1, 0x42C6u, combat: true)]),
            Effect(12.2, 201, 37926u),
            Effect(13.3, 201, 37926u),
            Effect(14.4, 201, 37926u),
            World(15.5, [Npc(1, 0x42C6u, action: 37923u, at: 15.5, total: 5f, target: 101, combat: true)]),
            World(20.5, [Npc(1, 0x42C6u, combat: true)]),
            Effect(20.8, 201, 37924u, 101, [100, 101]),
            Effect(21.8, 201, 37924u, 101, [100, 101]),
            Effect(22.8, 201, 37924u, 101, [100, 101]),
            Effect(23.8, 201, 37924u, 101, [100, 101]),
            World(30.6, [Npc(1, 0x42C6u, action: 37848u, at: 30.6, total: 6.2f, combat: true)]),
            World(36.8, [Npc(1, 0x42C6u, combat: true)]),
            World(36.9, [Npc(1, 0x42C6u, combat: true), Npc(201, 0x233Cu, action: 37864u, at: 36.9, total: 0.8f)]),
            World(37.8, [Npc(1, 0x42C6u, combat: true), Npc(201, 0x233Cu)]),
            Effect(37.8, 201, 37864u),
            Map(38.2, 0x13, 0x00020001u),
            World(40, [Npc(1, 0x42C6u, dead: true, combat: true)]),
            World(42, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M03SBruteBomber pre-pull isolation");
        Seek(37.1);
        Check(Boundary() != null && dangers() > 0 && Aoes() > 0,
            $"M03SBruteBomber OctupleLariatOut publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 37864 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 6499 }),
            "M03SBruteBomber suppresses OctupleLariatOut cast while unrelated visual stays generic");
        Seek(37.0);
        Check(dangers() > 0, "M03SBruteBomber reverse Seek restores active danger");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M03SBruteBomber stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M03SBruteBomber actual DLL entry boundary OctupleLariatOut dodge suppression reverse Seek");
    }
}
