using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP6SHegemone(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p6s";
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
            => Frame(1084, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string MapEffect(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (ushort)index, Param1 = (ushort)(state & 0xFFFFu), Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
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
                && (string)manager.ErrorMessage == "", $"P6SHegemone actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P6SHegemone default enabled before load");
        load(id,
        [
            Header(1084),
            World(0, [Npc(1, 0x3A37u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3A37u, action: 30816u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3A37u, combat: true)]),
            World(7, [Npc(1, 0x3A37u, action: 30855u, at: 7, total: 6.3f, combat: true),
                Npc(201, 0x233Cu, action: 30856u, at: 7, total: 7f, target: 100)]),
            World(14.5, [Npc(1, 0x3A37u, combat: true), Npc(201, 0x233Cu)]),
            Effect(14.6, 201, 30856u, 100, [100]),
            World(15, [Npc(1, 0x3A37u, action: 30822u, at: 15, total: 4f, combat: true)]),
            World(19.5, [Npc(1, 0x3A37u, combat: true)]),
            MapEffect(20.0, 1, 0x00020001u),
            World(20.5, [Npc(1, 0x3A37u, combat: true)]),
            World(24.0, [Npc(1, 0x3A37u, dead: true, combat: true)]),
            World(25.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P6SHegemone pre-pull isolation");
        Seek(20.6);
        Check(Has("Polyominoid") && Aoes() == 7, $"P6SHegemone Polyominoid active (aoes={Aoes()})");
        Seek(24.2);
        Check(Aoes() == 0 && dangers() == 0, "P6SHegemone cleanup on boss death");
        stop();
    }

    private static void RunP7SAgdistis(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p7s";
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
            => Frame(1086, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string MapEffect(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (ushort)index, Param1 = (ushort)(state & 0xFFFFu), Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Timeline(double at, ulong src, ushort timeline) => JsonSerializer.Serialize(new
        {
            t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = src, TimelineId = timeline, Timestamp = Start.AddSeconds(at) },
        });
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
                && !pid.Contains("/movement/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"P7SAgdistis actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P7SAgdistis default enabled before load");
        load(id,
        [
            Header(1086),
            World(0, [Npc(1, 0x3A2Du), Npc(201, 0x233Cu, pos: new(90f, 0f, 90f)), Npc(301, 0x3A2Eu, pos: new(100f, 0f, 116.5f)),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3A2Du, action: 30777u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3A2Du, combat: true)]),
            World(7, [Npc(1, 0x3A2Du, action: 30773u, at: 7, total: 7f, combat: true)]),
            World(14.5, [Npc(1, 0x3A2Du, combat: true)]),
            Effect(14.6, 1, 30775u, 100, [100]),
            World(15, [Npc(1, 0x3A2Du, action: 30766u, at: 15, total: 3f, combat: true)]),
            World(18.5, [Npc(1, 0x3A2Du, combat: true), Npc(201, 0x233Cu, pos: new(90f, 0f, 90f), action: 30767u, at: 18.5, rot: 0f, total: 7.5f)]),
            World(19, [Npc(1, 0x3A2Du, action: 30732u, at: 19, total: 5.5f, combat: true)]),
            MapEffect(24.0, 0, 0x00020001u),
            World(24.5, [Npc(1, 0x3A2Du, combat: true)]),
            MapEffect(25.0, 0, 0x00800040u),
            World(25.5, [Npc(1, 0x3A2Du, action: 30736u, at: 25.5, total: 4f, combat: true)]),
            World(30.0, [Npc(1, 0x3A2Du, combat: true)]),
            World(30.5, [Npc(1, 0x3A2Du, action: 30737u, at: 30.5, total: 3f, combat: true)]),
            Timeline(31.0, 301, 0x11D1),
            World(31.5, [Npc(1, 0x3A2Du, combat: true)]),
            World(35.0, [Npc(1, 0x3A2Du, dead: true, combat: true)]),
            World(36.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P7SAgdistis pre-pull isolation");
        Seek(24.6);
        Check(Has("Border") && Has("BladesOfAttis") && Aoes() >= 2, $"P7SAgdistis Border + BladesOfAttis active (aoes={Aoes()})");
        Seek(31.6);
        Check(Has("ForbiddenFruit1") && Aoes() >= 1, $"P7SAgdistis ForbiddenFruit1 ActionTimeline 0x11D1 predicted AOE active (aoes={Aoes()})");
        Seek(35.2);
        Check(Aoes() == 0 && dangers() == 0, "P7SAgdistis cleanup on boss death");
        stop();
    }
}
