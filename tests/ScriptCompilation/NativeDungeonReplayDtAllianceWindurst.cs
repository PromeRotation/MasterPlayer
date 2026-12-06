using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunShantoto(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.shantoto";
        var center = new Vector3(0, 0, -720);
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
        string Tether(double at, ulong source, uint tid, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = source, TargetId = target, TetherId = tid, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Shantoto actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Shantoto default enabled before load");
        load(id,
        [
            Header(1368),
            World(0, [Npc(1, 0x4D9F), Npc(20, 0x233C), Npc(30, 0x4DDD, point: center + new Vector3(-10, 0, -10)),
                Npc(31, 0x4DDD, point: center + new Vector3(10, 0, -10)),
                Actor(100, 0, new(-4, 0, -715)), Actor(101, 0, new(0, 0, -720))], true),
            World(1, [Npc(1, 0x4D9F, combat: true)]),
            World(2, [Npc(20, 0x233C, 50194, 2, point: new(0, 0, -720), total: 4.8f)]),
            World(3, [Npc(1, 0x4D9F, 50193, 3, combat: true, total: 4f)]),
            World(4, [Npc(1, 0x4D9F, combat: true), Npc(20, 0x233C, 50208, 4, point: center, total: 3.8f),
                Actor(100, 0, new(-4, 0, -715), stackedStatus: 5399, statusExpiresAt: Start.AddSeconds(12))]),
            Tether(5, 30, 384, 31),
            World(6, [Npc(1, 0x4D9F, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/shantoto/enemy"), "Shantoto pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 50194 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Shantoto consumed StoneII suppressed while unrelated visual stays generic");
        Seek(4.2);
        Check(!(bool)Boundary().Contains(new Vector3(0, 0, -710), 0f), "Shantoto StoneII cut bounds applied");
        Check(Has("bozja/shantoto/movement/"), "Shantoto AeroDynamics movement preview");
        Seek(5.2);
        Check(Aoes() >= 1, "Shantoto Doorway tether published AOE");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Shantoto death releases outputs");
        stop();
        Console.WriteLine("PASS production Shantoto");
    }

    private static void RunAlexanderA32(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.alexander";
        var center = new Vector3(0, 0, 360);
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
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actorId, uint iconId) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actorId, TargetId = actorId, MarkerId = iconId, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"AlexanderA32 actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "AlexanderA32 default enabled before load");
        load(id,
        [
            Header(1368),
            World(0, [Npc(1, 0x4D5C), Npc(20, 0x233C), Actor(100, 0, center), Actor(101, 0, center + Vector3.UnitX * 6)], true),
            World(1, [Npc(1, 0x4D5C, combat: true)]),
            Icon(2, 1, 691),
            Map(3, 0x14, 0x00020001u),
            Icon(4, 100, 471),
            World(4.5, [Npc(1, 0x4D5C, combat: true), Npc(20, 0x233C, 50143, 4.5, point: center, total: 8f)]),
            World(6, [Npc(1, 0x4D5C, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/alexander/enemy"), "AlexanderA32 pre-pull isolation");
        Seek(2.2);
        Check(Aoes() == 8, "AlexanderA32 DivineArrowCone publishes 8 cones");
        Seek(3.2);
        Check(Aoes() == 9, "AlexanderA32 RadiantSacrament adds tile");
        Seek(4.7);
        Check(Has("bozja/alexander/bolt/")
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 50143 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "AlexanderA32 DivineBolt bait + DivineSpear suppression");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "AlexanderA32 death releases outputs");
        stop();
        Console.WriteLine("PASS production AlexanderA32");
    }

    private static void RunPromathia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.promathia";
        var center = new Vector3(-820, 0, -820);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5, ulong target = 100, int? renderFlags = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true, renderFlags: renderFlags);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1368, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Effect(double at, uint action, ulong source = 1) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)(at * 10), Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actorId, uint iconId) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actorId, TargetId = actorId, MarkerId = iconId, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Promathia actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "Promathia default enabled before load");
        load(id,
        [
            Header(1368),
            World(0, [Npc(1, 0x4DEE), Npc(20, 0x233C), Npc(25, 0x4DF3, point: new(-820, 0, -807), renderFlags: 0),
                Npc(30, 0x4DF0, point: new(-820, 0, -807)), Actor(100, 0, new(-820, 0, -805))], true),
            World(1, [Npc(1, 0x4DEE, combat: true)]),
            World(2, [Npc(1, 0x4DEE, 50321, 2, combat: true, total: 3f)]),
            Effect(2.8, 50323),
            World(3, [Npc(1, 0x4DEE, 50343, 3, combat: true, total: 9.5f)]),
            World(4, [Npc(1, 0x4DEE, combat: true), Npc(25, 0x4DF3, point: new(-820, 0, -807), renderFlags: 0), Npc(30, 0x4DF0, 50349, 4, point: new(-820, 0, -807), total: 5f)]),
            Icon(5, 25, 690),
            World(6, [Npc(1, 0x4DEE, combat: true), Npc(25, 0x4DF3, point: new(-820, 0, -807), renderFlags: 16384)]),
            World(7, [Npc(1, 0x4DEE, dead: true, combat: true)]),
            World(8, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/promathia/enemy"), "Promathia pre-pull isolation");
        Seek(2.2);
        Check(Aoes() >= 1 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 50321 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Promathia Wheel visible and consumed suppression");
        Seek(3.2);
        Check(Has("bozja/promathia/platform/"), "Promathia FalseGenesis safe platforms drawn");
        Seek(4.2);
        Check(!(bool)Boundary().Contains(new Vector3(-820, 0, -820), 0f), "Promathia ArenaChanges center hole excluded");
        Check(Has("bozja/promathia/movement/"), "Promathia EmptySeed movement shown");
        Seek(5.2);
        Check(Aoes() == 2, "Promathia WindsOfPromyvion cones published");
        Seek(6.2);
        Check(Aoes() == 0, "Promathia RenderFlags 16384 cleared WindsOfPromyvion");
        Seek(7.2);
        Check(previews().Length == 0 && dangers() == 0, "Promathia death releases outputs");
        stop();
        Console.WriteLine("PASS production Promathia");
    }
}
