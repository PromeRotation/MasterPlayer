using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP4S1Hesperos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p4s";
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
            => Frame(1009, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string Effect(double at, ulong src, uint action, ulong mainTarget = 100, ulong[]? targets = null) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = src, ActionType = (byte)1, ActionId = action, MainTargetId = mainTarget, GlobalSequence = (uint)(at * 100), Targets = targets ?? (ulong[])[100UL], Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/ewsav/", StringComparison.Ordinal)
                && !pid.Contains("bozja/ewsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal)
                && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/proj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P4S1Hesperos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P4S1Hesperos default enabled before load");
        load(id,
        [
            Header(1009),
            World(0, [Npc(1, 0x35FDu), Npc(201, 0x233Cu, pos: new(110f, 0f, 110f)),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            // Decollation -> Bloodrake -> Chlamys -> Bloodrake -> Directors -> Chlamys -> Decollation -> Tankbuster -> SettingTheScene -> Pinax
            World(1, [Npc(1, 0x35FDu, action: 27145u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x35FDu, combat: true)]),
            World(7, [Npc(1, 0x35FDu, action: 27096u, at: 7, total: 4f, combat: true)]),
            World(11.5, [Npc(1, 0x35FDu, combat: true)]),
            World(12, [Npc(1, 0x35FDu, action: 27116u, at: 12, total: 4f, combat: true)]),
            World(16.5, [Npc(1, 0x35FDu, combat: true)]),
            World(17, [Npc(1, 0x35FDu, action: 27096u, at: 17, total: 4f, combat: true)]),
            World(21.5, [Npc(1, 0x35FDu, combat: true)]),
            World(22, [Npc(1, 0x35FDu, action: 27110u, at: 22, total: 5f, combat: true)]),
            World(27.5, [Npc(1, 0x35FDu, combat: true)]),
            World(28, [Npc(1, 0x35FDu, action: 27117u, at: 28, total: 7f, combat: true)]),
            World(35.5, [Npc(1, 0x35FDu, combat: true)]),
            World(36, [Npc(1, 0x35FDu, action: 27145u, at: 36, total: 5f, combat: true)]),
            World(41.5, [Npc(1, 0x35FDu, combat: true)]),
            World(42, [Npc(1, 0x35FDu, action: 27144u, at: 42, total: 5f, combat: true)]),
            World(47.5, [Npc(1, 0x35FDu, combat: true)]),
            Effect(48.0, 1, 26649u, 100, [100]),
            World(49, [Npc(1, 0x35FDu, action: 27083u, at: 49, total: 4f, combat: true)]),
            World(53.5, [Npc(1, 0x35FDu, combat: true)]),
            World(54, [Npc(1, 0x35FDu, action: 27087u, at: 54, total: 5f, combat: true)]),
            World(59.5, [Npc(1, 0x35FDu, combat: true)]),
            World(60, [Npc(1, 0x35FDu, combat: true), Npc(201, 0x233Cu, pos: new(110f, 0f, 110f), action: 27095u, at: 60, total: 3f)]),
            World(65, [Npc(1, 0x35FDu, combat: true, targetable: false)]),
            World(66, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P4S1Hesperos pre-pull isolation");
        Seek(60.5);
        Check(Has("Pinax") && Aoes() >= 2, $"P4S1Hesperos Pinax Lightning active (aoes={Aoes()})");
        Seek(65.2);
        Check(Aoes() == 0 && dangers() == 0, "P4S1Hesperos cleanup on boss untargetable");
        stop();
    }

    private static void RunP4S2Hesperos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p4s";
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
            => Frame(1009, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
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
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P4S2Hesperos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P4S2Hesperos default enabled before load");
        load(id,
        [
            Header(1009),
            World(0, [Npc(1, 0x3600u), Npc(201, 0x233Cu, pos: new(82f, 0f, 100f)), Npc(202, 0x233Cu, pos: new(118f, 0f, 100f)),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3600u, action: 27181u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3600u, combat: true)]),
            World(7, [Npc(1, 0x3600u, action: 27148u, at: 7, total: 5f, combat: true)]),
            World(12.5, [Npc(1, 0x3600u, combat: true)]),
            World(13, [Npc(1, 0x3600u, action: 27181u, at: 13, total: 5f, combat: true)]),
            World(18.5, [Npc(1, 0x3600u, combat: true)]),
            World(19, [Npc(1, 0x3600u, action: 27183u, at: 19, total: 8f, combat: true)]),
            World(20, [Npc(1, 0x3600u, action: 27183u, at: 19, total: 8f, combat: true),
                Actor(201, 0x233Cu, new(82f, 0f, 100f), tethers: [new { Id = 173, TargetId = 1UL }]),
                Actor(202, 0x233Cu, new(118f, 0f, 100f), tethers: [new { Id = 173, TargetId = 1UL }])]),
            World(28.0, [Npc(1, 0x3600u, dead: true, combat: true)]),
            World(29.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P4S2Hesperos pre-pull isolation");
        Seek(20.5);
        Check(Has("WreathOfThorns1") && Aoes() == 2, $"P4S2Hesperos WreathOfThorns1 first AOEs active (aoes={Aoes()})");
        Seek(28.2);
        Check(Aoes() == 0 && dangers() == 0, "P4S2Hesperos cleanup on boss death");
        stop();
    }

    private static void RunP5SProtoCarbuncle(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p5s";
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
            => Frame(1082, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string Map(double t, uint index, uint state) => JsonSerializer.Serialize(new
        {
            t, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(t) },
        });
        string EAnim(double at, ulong source, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = source, Param1 = (ushort)(state >> 16), Param2 = (ushort)state, Timestamp = Start.AddSeconds(at) },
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
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P5SProtoCarbuncle actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P5SProtoCarbuncle default enabled before load");
        load(id,
        [
            Header(1082),
            World(0, [Npc(1, 0x39EAu), Npc(201, 0x233Cu), Actor(50, 0x1EB78Cu, new(93f, 0f, 93f), isEnemy: false),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x39EAu, action: 30496u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x39EAu, combat: true)]),
            World(7, [Npc(1, 0x39EAu, action: 30451u, at: 7, total: 5f, combat: true)]),
            Map(8.0, 2, 0x00020001u),
            World(8.5, [Npc(1, 0x39EAu, action: 30451u, at: 7, total: 5f, combat: true)]),
            EAnim(9.0, 50, 0x00010002u),
            World(9.5, [Npc(1, 0x39EAu, action: 30451u, at: 7, total: 5f, combat: true)]),
            World(13.0, [Npc(1, 0x39EAu, dead: true, combat: true)]),
            World(14.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P5SProtoCarbuncle pre-pull isolation");
        Seek(9.6);
        Check(Has("RubyGlow1") && Aoes() == 1 && dangers() > 0,
            $"P5SProtoCarbuncle RubyGlow1 quadrant & danger active (aoes={Aoes()}, dangers={dangers()})");
        Seek(13.2);
        Check(Aoes() == 0 && dangers() == 0, "P5SProtoCarbuncle cleanup on boss death");
        stop();
    }
}
