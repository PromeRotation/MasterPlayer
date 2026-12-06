using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunTea(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.tea";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 3.0f, ulong target = 100, ulong targetId = 0, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, float hitbox = 3.5f, uint? layoutId = null)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable,
                targetId: targetId, hitboxRadius: hitbox, subKind: 5, isEnemy: true))!;
            node["Hp"] = dead ? 0u : hp;
            if (layoutId is { } lid) node["LayoutId"] = lid;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(887u, at, actors, full, removed: removed,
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
                && (string)manager.ErrorMessage == "", $"TEA actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "TEA default enabled before load");
        System.Reflection.Assembly asm = runtime.GetType().Assembly;
        var catalogType = asm.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog")!;
        var ownsMethod = catalogType.GetMethod("Owns", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!;
        Check((bool)ownsMethod.Invoke(null, new object[] { 887u, 0x2C47u })!, "TEA owns 887/0x2C47");

        load(id,
        [
            Header(887u),
            World(0, [Npc(1, 0x2C47u, center, hitbox: 3.5f),
                Npc(90, 0x1EADD0u, center, targetable: false, hitbox: 2f, layoutId: 0x7C86C6u),
                Actor(100, 0, new(100f, 0f, 110f), classJob: 19),
                Actor(101, 0, new(106f, 0f, 100f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x2C47u, center, combat: true, targetId: 101, hitbox: 3.5f)]),
            World(5.0, [Npc(1, 0x2C47u, center, action: 18466u, at: 5.0, total: 3.0f, rot: 0f, combat: true, targetId: 101, hitbox: 3.5f),
                Npc(2, 0x2C48u, new(100f, 0f, 95f), combat: true, hitbox: 1.6f)]),
            EffectEvent(6.0, 1, 18864u, 1),
            World(8.5, [Npc(1, 0x2C47u, center, combat: true, hitbox: 3.5f),
                Npc(20, 0x1E9998u, center, combat: true, targetable: false, hitbox: 0.5f),
                Npc(3, 0x2C4Au, new(90f, 0f, 90f), combat: true, targetable: true, hitbox: 2.4f)], removed: [2UL]),
            World(10.0, [Npc(1, 0x2C47u, center, combat: true, dead: true, targetable: false, hitbox: 3.5f),
                Npc(10, 0x2C4Cu, new(90f, 0f, 90f), combat: true, targetable: true, hitbox: 5.4f),
                Npc(11, 0x2C4Eu, new(110f, 0f, 90f), combat: true, targetable: true, hitbox: 4.998f),
                Npc(12, 0x2C53u, new(100f, 0f, 82f), combat: true, targetable: false, hitbox: 7.2f),
                Npc(13, 0x2C55u, new(100f, 0f, 85f), combat: true, targetable: false, hitbox: 10.8f)], removed: [20UL, 3UL]),
            World(12.0, [Npc(10, 0x2C4Cu, new(90f, 0f, 90f), combat: true, targetable: false, hp: 1u, hitbox: 5.4f),
                Npc(11, 0x2C4Eu, new(110f, 0f, 90f), combat: true, targetable: false, hp: 1u, hitbox: 4.998f),
                Npc(12, 0x2C53u, new(100f, 0f, 82f), combat: true, targetable: false, hp: 1u, hitbox: 7.2f),
                Npc(13, 0x2C55u, new(100f, 0f, 85f), combat: true, targetable: true, hitbox: 10.8f)]),
            World(14.0, [Npc(13, 0x2C55u, new(100f, 0f, 85f), combat: true, dead: true, targetable: false, hitbox: 10.8f)], removed: [1UL, 10UL, 11UL, 12UL, 90UL]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "TEA pre-pull isolation");
        var arenaActor = (object)controller.World.Actors[90UL];
        Check((uint?)ReadQuestReplay(arenaActor, "LayoutId") == 0x7C86C6u, "TEA ReplayActorState captures optional LayoutId 0x7C86C6");
        Seek(5.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 119.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 120.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(115f, 0f, 115f), 0f),
            "TEA R20 48-gon boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 18466 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "TEA generic dodge suppression");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 2, ActionId = 18865 }),
            "TEA helper generic dodge suppression");
        Check(dangers() > 0 && Has("bozja/sbult/P1FluidSwing"),
            "TEA P1 FluidSwing predicted AOE and navigation");
        Seek(8.5);
        Check(!Has("bozja/sbult/P1FluidSwing"),
            "TEA forward seek clears finished P1FluidSwing");
        Seek(5.5);
        Check(dangers() > 0 && Has("bozja/sbult/P1FluidSwing"),
            "TEA reverse seek reconstructs P1 FluidSwing and R20 boundary");
        Seek(14.0);
        Check(Aoes() == 0 && dangers() == 0, "TEA reset completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "TEA stop cleans owner");
        Console.WriteLine("PASS production Tea");
    }
}
