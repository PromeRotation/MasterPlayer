using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDsw2(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.dsw";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 3.0f, ulong target = 100, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, float hitbox = 5.001f)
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
            => Frame(968u, at, actors, full, removed: removed,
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
                && (string)manager.ErrorMessage == "", $"DSW2 actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "DSW2 default enabled before load");
        System.Reflection.Assembly asm = runtime.GetType().Assembly;
        var catalogType = asm.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog")!;
        var ownsMethod = catalogType.GetMethod("Owns", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!;
        Check((bool)ownsMethod.Invoke(null, new object[] { 968u, 0x313Cu })!, "DSW2 owns 968/0x313C");

        load(id,
        [
            Header(968u),
            World(0, [Npc(1, 0x313Cu, new(100f, 0f, 100f), hitbox: 5.001f),
                Npc(90, 0x1EA1A1u, center, targetable: false, hitbox: 2f),
                Actor(100, 0, new(100f, 0f, 110f), classJob: 19),
                Actor(101, 0, new(106f, 0f, 100f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x313Cu, center, combat: true, hitbox: 5.001f)]),
            World(5.0, [Npc(1, 0x313Cu, center, action: 25544u, at: 5.0, total: 3.0f, combat: true, hitbox: 5.001f)]),
            World(8.0, [Npc(1, 0x313Cu, center, combat: true, hitbox: 5.001f),
                Npc(2, 0x233Cu, center, action: 25545u, at: 8.1, total: 1.5f, combat: true, targetable: false, hitbox: 0.5f)]),
            World(8.5, [Npc(1, 0x313Cu, center, combat: true, hitbox: 5.001f),
                Npc(2, 0x233Cu, center, action: 25545u, at: 8.1, total: 1.5f, combat: true, targetable: false, hitbox: 0.5f)]),
            World(10.0, [Npc(1, 0x313Cu, center, combat: true, dead: true, targetable: false, hitbox: 5.001f),
                Npc(3, 0x313Du, center, combat: true, targetable: true, hitbox: 8.019f)], removed: [2UL]),
            World(12.0, [Npc(3, 0x313Du, center, combat: true, targetable: true, hitbox: 8.019f)], removed: [1UL]),
            World(14.0, [Npc(3, 0x313Du, center, combat: true, dead: true, targetable: false, hitbox: 8.019f)], removed: [90UL]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "DSW2 pre-pull isolation");
        Seek(5.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 120.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 121.5f), 0f)
            && !(bool)Boundary().Contains(new Vector3(115f, 0f, 115f), 0f),
            "DSW2 P2 R21 48-gon boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 25556 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "DSW2 generic dodge suppression");
        Seek(8.5);
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 2, ActionId = 25545 }),
            "DSW2 helper generic dodge suppression");
        Check(dangers() > 0 && Has("bozja/sbult/P2AscalonsMercyConcealed"),
            "DSW2 P2 AscalonsMercyConcealed predicted AOE and navigation");
        Seek(12.0);
        Check((bool)Boundary().Contains(new Vector3(121f, 0f, 121f), 0f)
            && !(bool)Boundary().Contains(new Vector3(123f, 0f, 100f), 0f),
            "DSW2 P3 transition to Square22 arena");
        Seek(5.5);
        Check(!Has("bozja/sbult/P2AscalonsMercyConcealed")
            && !(bool)Boundary().Contains(new Vector3(115f, 0f, 115f), 0f),
            "DSW2 reverse seek resets P3/P2 state and boundary");
        Seek(8.5);
        Check(dangers() > 0 && Has("bozja/sbult/P2AscalonsMercyConcealed"),
            "DSW2 forward seek reconstructs P2 AscalonsMercyConcealed");
        Seek(14.0);
        Check(Aoes() == 0 && dangers() == 0, "DSW2 reset completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "DSW2 stop cleans owner");
        Console.WriteLine("PASS production Dsw2");
    }
}
