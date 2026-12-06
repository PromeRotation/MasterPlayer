using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunTop(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.top";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 4.0f, ulong target = 100, bool combat = false, bool dead = false,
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
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1122u, at, actors, full, removed: removed,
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
                && (string)manager.ErrorMessage == "", $"TOP actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "TOP default enabled before load");
        load(id,
        [
            Header(1122u),
            World(0, [Npc(1, 0x3D5Cu, new(100f, 0f, 88f), hitbox: 12.006f),
                Npc(90, 0x3D64u, new(100f, 0f, 80f), targetable: false),
                Actor(100, 0, new(100f, 0f, 110f), classJob: 19),
                Actor(101, 0, new(106f, 0f, 100f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x3D5Cu, new(100f, 0f, 88f), combat: true, hitbox: 12.006f)]),
            World(5.0, [Npc(1, 0x3D5Cu, new(100f, 0f, 88f), action: 31491u, at: 5.0, total: 4.0f, combat: true, hitbox: 12.006f)]),
            World(8.5, [Npc(1, 0x3D5Cu, new(100f, 0f, 88f), action: 31491u, at: 5.0, total: 4.0f, combat: true, hitbox: 12.006f)]),
            World(9.0, [Npc(1, 0x3D5Cu, new(100f, 0f, 88f), combat: true, targetable: false, hitbox: 12.006f),
                Npc(2, 0x3D60u, combat: true, targetable: true, hitbox: 3f),
                Npc(3, 0x3D61u, combat: true, targetable: true, hitbox: 3f)]),
            World(9.5, [Npc(2, 0x3D60u, action: 31552u, at: 9.5, total: 1.0f, combat: true, targetable: true, hitbox: 3f)]),
            World(10.5, [Npc(2, 0x3D60u, combat: true, targetable: true, hitbox: 3f)]),
            World(11.0, [Npc(2, 0x3D60u, action: 32362u, at: 11.0, total: 5.0f, target: 101, combat: true, targetable: true, hitbox: 3f)]),
            World(13.0, [Npc(2, 0x3D60u, action: 32362u, at: 11.0, total: 5.0f, target: 101, combat: true, targetable: true, hitbox: 3f)]),
            World(17.0, [Npc(2, 0x3D60u, combat: true, targetable: false, hp: 1u, hitbox: 3f),
                Npc(3, 0x3D61u, combat: true, targetable: false, hp: 1u, hitbox: 3f)], removed: [90UL]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "TOP pre-pull isolation");
        Seek(6.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 119f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 121f), 0f),
            "TOP R20 arena boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 31500 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "TOP generic dodge suppression");
        Seek(12.5);
        Check(dangers() > 0 && Has("bozja/sbult/SolarRayM"), "TOP P2 SolarRayM predicted AOE and navigation");
        Seek(6.5);
        Check(!Has("bozja/sbult/SolarRayM"), "TOP reverse seek resets P2 state");
        Seek(12.5);
        Check(Has("bozja/sbult/SolarRayM"), "TOP forward seek reconstructs SolarRayM");
        Seek(17.5);
        Check(Aoes() == 0 && dangers() == 0, "TOP OpticalUnit removal completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "TOP stop cleans owner");
        Console.WriteLine("PASS production Top");
    }
}
