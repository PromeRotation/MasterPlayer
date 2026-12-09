using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDmu(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.dmu";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 3.0f, ulong target = 100, ulong targetId = 0, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, uint maxHp = 1000000u, float hitbox = 5.0f)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable,
                targetId: targetId, hitboxRadius: hitbox, subKind: 5, isEnemy: true))!;
            node["Hp"] = dead ? 0u : hp;
            node["MaxHp"] = maxHp;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1363u, at, actors, full, removed: removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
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
                && (string)manager.ErrorMessage == "", $"DMU actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "DMU default enabled before load");
        System.Reflection.Assembly asm = runtime.GetType().Assembly;
        var catalogType = asm.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog")!;
        var ownsMethod = catalogType.GetMethod("Owns", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!;
        Check((bool)ownsMethod.Invoke(null, new object[] { 1363u, 0x4C30u })!, "DMU owns 1363/0x4C30");

        load(id,
        [
            Header(1363u),
            World(0, [Npc(1, 0x4C30u, center, hitbox: 5.0f),
                Npc(90, 0x4C2Eu, center, targetable: false, hitbox: 1.0f),
                Actor(100, 0, new(100f, 0f, 112f), classJob: 19),
                Actor(101, 0, new(108f, 0f, 108f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x4C30u, center, combat: true, targetId: 100, hitbox: 5.0f)]),
            World(15.0, [Npc(1, 0x4C30u, center, action: 50179u, at: 15.0, total: 5.0f, rot: 0f, target: 100, combat: true, targetId: 100, hitbox: 5.0f)]),
            World(20.5, [Npc(1, 0x4C30u, center, combat: true, dead: true, targetable: false, hitbox: 5.0f),
                Npc(10, 0x4C32u, center, combat: true, targetable: true, hp: 900000u, maxHp: 1000000u, hitbox: 6.0f),
                Npc(90, 0x4C2Eu, center, combat: true, targetable: false, hitbox: 1.0f)]),
            World(21.5, [Npc(10, 0x4C32u, center, combat: true, targetable: false, hp: 900000u, maxHp: 1000000u, hitbox: 6.0f),
                Npc(21, 0x4C34u, new(90f, 0f, 100f), combat: true, targetable: true, hitbox: 5.0f),
                Npc(22, 0x4C35u, new(110f, 0f, 100f), combat: true, targetable: true, hitbox: 5.0f)]),
            World(22.5, [Npc(21, 0x4C34u, new(90f, 0f, 100f), combat: true, dead: true, targetable: false, hitbox: 5.0f),
                Npc(22, 0x4C35u, new(110f, 0f, 100f), combat: true, dead: true, targetable: false, hitbox: 5.0f),
                Npc(12, 0x482Bu, center, combat: true, targetable: true, hitbox: 5.0f)], removed: [10UL]),
            World(23.5, [Npc(12, 0x482Bu, center, combat: true, dead: true, targetable: false, hitbox: 5.0f),
                Npc(13, 0x4C37u, center, combat: true, targetable: true, hitbox: 6.0f)], removed: [21UL, 22UL]),
            World(24.5, [Npc(13, 0x4C37u, center, combat: true, dead: true, targetable: false, hitbox: 6.0f)], removed: [1UL, 12UL, 90UL]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "DMU pre-pull isolation");
        Seek(6.0);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 119.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 120.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(115f, 0f, 115f), 0f),
            "DMU R20 circle boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 50179 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "DMU generic dodge suppression");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 90, ActionId = 47775 }),
            "DMU helper generic dodge suppression");
        Seek(15.5);
        Check(dangers() > 0 && Has("bozja/sbult/fg/"),
            "DMU P1 RevoltingRuinIII active foreground and bait navigation");
        Seek(20.6);
        Check(!Has("bozja/sbult/fg/"),
            "DMU forward seek clears finished P1 RevoltingRuinIII");
        Seek(15.5);
        Check(dangers() > 0 && Has("bozja/sbult/fg/"),
            "DMU reverse seek reconstructs P1 RevoltingRuinIII");
        Seek(24.5);
        Check(Aoes() == 0 && dangers() == 0, "DMU reset completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "DMU stop cleans owner");
        Console.WriteLine("PASS production Dmu");
    }
}
