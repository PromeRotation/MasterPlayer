using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP9SKokytos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p9s";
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
            => Frame(1148, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"P9SKokytos actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P9SKokytos default enabled before load");
        load(id,
        [
            Header(1148),
            World(0, [Npc(1, 0x3ED7u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3ED7u, action: 33100u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3ED7u, combat: true)]),
            Effect(6.6, 201, 33101u, 100, [100]),
            World(7, [Npc(1, 0x3ED7u, action: 33048u, at: 7, total: 4f, combat: true)]),
            World(11.5, [Npc(1, 0x3ED7u, combat: true)]),
            Effect(11.6, 201, 33051u, 100, [100]),
            World(12, [Npc(1, 0x3ED7u, action: 33105u, at: 12, total: 5f, combat: true)]),
            World(17.5, [Npc(1, 0x3ED7u, combat: true)]),
            Effect(17.6, 201, 33106u, 100, [100]),
            Effect(18.6, 201, 33106u, 101, [101]),
            World(19, [Npc(1, 0x3ED7u, action: 33108u, at: 19, total: 5f, combat: true)]),
            World(24.5, [Npc(1, 0x3ED7u, combat: true)]),
            Effect(24.6, 201, 33116u, 100, [100]),
            World(25.0, [Npc(1, 0x3ED7u, combat: true)]),
            World(26.0, [Npc(1, 0x3ED7u, dead: true, combat: true)]),
            World(27.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P9SKokytos pre-pull isolation");
        Seek(25.0);
        Check(Has("DualspellIce") && Aoes() == 1, $"P9SKokytos DualspellIce AOE active (aoes={Aoes()})");
        Seek(26.2);
        Check(Aoes() == 0 && dangers() == 0, "P9SKokytos cleanup on boss death");
        stop();
    }

    private static void RunP10SPandaemonium(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p10s";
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
            => Frame(1150, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"P10SPandaemonium actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P10SPandaemonium default enabled before load");
        load(id,
        [
            Header(1150),
            World(0, [Npc(1, 0x3F1Du), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3F1Du, action: 33445u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3F1Du, combat: true)]),
            World(7, [Npc(1, 0x3F1Du, action: 33439u, at: 7, total: 5f, combat: true)]),
            World(12.5, [Npc(1, 0x3F1Du, combat: true)]),
            Effect(12.6, 201, 33440u, 100, [100]),
            Effect(13.0, 201, 33440u, 100, [100]),
            Effect(13.4, 201, 33440u, 100, [100]),
            Effect(13.8, 201, 33440u, 100, [100]),
            World(14, [Npc(1, 0x3F1Du, action: 33431u, at: 14, total: 3f, combat: true)]),
            World(17.5, [Npc(1, 0x3F1Du, combat: true)]),
            World(18, [Npc(1, 0x3F1Du, action: 34595u, at: 18, total: 3f, combat: true)]),
            World(21.5, [Npc(1, 0x3F1Du, combat: true)]),
            Effect(21.6, 201, 33432u, 100, [100]),
            Effect(21.8, 201, 33407u, 100, [100]),
            World(22.5, [Npc(1, 0x3F1Du, action: 33446u, at: 22.5, total: 4f, combat: true)]),
            World(27.0, [Npc(1, 0x3F1Du, dead: true, combat: true)]),
            World(28.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P10SPandaemonium pre-pull isolation");
        Seek(23.0);
        Check(Has("PandaemonsHoly") && Aoes() == 1, $"P10SPandaemonium PandaemonsHoly AOE active (aoes={Aoes()})");
        Seek(27.2);
        Check(Aoes() == 0 && dangers() == 0, "P10SPandaemonium cleanup on boss death");
        stop();
    }

    private static void RunP11SThemis(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p11s";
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
            => Frame(1152, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"P11SThemis actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P11SThemis default enabled before load");
        load(id,
        [
            Header(1152),
            World(0, [Npc(1, 0x3EF2u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3EF2u, action: 33323u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3EF2u, combat: true)]),
            World(7, [Npc(1, 0x3EF2u, action: 33325u, at: 7, total: 7f, combat: true)]),
            World(14.5, [Npc(1, 0x3EF2u, combat: true)]),
            Effect(14.6, 201, 33326u, 100, [100]),
            World(15, [Npc(1, 0x3EF2u, action: 33254u, at: 15, total: 6f, combat: true)]),
            World(21.5, [Npc(1, 0x3EF2u, combat: true)]),
            Effect(21.6, 201, 33256u, 100, [100]),
            World(22.0, [Npc(1, 0x3EF2u, combat: true), Npc(201, 0x233Cu, pos: center, action: 33258u, at: 22.0, total: 3.1f)]),
            World(25.5, [Npc(1, 0x3EF2u, dead: true, combat: true)]),
            World(26.5, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P11SThemis pre-pull isolation");
        Seek(22.5);
        Check(Has("IllusoryGlare") && Aoes() == 1, $"P11SThemis IllusoryGlare AOE active (aoes={Aoes()})");
        Seek(25.7);
        Check(Aoes() == 0 && dangers() == 0, "P11SThemis cleanup on boss death");
        stop();
    }
}
