using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunShinryuParadox(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.shinryu-paradox";
        var center = new Vector3(820, 0, -820);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1368, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"ShinryuParadox actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "ShinryuParadox default enabled before load");
        load(id,
        [
            Header(1368),
            World(0, [Npc(1, 0x4D92), Npc(20, 0x233C), Npc(30, 0x4D96, point: center + new Vector3(10, 0, 0)),
                Actor(100, 0, new(816, 0, -815)), Actor(101, 0, center)], true),
            World(1, [Npc(1, 0x4D92, combat: true)]),
            World(2, [Npc(1, 0x4D92, 49153, 2, combat: true, total: 5f)]),
            Map(4, 0x00, 0x00200010u),
            World(5, [Npc(1, 0x4D92, combat: true), Npc(20, 0x233C, 49113, 5, point: center, total: 5f),
                Actor(100, 0, new(816, 0, -815), stackedStatus: 5352, statusExpiresAt: Start.AddSeconds(14))]),
            World(6, [Npc(1, 0x4D92, dead: true, combat: true), Npc(30, 0x4D96, dead: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/shinryu/enemy"), "ShinryuParadox pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 49153 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "ShinryuParadox consumed Swordscross1 suppressed while unconsumed stays generic");
        Seek(4.2);
        Check(!(bool)Boundary().Contains(new Vector3(820, 0, -826), 0f), "ShinryuParadox AtomicTailArena center hole applied");
        Seek(5.2);
        Check(Has("bozja/aoe/") && dangers() >= 1, "ShinryuParadox TwilightNebula published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "ShinryuParadox death releases outputs");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1, "ShinryuParadox reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "ShinryuParadox stop cleans owner");
        Console.WriteLine("PASS production ShinryuParadox");
    }

    private static void RunUltimaOmega(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.ultima-omega";
        var center = new Vector3(800, 0, 800);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1304, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"UltimaOmega actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "UltimaOmega default enabled before load");
        load(id,
        [
            Header(1304),
            World(0, [Npc(1, 0x4919), Npc(21, 0x233C), Npc(25, 0x233C, point: new(755, 0, 816), rot: -MathF.PI * .5f),
                Npc(30, 0x1EBE8B, point: new(725, 0, 816)),
                Actor(100, 0, new(790, 0, 800)), Actor(101, 0, new(800, 0, 805))], true),
            World(1, [Npc(1, 0x4919, combat: true)]),
            World(2, [Npc(1, 0x4919, 44295, 2, combat: true, total: 5f)]),
            Map(3, 0x19, 0x00020001u),
            Map(4, 0x19, 0x00080004u),
            World(4.1, [Npc(1, 0x4919, combat: true),
                Npc(25, 0x233C, 44338, 4.1, point: new(755, 0, 816), rot: -MathF.PI * .5f, total: 5f),
                Actor(100, 0, new(735, 0, 800))]),
            World(5, [Npc(1, 0x4919, combat: true), Npc(25, 0x233C, point: new(755, 0, 816)),
                Npc(21, 0x233C, 45190, 5, point: new(735, 0, 800), rot: MathF.PI * .5f, total: 10.5f)]),
            World(6, [Npc(1, 0x4919, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/ultima/enemy"), "UltimaOmega pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 44295 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "UltimaOmega consumed Crash suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(Has("bozja/aoe/"), "UltimaOmega CitadelSiegeHint safe area preview");
        Seek(4.3);
        Check((bool)Boundary().Contains(new Vector3(720, 0, 800), 0f)
            && !(bool)Boundary().Contains(new Vector3(800, 0, 800), 0f)
            && Aoes() == 3,
            "UltimaOmega Arena 2 switch and EnergyRay reflection published");
        Seek(5.2);
        Check(Has("bozja/ultima/movement/"), "UltimaOmega TractorBeam movement preview");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "UltimaOmega death releases outputs");
        Seek(4.3);
        Check((bool)Boundary().Contains(new Vector3(720, 0, 800), 0f) && Aoes() == 3,
            "UltimaOmega reverse seek reconstructs Arena 2 and EnergyRay");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "UltimaOmega stop cleans owner");
        Console.WriteLine("PASS production UltimaOmega");
    }

    private static void RunKamlanaut(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.kamlanaut";
        var center = new Vector3(-200, 0, 150);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1304, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong source, uint marker, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = source, TargetId = target, MarkerId = marker, Timestamp = Start.AddSeconds(at) },
        });
        string Timeline(double at, ulong source, ushort timelineId) => JsonSerializer.Serialize(new
        {
            t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = source, TimelineId = timelineId, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Kamlanaut actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Kamlanaut default enabled before load");
        load(id,
        [
            Header(1304),
            World(0, [Npc(1, 0x48F8), Npc(25, 0x48FA, point: new(-200, 0, 125)),
                Actor(100, 0, new(-195, 0, 150)), Actor(101, 0, new(-190, 0, 150))], true),
            World(1, [Npc(1, 0x48F8, combat: true)]),
            World(2, [Npc(1, 0x48F8, 44216, 2, combat: true, total: 5f)]),
            Map(3, 0x00, 0x00200010u),
            World(3.5, [Npc(1, 0x48F8, 44222, 3.5, combat: true, total: 5f),
                Npc(25, 0x48FA, point: new(-200, 0, 125))]),
            Icon(3.6, 1, 613, 101),
            Timeline(4.2, 25, 0x2488),
            World(6, [Npc(1, 0x48F8, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/kamlanaut/enemy"), "Kamlanaut pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 44216 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Kamlanaut consumed ElementalResonance suppressed while unconsumed stays generic");
        Seek(3.8);
        Check((bool)Boundary().Contains(new Vector3(-200, 0, 120), 0f)
            && !(bool)Boundary().Contains(new Vector3(-225, 0, 150), 0f)
            && Has("bozja/kamlanaut/movement/")
            && Has("bozja/kamlanaut/princely/"),
            "Kamlanaut P2Bridges bounds ShieldBash movement and PrincelyBlow bait published");
        Seek(4.4);
        Check(Has("bozja/aoe/") && dangers() >= 1, "Kamlanaut SublimeEstoc published from action timeline");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Kamlanaut death releases outputs");
        Seek(3.8);
        Check(Has("bozja/kamlanaut/movement/") && Has("bozja/kamlanaut/princely/"),
            "Kamlanaut reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Kamlanaut stop cleans owner");
        Console.WriteLine("PASS production Kamlanaut");
    }
}
