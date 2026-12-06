using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDsw1(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.dsw";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 4.0f, ulong target = 100, bool combat = false, bool dead = false,
            bool targetable = true, uint hp = 1000000u, float hitbox = 4.002f, object[]? tethers = null)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, targetable: targetable,
                hitboxRadius: hitbox, tethers: tethers, subKind: 5, isEnemy: true))!;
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
                && (string)manager.ErrorMessage == "", $"DSW1 actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "DSW1 default enabled before load");
        System.Reflection.Assembly asm = runtime.GetType().Assembly;
        var catalogType = asm.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog")!;
        var ownsMethod = catalogType.GetMethod("Owns", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!;
        Check((bool)ownsMethod.Invoke(null, new object[] { 968u, 0x3139u })! && (bool)ownsMethod.Invoke(null, new object[] { 968u, 0x313Cu })!,
            "DSW owns both DSW1 0x3139u and DSW2 0x313Cu");

        load(id,
        [
            Header(968u),
            World(0, [Npc(1, 0x3139u, new(100f, 0f, 92f)),
                Npc(2, 0x313Au, new(100f, 0f, 108f)),
                Npc(3, 0x313Bu, center, targetable: false),
                Actor(100, 0, new(100f, 0f, 110f), classJob: 19),
                Actor(101, 0, new(106f, 0f, 100f), classJob: 21)], true),
            World(4.8, [Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true)]),
            World(5.2, [Npc(1, 0x3139u, new(100f, 0f, 92f), action: 25300u, at: 5.2, total: 4.0f, combat: true)]),
            World(9.2, [Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true)]),
            World(17.4, [Npc(2, 0x313Au, new(100f, 0f, 108f), action: 25306u, at: 17.4, total: 5.0f, combat: true),
                Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true, tethers: [new { Id = 84u, TargetId = 101UL }])]),
            World(19.0, [Npc(2, 0x313Au, new(100f, 0f, 108f), action: 25306u, at: 17.4, total: 5.0f, combat: true),
                Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true, tethers: [new { Id = 84u, TargetId = 101UL }])]),
            World(22.4, [Npc(2, 0x313Au, new(100f, 0f, 108f), combat: true),
                Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true)]),
            World(23.5, [Npc(1, 0x3139u, new(100f, 0f, 92f), combat: true, targetable: false, hp: 1u),
                Npc(2, 0x313Au, new(100f, 0f, 108f), combat: true, targetable: false, hp: 1u),
                Npc(3, 0x313Bu, center, combat: true, targetable: true)]),
            World(24.5, [Npc(3, 0x313Bu, center, action: 25316u, at: 24.5, total: 35.5f, combat: true, targetable: true)]),
            World(26.0, [Npc(3, 0x313Bu, center, combat: true, targetable: false, hp: 1u)]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "DSW1 pre-pull isolation");
        Seek(6.5);
        Check((bool)Boundary().Contains(new Vector3(121f, 0f, 121f), 0f)
            && !(bool)Boundary().Contains(new Vector3(123f, 0f, 100f), 0f),
            "DSW1 Square22 arena boundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 2, ActionId = 25306 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 2, ActionId = 6499 }),
            "DSW1 generic dodge suppression");
        Seek(19.0);
        Check(dangers() > 0 && Has("bozja/sbult/HolyShieldBash"), "DSW1 HolyShieldBash non-viewer bait AOE and navigation");
        Seek(6.5);
        Check(!Has("bozja/sbult/HolyShieldBash"), "DSW1 reverse seek resets HolyShieldBash state");
        Seek(19.0);
        Check(Has("bozja/sbult/HolyShieldBash"), "DSW1 forward seek reconstructs HolyShieldBash");
        Seek(26.5);
        Check(Aoes() == 0 && dangers() == 0, "DSW1 Pure Heart Charibert kill completes and clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "DSW1 stop cleans owner");
        Console.WriteLine("PASS production Dsw1");
    }
}
