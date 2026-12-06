using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunP12S1Athena(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p12s";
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
            => Frame(1154, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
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
                && (string)manager.ErrorMessage == "", $"P12S1Athena actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P12S1Athena default enabled before load");
        load(id,
        [
            Header(1154),
            World(0, [Npc(1, 0x3F2Bu), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3F2Bu, action: 33540u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3F2Bu, combat: true)]),
            World(7, [Npc(1, 0x3F2Bu, action: 33517u, at: 7, total: 3f, combat: true)]),
            World(10.5, [Npc(1, 0x3F2Bu, combat: true)]),
            World(11, [Npc(1, 0x3F2Bu, action: 33505u, at: 11, total: 10f, rot: 0f, combat: true)]),
            World(21.5, [Npc(1, 0x3F2Bu, dead: true, targetable: false, combat: true)]),
            World(22.5, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P12S1Athena pre-pull isolation");
        Seek(12.0);
        Check(Has("TrinityOfSouls") && Aoes() == 1 && dangers() > 0, $"P12S1Athena TrinityOfSouls AOE active (aoes={Aoes()}, dangers={dangers()})");
        Seek(21.8);
        Check(Aoes() == 0 && dangers() == 0, "P12S1Athena cleanup on HP=1 !Targetable");
        stop();
    }

    private static void RunP12S2PallasAthena(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.p12s";
        var center = new Vector3(100f, 0f, 95f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1154, at, actors, full,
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
                && (string)manager.ErrorMessage == "", $"P12S2PallasAthena actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "P12S2PallasAthena default enabled before load");
        load(id,
        [
            Header(1154),
            World(0, [Npc(1, 0x3F35u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1, [Npc(1, 0x3F35u, action: 34434u, at: 1, total: 5f, combat: true)]),
            World(6.5, [Npc(1, 0x3F35u, combat: true)]),
            World(7, [Npc(1, 0x3F35u, action: 33562u, at: 7, total: 5f, combat: true)]),
            World(12.5, [Npc(1, 0x3F35u, combat: true)]),
            Effect(12.6, 1, 33564u, 100, [100]),
            World(13, [Npc(1, 0x3F35u, action: 33563u, at: 13, total: 1f, combat: true)]),
            World(14.5, [Npc(1, 0x3F35u, combat: true)]),
            Effect(14.6, 1, 33565u, 101, [101]),
            World(15, [Npc(1, 0x3F35u, action: 33574u, at: 15, total: 7f, combat: true),
                Npc(201, 0x233Cu, pos: center, action: 33613u, at: 15, total: 7f)]),
            World(22.5, [Npc(1, 0x3F35u, dead: true, combat: true)]),
            World(23.5, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && Has("bozja/ewsav/primary"), "P12S2PallasAthena pre-pull isolation");
        Seek(16.0);
        Check(Has("Gaiaochos") && Aoes() == 1 && dangers() > 0, $"P12S2PallasAthena Gaiaochos AOE active (aoes={Aoes()}, dangers={dangers()})");
        Seek(22.8);
        Check(Aoes() == 0 && dangers() == 0, "P12S2PallasAthena cleanup on boss death");
        stop();
    }
}
