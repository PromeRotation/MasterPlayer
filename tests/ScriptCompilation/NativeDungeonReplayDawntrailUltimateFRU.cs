using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFru(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.fru";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 3.0f, ulong target = 100, ulong targetId = 0, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, float hitbox = 5.004f)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable,
                targetId: targetId, hitboxRadius: hitbox, subKind: 5, isEnemy: true))!;
            node["Hp"] = dead ? 0u : hp;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1238u, at, actors, full, removed: removed,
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
                && (string)manager.ErrorMessage == "", $"FRU actual routing {at}: {manager.ErrorMessage}");
        }

        string NativeEffect(double at, ulong source, uint action, uint sequence) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = 1, ActionId = action, MainTargetId = 0UL, GlobalSequence = sequence, TargetIndex = 0, Targets = Array.Empty<ulong>() },
        });

        Check((bool)manager.IsScriptEnabled(id), "FRU default enabled before load");
        System.Reflection.Assembly asm = runtime.GetType().Assembly;
        var catalogType = asm.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog")!;
        var ownsMethod = catalogType.GetMethod("Owns", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!;
        Check((bool)ownsMethod.Invoke(null, new object[] { 1238u, 0x459Bu })!, "FRU owns 1238/0x459B");

        load(id,
        [
            Header(1238u),
            World(0, [Npc(1, 0x459Bu, center, hitbox: 5.004f),
                Npc(90, 0x459Cu, center, targetable: false, hitbox: 1.0f),
                Actor(100, 0, new(100f, 0f, 112f), classJob: 19),
                Actor(101, 0, new(108f, 0f, 108f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x459Bu, center, combat: true, targetId: 100, hitbox: 5.004f)]),
            World(5.0, [Npc(1, 0x459Bu, center, action: 40144u, at: 5.0, total: 6.5f, rot: 0f, target: 0, combat: true, targetId: 100, hitbox: 5.004f)]),
            World(11.6, [Npc(1, 0x459Bu, center, combat: true, targetId: 100, hitbox: 5.004f)]),
            NativeEffect(11.7, 90, 40145u, 1),
            World(11.75, [Npc(1, 0x459Bu, center, combat: true, targetId: 100, hitbox: 5.004f)]),
            NativeEffect(11.8, 90, 40145u, 2),
            NativeEffect(14.0, 90, 40146u, 3),
            NativeEffect(16.0, 90, 40146u, 4),
            NativeEffect(18.0, 90, 40146u, 5),
            World(20.0, [Npc(1, 0x459Bu, center, combat: true, dead: true, targetable: false, hitbox: 5.004f),
                Npc(10, 0x459Fu, center, combat: true, targetable: true, hitbox: 6.125f),
                Npc(11, 0x45A5u, center, combat: true, targetable: false, hitbox: 5.0f)]),
            World(22.0, [Npc(11, 0x45A5u, center, combat: true, dead: true, targetable: false, hitbox: 5.0f),
                Npc(12, 0x45A7u, center, combat: true, targetable: true, hitbox: 7.04f),
                Npc(15, 0x45AFu, center, combat: true, targetable: true, hitbox: 7.0f)], removed: [10UL]),
            World(24.0, [Npc(15, 0x45AFu, center, combat: true, dead: true, targetable: false, hitbox: 7.0f)], removed: [1UL, 11UL, 12UL, 90UL]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "FRU pre-pull isolation");
        Seek(6.0);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 119.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 120.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(115f, 0f, 115f), 0f),
            "FRU R20 circle boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 40144 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "FRU generic dodge suppression");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 90, ActionId = 40145 }),
            "FRU helper generic dodge suppression");
        Check(dangers() > 0 && Has("bozja/sbult/fg/"),
            "FRU P1 CyclonicBreak active foreground protean and bait navigation");
        Seek(12.0);
        Check(Aoes() > 0 && Has("bozja/sbult/P1CyclonicBreakCone"),
            "FRU P1 CyclonicBreakCone active AOE");
        Seek(14.5);
        Check(dangers() > 0 && Has("bozja/sbult/P1CyclonicBreakCone"),
            "FRU P1 CyclonicBreakAIDodgeSpreadStack navigation and active cone");
        Seek(20.5);
        Check(!Has("bozja/sbult/P1CyclonicBreakCone"),
            "FRU forward seek clears finished P1CyclonicBreakCone");
        Seek(14.5);
        Check(dangers() > 0 && Has("bozja/sbult/P1CyclonicBreakCone"),
            "FRU reverse seek reconstructs P1CyclonicBreakCone");
        Seek(24.0);
        Check(Aoes() == 0 && dangers() == 0, "FRU reset completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "FRU stop cleans owner");
        Console.WriteLine("PASS production Fru");
    }
}
