using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunVampNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.vampnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5, byte eventState = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, eventState: eventState, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1320, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actor) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 0UL, MarkerId = 305, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong source = 1) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"VampNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "VampNormal default enabled before load");
        load(id,
        [
            Header(1320),
            World(0, [Npc(1, 0x4ADC), Npc(20, 0x233C), Actor(100, 0, center), Actor(101, 0, center + Vector3.UnitZ * 4)], true),
            World(1, [Npc(1, 0x4ADC, combat: true)]),
            Map(2, 0x00, 0x00020001u),
            World(3, [Npc(1, 0x4ADC, 45875, 3, combat: true)]),
            World(4, [Npc(1, 0x4ADC, combat: true), Npc(20, 0x233C, 45910, 4)]),
            World(5, [Npc(20, 0x233C, 45877, 5)]),
            Map(5.5, 0x00, 0x00020001u),
            World(6, [Npc(20, 0x233C), Npc(40, 0x4AE5, point: new(102, 0, 102))]),
            Icon(7, 100),
            Effect(8, 45917),
            World(9, [Npc(40, 0x4AE5, point: new(102, 0, 102), eventState: 7)]),
            World(10, [Npc(1, 0x4ADC, dead: true, combat: true)]),
            World(12, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/vamp/enemy"), "VampNormal pre-pull isolation");
        Seek(2.2);
        Check(!(bool)Boundary().Contains(new Vector3(115, 0, 100), 0f), "VampNormal MapEffect narrows half-width to 10");
        Seek(3.2);
        Check(Aoes() == 2 && dangers() == 2, "VampNormal SadisticScreech publishes side destruction rects");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 45875 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "VampNormal consumed cast suppressed while unrelated visual stays generic");
        Seek(4.2);
        Check(Aoes() == 3 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 45910 }),
            "VampNormal HalfMoon active alongside arena AOEs");
        Seek(6.2);
        var obstacles = ((IEnumerable)ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "HardObstacles")!).Cast<object>().Count();
        Check(Aoes() == 1 && dangers() == 4 && obstacles == 1,
            $"VampNormal NeckBiter voidzone expands and emits obstacle (aoes={Aoes()}, dangers={dangers()}, obs={obstacles})");
        Seek(7.2);
        Check(Has("bozja/stack/"), "VampNormal BrutalRain icon adds stack goal");
        Seek(9.2);
        Check(Aoes() == 0, "VampNormal EventState==7 skips voidzone without error");
        Seek(10.2);
        Check(previews().Length == 0 && dangers() == 0, "VampNormal death releases outputs");
        Seek(3.2);
        Check(Aoes() == 2 && dangers() == 2, "VampNormal reverse Seek reconstructs SadisticScreech");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "VampNormal stop releases runtime");
        Console.WriteLine("PASS production VampNormal: default script, narrowable rect bounds, SadisticScreech/DeadWake, BrutalRain icon/effect, EventState!=7 voidzone/obstacle, death, reverse Seek and owner release");
    }

    private static void RunSugarNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.sugarnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, .4f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1258, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (byte)0x04, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actor, uint icon = 305) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 0UL, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"SugarNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "SugarNormal default enabled before load");
        load(id,
        [
            Header(1258),
            World(0, [Npc(1, 0x4799), Npc(20, 0x479A),
                Actor(100, 0, new(97, 0, 93)), Actor(101, 0, center + Vector3.UnitZ * 4)], true),
            World(1, [Npc(1, 0x4799, combat: true)]),
            Map(2, 0x00020001u),
            World(2.5, [Npc(1, 0x4799, 42588, 2.5, combat: true, target: 100)]),
            World(3.5, [Npc(1, 0x4799, combat: true)]),
            Map(4, 0x00200010u),
            World(5, [Actor(100, 0, new(105, 0, 94))]),
            World(6, [Npc(20, 0x479A, 42581, 6, tethers: [new { Id = 319u, TargetId = 100UL }]),
                Npc(50, 0x479E, 42599, 6, point: new(95, 0, 95))]),
            World(7, [Npc(20, 0x479A, tethers: Array.Empty<object>()), Npc(50, 0x479E, point: new(95, 0, 95)),
                Npc(21, 0x233C, 42597, 7)]),
            Icon(8, 100),
            Effect(9, 42606),
            World(10, [Npc(1, 0x4799, dead: true, combat: true)]),
            World(12, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/sugar/enemy"), "SugarNormal pre-pull isolation");
        Seek(2.7);
        Check(Aoes() == 1 && dangers() == 2 && Has("bozja/stack/"),
            $"SugarNormal TasteOfFire publishes inverted river and stack (aoes={Aoes()}, dangers={dangers()}, stack={Has("bozja/stack/")})");
        Seek(4.2);
        Check(!(bool)Boundary().Contains(new Vector3(99, 0, 101), 0f)
            && (bool)Boundary().Contains(new Vector3(85, 0, 85), 0f),
            "SugarNormal RiverArena carves river boundary while islands remain walkable");
        Seek(5.2);
        Check((int)controller.RouterErrorCount == 0 && (string)manager.ErrorMessage == "",
            "SugarNormal replay jump edge crossing remains isolated without live input");
        Seek(6.2);
        Check(Aoes() >= 2 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 50, ActionId = 42599 }),
            "SugarNormal SingleDoubleStyle tether and Highlightning cloud active");
        Seek(7.2);
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 42597 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 6499 }),
            "SugarNormal consumed LightningBolt suppressed while unrelated visual preserved");
        Seek(10.2);
        Check(previews().Length == 0 && dangers() == 0, "SugarNormal death releases outputs");
        Seek(2.7);
        Check(Aoes() == 1 && dangers() == 2 && Has("bozja/stack/"),
            $"SugarNormal reverse Seek restores TasteOfFire state (aoes={Aoes()}, dangers={dangers()}, stack={Has("bozja/stack/")})");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "SugarNormal stop releases runtime");
        Console.WriteLine("PASS production SugarNormal: default script, TasteOfFire inverted river/RiverArena bounds, JumpEdge replay isolation, tether SingleDoubleStyle, Highlightning, death, reverse Seek and owner release");
    }

    private static void RunDaringNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.daringnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, .4f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1322, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Icon(double at, ulong actor, uint icon, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong source = 20) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"DaringNormal actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "DaringNormal default enabled before load");
        load(id,
        [
            Header(1322),
            World(0, [Npc(1, 0x4B53), Npc(2, 0x4B54, point: center + Vector3.UnitX * 3), Npc(20, 0x233C),
                Npc(60, 0x4AE7, point: new(85, 0, 100)),
                Actor(100, 0, center + Vector3.UnitZ * 4, classJob: 19), Actor(101, 0, center + Vector3.UnitX * 2, classJob: 21)], true),
            World(1, [Npc(1, 0x4B53, combat: true), Npc(2, 0x4B54, point: center + Vector3.UnitX * 3, combat: true)]),
            World(2, [Npc(1, 0x4B53, 46464, 2, combat: true, target: 101)]),
            World(3, [Npc(1, 0x4B53, combat: true), Npc(20, 0x233C, 46465, 3, target: 101)]),
            Effect(4, 46465),
            Icon(5, 1, 664, 100),
            Effect(6, 46479),
            Icon(7, 100, 659),
            Effect(8, 46473),
            World(9, [Npc(20, 0x233C, 46481, 9)]),
            World(10, [Npc(20, 0x233C), Actor(100, 0, center + Vector3.UnitZ * 4, classJob: 19, stackedStatus: 4975, statusExpiresAt: Start.AddSeconds(30))]),
            Icon(11, 60, 651, 100),
            Effect(12, 46466, 1),
            World(13, [Npc(1, 0x4B53, dead: true, combat: true)]),
            World(14, [Npc(2, 0x4B54, point: center + Vector3.UnitX * 3, dead: true, combat: true)]),
            World(16, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/daring/enemy/"), "DaringNormal pre-pull dual enemy previews");
        Seek(2.2);
        Check(Has("bozja/daring/tank/area") && Has("bozja/daring/tank/target"), "DaringNormal HotImpact shared TB foreground");
        Seek(5.2);
        Check(Has("bozja/daring/bait/CutbackBlazeBait/"), "DaringNormal CutbackBlaze icon bait preview");
        Seek(8.2);
        Check(Aoes() == 2 && dangers() >= 2, "DaringNormal CutbackBlaze and Pyrotation persistent puddles active");
        Seek(9.2);
        Check(Has("bozja/daring/movement/") && dangers() >= 3, "DaringNormal SickSwellKB emits 15f projection and danger");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 46481 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "DaringNormal consumed SickSwellKB suppressed while unrelated visual preserved");
        Seek(11.2);
        Check(Aoes() >= 3, "DaringNormal InsaneAirSnaps active with matching WaterBoard status");
        Seek(12.2);
        Check(Aoes() == 0, "DaringNormal DiversDare clears all puddles and snap pairs");
        Seek(13.2);
        Check(Has("bozja/daring/enemy/"), "DaringNormal stays active while DeepBlue alive");
        Seek(14.2);
        Check(previews().Length == 0 && dangers() == 0, "DaringNormal completes when both RedHot and DeepBlue dead");
        Seek(9.2);
        Check(Has("bozja/daring/movement/") && Aoes() == 2, "DaringNormal reverse Seek reconstructs knockback and puddles");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "DaringNormal stop releases runtime");
        Console.WriteLine("PASS production DaringNormal: default script, HotImpact/DeepImpact, CutbackBlaze, Pyrotation, 15f SickSwellKB, InsaneAirSnaps, DiversDare clear, dual-boss completion, reverse Seek and owner release");
    }
}
