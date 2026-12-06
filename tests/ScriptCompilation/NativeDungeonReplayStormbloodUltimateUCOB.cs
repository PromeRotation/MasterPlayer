using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunUcOb(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.ucob";
        var center = Vector3.Zero;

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
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(733u, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Timeline(double at, ulong actor, ushort tid) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "PlayActionTimeline",
            type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = actor, TimelineId = tid, Timestamp = Start.AddSeconds(at) },
        });
        string NativeEffect(double t, ulong source, uint action, uint sequence = 1u) => JsonSerializer.Serialize(new
        {
            t,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = (byte)1, GlobalSequence = sequence, TargetPosition = Pose(center), Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(t) },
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
                && (string)manager.ErrorMessage == "", $"UCOB actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "UCOB default enabled before load");
        load(id,
        [
            Header(733u),
            World(0, [Npc(1, 0x1FDFu, new(0f, 0f, -10f), hitbox: 3.96f),
                Actor(100, 0, new(0f, 0f, 10f), classJob: 19),
                Actor(101, 0, new(6f, 0f, 0f), classJob: 24)], true),
            World(4.8, [Npc(1, 0x1FDFu, new(0f, 0f, -10f), combat: true, hitbox: 3.96f)]),
            World(5.0, [Npc(1, 0x1FDFu, new(0f, 0f, -10f), action: 9898u, at: 5.0, total: 2.0f, combat: true, hitbox: 3.96f)]),
            World(6.9, [Npc(1, 0x1FDFu, new(0f, 0f, -10f), action: 9898u, at: 5.0, total: 2.0f, combat: true, hitbox: 3.96f)]),
            World(7.4, [Npc(1, 0x1FDFu, new(0f, 0f, -10f), combat: true, hitbox: 3.96f)]),
            Timeline(8.0, 1UL, 0x94),
            Timeline(8.5, 1UL, 0x94),
            World(9.0, [Npc(1, 0x1FDFu, combat: true, targetable: false, hitbox: 3.96f),
                Npc(2, 0x1FE1u, combat: true, targetable: true, hitbox: 2.55f),
                Npc(3, 0x1FE8u, combat: true, targetable: false, hitbox: 4.2f),
                Npc(206, 0x18D6u, combat: true, targetable: false)]),
            NativeEffect(10.0, 206UL, 9912u),
            World(10.5, [Npc(206, 0x18D6u, combat: true, targetable: false, action: 9913u, at: 10.5, total: 3.0f)]),
            World(14.0, [Npc(2, 0x1FE1u, combat: true, targetable: false, hp: 1u, hitbox: 2.55f),
                Npc(206, 0x18D6u, combat: true, targetable: false)]),
            World(14.5, [Npc(1, 0x1FDFu, combat: true, dead: true, targetable: false, hitbox: 3.96f),
                Npc(2, 0x1FE1u, combat: true, dead: true, targetable: false, hitbox: 2.55f),
                Npc(3, 0x1FE8u, combat: true, targetable: true, hitbox: 4.2f)]),
            World(15.0, [Npc(40, 0x18D6u, new(-16f, 0f, 0f), rot: MathF.PI * 0.5f, combat: true, action: 9968u, at: 15.0, total: 4.0f)]),
            World(20.0, [Npc(3, 0x1FE8u, combat: true, dead: true, targetable: false, hitbox: 4.2f)]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sbult/actor"), "UCOB pre-pull isolation");
        Seek(7.0);
        Check((bool)Boundary().Contains(new Vector3(0f, 0f, 20f), 0f)
            && !(bool)Boundary().Contains(new Vector3(0f, 0f, 22f), 0f),
            "UCOB R21 arena boundary");
        Check(dangers() > 0 && Has("bozja/sbult/P1Twister"), "UCOB P1Twister predicted AOE");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 9898 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "UCOB generic dodge suppression");
        Seek(11.0);
        Check(dangers() > 0 && Has("bozja/sbult/P2ThermionicBurst"), "UCOB P2ThermionicBurst active AOE");
        Seek(15.5);
        Check(dangers() >= 4 && Has("bozja/sbult/P5Exaflare"), "UCOB P5Exaflare imminent + future AOEs");
        Seek(7.0);
        Check(Has("bozja/sbult/P1Twister"), "UCOB reverse seek reconstructs P1Twister");
        Seek(20.5);
        Check(Aoes() == 0 && dangers() == 0, "UCOB completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "UCOB stop cleans owner");
        Console.WriteLine("PASS production UcOb");
    }
}
