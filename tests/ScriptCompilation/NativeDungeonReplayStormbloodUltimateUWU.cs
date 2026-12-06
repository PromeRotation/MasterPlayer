using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunUwU(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.uwu";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 2.5f, ulong target = 100, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, float hitbox = 0.5f)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable,
                hitboxRadius: hitbox, subKind: 5, isEnemy: true))!;
            node["Hp"] = dead ? 0u : hp;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(777u, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Timeline(double at, ulong actor, ushort tid) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "PlayActionTimeline",
            type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = actor, TimelineId = tid, Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key, StringComparison.Ordinal));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/sbult/", StringComparison.Ordinal) && !pid.Contains("bozja/sbult/actor", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"UWU actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "UWU default enabled before load");
        load(id,
        [
            Header(777u),
            World(0, [Npc(1, 0x2212u, hitbox: 1.7f),
                Actor(100, 0, center + new Vector3(0f, 0f, 10f), classJob: 19),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 24)], true),
            World(5.2, [Npc(1, 0x2212u, action: 11091u, at: 5.2, total: 2.5f, combat: true, hitbox: 1.7f)]),
            World(7.7, [Npc(1, 0x2212u, combat: true, hitbox: 1.7f)]),
            Timeline(8.5, 1UL, 0x1E3A),
            World(9.0, [Npc(1, 0x2212u, combat: true, targetable: false, hp: 1u, hitbox: 1.7f),
                Npc(3, 0x2217u, hitbox: 4.55f, combat: true)]),
            // Phase 1 -> 2 requires Ifrit transition first; include Ifrit(2) then Titan(3) cleanly
            World(10.0, [Npc(1, 0x2212u, combat: true, targetable: false, hp: 1u, hitbox: 1.7f),
                Npc(2, 0x221Au, hitbox: 5f, combat: true, targetable: true, hp: 1u),
                Npc(3, 0x2217u, hitbox: 4.55f, combat: true)]),
            World(11.0, [Npc(1, 0x2212u, combat: true, targetable: false, hp: 1u, hitbox: 1.7f),
                Npc(2, 0x221Au, hitbox: 5f, combat: true, targetable: false, hp: 1u),
                Npc(3, 0x2217u, hitbox: 4.55f, combat: true, action: 11110u, at: 11.0, total: 3.0f)]),
            World(15.0, [Npc(1, 0x2212u, combat: true, targetable: false, hp: 1u, hitbox: 1.7f),
                Npc(2, 0x221Au, hitbox: 5f, combat: true, targetable: false, hp: 1u),
                Npc(3, 0x2217u, hitbox: 4.55f, combat: true, targetable: false, hp: 1u),
                Npc(5, 0x221Eu, hitbox: 6f, combat: true, dead: true, targetable: false)]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "UWU pre-pull isolation");
        Seek(6.0);
        Check(dangers() > 0 && Has("bozja/sbult/P1Slipstream"), "UWU P1Slipstream active AOE");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 11091 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "UWU generic dodge suppression");
        Seek(11.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 114f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 118f), 0f),
            "UWU Titan Geocrush2 shrinks boundary to R16");
        Seek(6.0);
        Check(dangers() > 0 && Has("bozja/sbult/P1Slipstream")
            && (bool)Boundary().Contains(new Vector3(100f, 0f, 118f), 0f),
            "UWU reverse seek reconstructs Slipstream and R20 polygon boundary");
        Seek(15.5);
        Check(Aoes() == 0 && dangers() == 0, "UWU completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "UWU stop cleans owner");
        Console.WriteLine("PASS production UwU");
    }
}
