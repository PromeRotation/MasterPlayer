using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCh01CloudOfDarkness(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.ch01-cloud-of-darkness";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false, float hitbox = 0.5f)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, hitboxRadius: hitbox, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1241u, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "MapEffect",
            type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Director(double at, uint command, uint param1 = 0u) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Param1 = param1, Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key, StringComparison.Ordinal));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/dtch/", StringComparison.Ordinal) && !pid.Contains("bozja/dtch/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ch01CloudOfDarkness actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ch01CloudOfDarkness default enabled before load");
        load(id,
        [
            Header(1241u),
            World(0, [Npc(1, 0x461Eu, hitbox: 23f), Npc(20, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -15f), classJob: 19),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 24)], true),
            World(6.2, [Npc(1, 0x461Eu, action: 40443u, at: 6.2, total: 7f, combat: true, hitbox: 23f),
                Npc(20, 0x233Cu, pos: new(100f, 0f, 65f), action: 40444u, at: 6.2, total: 7.7f, combat: true)]),
            World(13.9, [Npc(1, 0x461Eu, combat: true, hitbox: 23f), Npc(20, 0x233Cu, combat: true)]),
            World(30.5, [Npc(1, 0x461Eu, action: 40509u, at: 30.5, total: 8f, combat: true, hitbox: 23f), Npc(20, 0x233Cu, combat: true)]),
            Map(32.0, 0x00, 0x00200010u),
            World(38.5, [Npc(1, 0x461Eu, combat: true, hitbox: 23f), Npc(20, 0x233Cu, combat: true)]),
            Director(39.0, 0x8000000Du, 0x40000000u),
            Map(45.0, 0x02, 0x00020001u),
            World(50.0, [Npc(1, 0x461Eu, dead: true, combat: true, hitbox: 23f), Npc(20, 0x233Cu)]),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtch/primary"), "Ch01CloudOfDarkness pre-pull isolation");
        Seek(7.0);
        Check(dangers() > 0 && Has("bozja/dtch/BladeOfDarkness"), "Ch01CloudOfDarkness BladeOfDarkness active AOE");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 40444 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Ch01CloudOfDarkness generic dodge suppression");
        Seek(33.0);
        Check(dangers() > 0 && Has("bozja/dtch/ArenaChanges"), "Ch01CloudOfDarkness P1 ArenaChanges transition AOE");
        Seek(39.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 80f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 120f), 0f),
            "Ch01CloudOfDarkness DirectorUpdate switches to Phase1 diamond arena");
        Seek(45.5);
        Check((bool)Boundary().Contains(new Vector3(100f, 0f, 85f), 0f)
            && !(bool)Boundary().Contains(new Vector3(100f, 0f, 137f), 0f),
            "Ch01CloudOfDarkness MapEffect switches to Phase2 ND tiles");
        Seek(7.0);
        Check(dangers() > 0 && Has("bozja/dtch/BladeOfDarkness"), "Ch01CloudOfDarkness reverse seek reconstructs");
        Seek(50.5);
        Check(Aoes() == 0 && dangers() == 0, "Ch01CloudOfDarkness completion clears outputs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ch01CloudOfDarkness stop cleans owner");
        Console.WriteLine("PASS production Ch01CloudOfDarkness");
    }
}
