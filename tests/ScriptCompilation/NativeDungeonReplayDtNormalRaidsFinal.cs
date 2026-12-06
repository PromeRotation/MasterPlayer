using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunBlackCatNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.blackcatnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .4f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1225, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Tether(double at, ulong source, uint tid, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = source, TargetId = target, TetherId = tid, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong source = 30) => JsonSerializer.Serialize(new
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
                && (string)manager.ErrorMessage == "", $"BlackCatNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "BlackCatNormal default enabled before load");
        load(id,
        [
            Header(1225),
            World(0, [Npc(1, 0x429C), Npc(20, 0x233C), Npc(30, 0x233C),
                Actor(100, 0, new(90, 0, 100)), Actor(101, 0, center + Vector3.UnitZ * 4)], true),
            World(1, [Npc(1, 0x429C, combat: true)]),
            Map(2, 0x05, 0x00200010u),
            World(3, [Npc(1, 0x429C, 37653, 3, combat: true, point: new(95, 0, 95))]),
            Effect(4, 38053),
            Map(4.5, 0x05, 0x00800004u),
            Tether(5, 1, 267, 100),
            World(5.5, [Npc(1, 0x429C, 37655, 5.5, combat: true, target: 100)]),
            World(7, [Npc(30, 0x233C, 37662, 7, point: center)]),
            Effect(8, 37662),
            World(9, [Npc(1, 0x429C, dead: true, combat: true)]),
            World(11, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/blackcat/enemy"), "BlackCatNormal pre-pull isolation");
        Seek(2.2);
        Check(!(bool)Boundary().Contains(new Vector3(95, 0, 95), 0f), "BlackCatNormal MapEffect breaks tile bounds");
        Seek(3.2);
        Check(Aoes() == 1 && dangers() == 1, "BlackCatNormal Mouser publishes active AOE");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 37653 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "BlackCatNormal consumed Mouser suppressed while unrelated visual stays generic");
        Seek(5.7);
        Check(Has("bozja/blackcat/movement/ElevateAndEviscerate/"), "BlackCatNormal ElevateAndEviscerate movement preview");
        Seek(7.2);
        Check((bool)Boundary().Contains(new Vector3(95, 0, 95), 0f) && Has("bozja/blackcat/movement/Shockwave/"),
            "BlackCatNormal repair restores tile bounds and Shockwave emits movement");
        Seek(9.2);
        Check(previews().Length == 0 && dangers() == 0, "BlackCatNormal death releases outputs");
        Seek(7.2);
        Check(Has("bozja/blackcat/movement/Shockwave/"), "BlackCatNormal reverse Seek restores Shockwave");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "BlackCatNormal stop releases runtime");
        Console.WriteLine("PASS production BlackCatNormal: default script, tile MapEffect bounds, Mouser suppression, ElevateAndEviscerate & Shockwave movements, death, reverse Seek and owner release");
    }

    private static void RunTyrantNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.tyrantnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .4f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1324, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Icon(double at, ulong actor, uint icon) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 0UL, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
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
                && (string)manager.ErrorMessage == "", $"TyrantNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "TyrantNormal default enabled before load");
        load(id,
        [
            Header(1324),
            World(0, [Npc(1, 0x4AE8), Npc(20, 0x233C), Npc(30, 0x233C), Npc(42, 0x4AEE, point: new(90, 0, 90)),
                Actor(100, 0, new(91, 0, 100), classJob: 19), Actor(101, 0, new(104, 0, 100), classJob: 21)], true),
            World(1, [Npc(1, 0x4AE8, combat: true)]),
            Icon(2, 101, 600),
            Effect(3, 46017),
            World(4, [Npc(42, 0x4AEE, point: new(90, 0, 90), tethers: [new { Id = 356u, TargetId = 101UL }])]),
            Effect(5, 46048, 42),
            World(5.1, [Npc(42, 0x4AEE, point: new(90, 0, 90), tethers: Array.Empty<object>())]),
            World(6, [Npc(1, 0x4AE8, 46056, 6, combat: true), Npc(30, 0x233C, 47759, 6, point: center)]),
            Effect(7, 46056),
            World(8, [Npc(1, 0x4AE8, 46006, 8, combat: true)]),
            Effect(9, 46006),
            World(9.5, [Npc(1, 0x4AE8, combat: true)]),
            World(10, [Npc(1, 0x4AE8, dead: true, combat: true)]),
            World(12, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/tyrant/enemy"), "TyrantNormal pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/tyrant/tank/RawSteelTankBuster/area") && Has("bozja/tyrant/tank/RawSteelTankBuster/target"),
            "TyrantNormal RawSteelTankBuster preview");
        Seek(4.2);
        Check(Has("bozja/tyrant/tether/0"), "TyrantNormal ForegoneFatality tether preview");
        Seek(6.2);
        Check(!(bool)Boundary().Contains(new Vector3(124, 0, 100), 0f) && Has("bozja/tyrant/movement/FlatlinerKnockUp/") && Aoes() == 1,
            $"TyrantNormal Flatliner AOE and FlatlinerKnockUp emits 15f knockback (aoes={Aoes()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 46056 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "TyrantNormal consumed Flatliner suppressed while unrelated visual stays generic");
        Seek(7.2);
        Check((bool)Boundary().Contains(new Vector3(124, 0, 100), 0f), "TyrantNormal Flatliner widens arena to 52x40");
        Seek(9.7);
        Check(!(bool)Boundary().Contains(new Vector3(124, 0, 100), 0f) && Aoes() == 0, "TyrantNormal CrownOfArcadia restores 40x40 arena");
        Seek(10.2);
        Check(previews().Length == 0 && dangers() == 0, "TyrantNormal death releases outputs");
        Seek(6.2);
        Check(Has("bozja/tyrant/movement/FlatlinerKnockUp/") && !(bool)Boundary().Contains(new Vector3(124, 0, 100), 0f),
            "TyrantNormal reverse Seek restores 40x40 arena and knockback");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "TyrantNormal stop releases runtime");
        Console.WriteLine("PASS production TyrantNormal: default script, RawSteelTankBuster, ForegoneFatality tether, Flatliner split/restore, FlatlinerKnockUp, suppression, death, reverse Seek and owner release");
    }

    private static void RunLindwurmNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.lindwurmnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float total = 5)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1326, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string EAnim(double at, ulong actor, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { ActorId = actor, State = state, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actor, uint icon) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 0UL, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong source = 30) => JsonSerializer.Serialize(new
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
                && (string)manager.ErrorMessage == "", $"LindwurmNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "LindwurmNormal default enabled before load");
        load(id,
        [
            Header(1326),
            World(0, [Npc(1, 0x4AF7), Npc(20, 0x233C), Npc(30, 0x233C), Npc(40, 0x1EBF29, point: new(93, 0, 100)),
                Actor(100, 0, new(105, 0, 102)), Actor(101, 0, center + Vector3.UnitZ * 4)], true),
            World(1, [Npc(1, 0x4AF7, combat: true)]),
            Map(2, 0x00, 0x00020001u),
            World(3, [Npc(1, 0x4AF7, 46189, 3, combat: true, total: 10f)]),
            EAnim(4, 40, 0x00100020u),
            World(4.5, [Actor(100, 0, new(105, 0, 102), stackedStatus: 4747, statusExpiresAt: Start.AddSeconds(10))]),
            Effect(5, 46191),
            Map(6, 0x00, 0x00800004u),
            Icon(7, 100, 344),
            Effect(8, 46227),
            World(9, [Npc(1, 0x4AF7, dead: true, combat: true)]),
            World(11, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/lindwurm/enemy"), "LindwurmNormal pre-pull isolation");
        Seek(2.2);
        Check(!(bool)Boundary().Contains(new Vector3(115, 0, 107), 0f) && (bool)Boundary().Contains(new Vector3(115, 0, 95), 0f),
            "LindwurmNormal MapEffect applies broken tile bounds");
        Seek(3.2);
        Check(Aoes() == 1 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 46189 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "LindwurmNormal RavenousReach AOE active and suppression isolated");
        Seek(4.7);
        Check(Has("bozja/lindwurm/movement/"), "LindwurmNormal FleshTele emits teleport movement");
        Seek(6.5);
        var activeDangersBeforeSpread = dangers();
        Check((bool)Boundary().Contains(new Vector3(115, 0, 107), 0f), "LindwurmNormal MapEffect restores 40x30 bounds");
        Seek(7.2);
        Check(dangers() == activeDangersBeforeSpread + 1,
            $"LindwurmNormal VisceralBurst icon emits spread danger (before={activeDangersBeforeSpread}, after={dangers()})");
        Seek(8.2);
        Check(dangers() == activeDangersBeforeSpread,
            $"LindwurmNormal Effect clears VisceralBurst spread danger (before={activeDangersBeforeSpread}, after={dangers()})");
        Seek(9.2);
        Check(previews().Length == 0 && dangers() == 0, "LindwurmNormal death releases outputs");
        Seek(4.7);
        Check(Has("bozja/lindwurm/movement/"), "LindwurmNormal reverse Seek restores FleshTele movement");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "LindwurmNormal stop releases runtime");
        Console.WriteLine("PASS production LindwurmNormal: default script, ArenaChanges bounds, RavenousReach suppression, FleshTele EAnim/status, VisceralBurst spread, death, reverse Seek and owner release");
    }
}
