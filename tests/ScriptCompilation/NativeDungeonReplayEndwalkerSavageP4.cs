using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP8S1Hephaistos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p8s";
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
            => Frame(1088, at, actors, full,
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
                && !pid.Contains("bozja/ewsav/enemy/", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal)
                && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal)
                && !pid.Contains("/proj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P8S1Hephaistos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P8S1Hephaistos default enabled before load");
        load(id,
        [
            Header(1088),
            World(0, [Npc(1, 0x3AC9u), Npc(201, 0x233Cu, pos: new(95f, 0f, 95f)),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            // GenesisOfFlame -> ConceptualOctaflare -> VolcanicTorches -> SunforgeCenter
            World(1, [Npc(1, 0x3AC9u, action: 31044u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3AC9u, combat: true)]),
            World(7, [Npc(1, 0x3AC9u, action: 30996u, at: 7, total: 3f, combat: true)]),
            World(10.5, [Npc(1, 0x3AC9u, combat: true)]),
            World(11, [Npc(1, 0x3AC9u, action: 30967u, at: 11, total: 3f, combat: true)]),
            World(14.5, [Npc(1, 0x3AC9u, combat: true)]),
            World(15, [Npc(1, 0x3AC9u, combat: true),
                Npc(201, 0x233Cu, pos: new(95f, 0f, 95f), action: 31015u, at: 15, total: 10f)]),
            World(17, [Npc(1, 0x3AC9u, action: 30992u, at: 17, total: 8f, combat: true),
                Npc(201, 0x233Cu, pos: new(95f, 0f, 95f), action: 31015u, at: 15, total: 10f)]),
            World(20.6, [Npc(1, 0x3AC9u, action: 30992u, at: 17, total: 8f, combat: true),
                Npc(201, 0x233Cu, pos: new(95f, 0f, 95f))]),
            Effect(20.7, 201, 31015u, 100, [100]),
            World(20.8, [Npc(1, 0x3AC9u, action: 30992u, at: 17, total: 8f, combat: true),
                Npc(201, 0x233Cu, pos: new(95f, 0f, 95f))]),
            World(25.5, [Npc(1, 0x3AC9u, combat: true), Npc(201, 0x233Cu, pos: center, action: 30994u, at: 25.5, total: 1f)]),
            World(27.0, [Npc(1, 0x3AC9u, combat: true), Npc(201, 0x233Cu, pos: center)]),
            Effect(27.1, 201, 31000u, 100, [100]),
            World(28.0, [Npc(1, 0x3AC9u, combat: true)]),
            World(29.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P8S1Hephaistos pre-pull isolation");
        Seek(15.5);
        Check(Has("VolcanicTorches") && Aoes() == 1, $"P8S1Hephaistos VolcanicTorches active (aoes={Aoes()})");
        Seek(17.5);
        Check(Has("VolcanicTorches") && Has("SunforgeCenterHint") && Aoes() == 3, $"P8S1Hephaistos SunforgeCenterHint safe rects + Torches (aoes={Aoes()})");
        Seek(25.6);
        Check(Has("SunforgeCenter") && Aoes() >= 1, $"P8S1Hephaistos SunforgeCenter AOE active (aoes={Aoes()})");
        Seek(29.2);
        Check(Aoes() == 0 && dangers() == 0, "P8S1Hephaistos cleanup on boss destroy");
        stop();
    }

    private static void RunP8S2Hephaistos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p8s";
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
            => Frame(1088, at, actors, full,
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
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P8S2Hephaistos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P8S2Hephaistos default enabled before load");
        load(id,
        [
            Header(1088),
            World(0, [Npc(1, 0x3AE5u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3AE5u, action: 31199u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3AE5u, combat: true)]),
            World(7, [Npc(1, 0x3AE5u, action: 31197u, at: 7, total: 5f, combat: true)]),
            World(12.5, [Npc(1, 0x3AE5u, combat: true)]),
            Effect(12.6, 201, 31198u, 100, [100]),
            World(13, [Npc(1, 0x3AE5u, action: 31163u, at: 13, total: 5f, combat: true)]),
            World(18.5, [Npc(1, 0x3AE5u, combat: true)]),
            World(19, [Npc(1, 0x3AE5u, action: 31164u, at: 19, total: 3f, combat: true)]),
            World(22.5, [Npc(1, 0x3AE5u, combat: true)]),
            World(23, [Npc(1, 0x3AE5u, action: 31369u, at: 23, total: 3f, combat: true)]),
            World(26.5, [Npc(1, 0x3AE5u, combat: true)]),
            Effect(29.0, 201, 31167u, 100, [100]),
            World(29.5, [Npc(1, 0x3AE5u, action: 31191u, at: 29.5, total: 6f, combat: true)]),
            World(36.0, [Npc(1, 0x3AE5u, dead: true, combat: true)]),
            World(37.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P8S2Hephaistos pre-pull isolation");
        Seek(29.6);
        Check(Has("AshingBlaze") && Aoes() == 1, $"P8S2Hephaistos AshingBlaze L active (aoes={Aoes()})");
        Seek(36.2);
        Check(Aoes() == 0 && dangers() == 0, "P8S2Hephaistos cleanup on boss death");
        stop();
    }
}
