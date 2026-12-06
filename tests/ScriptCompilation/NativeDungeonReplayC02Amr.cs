using System.Collections;
using System.Numerics;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunC021NShishio(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrShishioCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC021SShishio(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrShishioCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC022NGorai(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrGoraiCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC022SGorai(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrGoraiCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC023NMoko(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrMokoCase(false, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static void RunC023SMoko(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunC02AmrMokoCase(true, managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);

    private static string C02AmrNativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 100, ulong[]? targets = null)
        => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = source,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                TargetPosition = Pose(point),
                GlobalSequence = seq,
                Targets = targets ?? Array.Empty<ulong>(),
                Timestamp = Start.AddSeconds(at),
            },
        });

    private static string C02AmrMapEffect(double time, byte index, uint state)
        => JsonSerializer.Serialize(new
        {
            t = time,
            kind = "MapEffect",
            type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new
            {
                Position = (uint)index,
                Param1 = (ushort)state,
                Param2 = (ushort)(state >> 16),
                Timestamp = Start.AddSeconds(time),
            },
        });

    private static void RunC02AmrShishioCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1156u : 1155u;
        var id = savage ? "masterplayer.criterion.c021sshishio" : "masterplayer.criterion.c021nshishio";
        var oid = savage ? 0x3F4Du : 0x3F48u;
        var center = new Vector3(0f, 0f, -100f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C021Shishio actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var enkyoAid = savage ? 33857u : 33818u;
        var stormAid = savage ? 33823u : 33784u;
        var vortexAid = savage ? 33849u : 33810u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(7.5, [Npc(1, oid, enkyoAid, 7.5, combat: true, total: 5f)]),
            CastEvent(7.5, 1, enkyoAid, 5f, center),
            World(12.6, [Npc(1, oid, combat: true)]),
            C02AmrNativeEffect(12.7, 1, enkyoAid, 1, center),
            C02AmrMapEffect(13.0, 0x35, 0x00020001u),
            World(17.5, [Npc(1, oid, stormAid, 17.5, combat: true, total: 3f)]),
            CastEvent(17.5, 1, stormAid, 3f, center),
            World(18.0, [Npc(1, oid, stormAid, 17.5, combat: true, total: 3f)]),
            World(21.2, [Npc(1, oid, combat: true)]),
            C02AmrMapEffect(21.3, 0x34, 0x00020001u),
            World(22.0, [Npc(1, oid, vortexAid, 22.0, combat: true, total: 5f)]),
            World(28.0, [Npc(1, oid, combat: true, dead: true)]),
        };
        load(id, records);
        Seek(1.2);
        Check(TimelineObj() != null, $"{id} timeline missing");
        Check((bool)Boundary().Contains(center + new Vector3(24f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(25f, 0f, 0f), 0f), $"{id} initial boundary mismatch");
        Seek(8.0);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} ArenaChange square AOE missing");
        Seek(13.2);
        Check((bool)Boundary().Contains(center + new Vector3(19.5f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(20.5f, 0f, 0f), 0f), $"{id} default square boundary mismatch");
        Seek(18.1);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} StormcloudSummons donut AOE missing");
        Seek(21.5);
        Check((int)Boundary().Kind == 0 && Math.Abs((float)Boundary().Radius - 20f) < 0.2f, $"{id} circle boundary mismatch");
        Seek(28.2);
        Check(dangers() == 0, $"{id} outputs did not clear on death");
        stop();
        Console.WriteLine($"PASS production C021{(savage ? "S" : "N")}Shishio: actual-DLL replay verified timeline, MapEffect bounds, AOE, and reset");
    }

    private static void RunC02AmrGoraiCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1156u : 1155u;
        var id = savage ? "masterplayer.criterion.c022sgorai" : "masterplayer.criterion.c022ngorai";
        var oid = savage ? 0x3F63u : 0x3F61u;
        var center = new Vector3(300f, 0f, -120f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C022Gorai actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var unenlAoeAid = savage ? 34133u : 34101u;
        var rockPos = center + new Vector3(5f, 0f, 5f);
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Npc(20, 0x233Cu), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(9.2, [Npc(1, oid, 34100u, 9.2, combat: true, total: 5f)]),
            CastEvent(9.2, 1, 34100u, 5f, center),
            World(14.3, [Npc(1, oid, combat: true)]),
            C02AmrMapEffect(14.5, 0x02, 0x00020001u),
            C02AmrNativeEffect(14.8, 20, unenlAoeAid, 1, center),
            World(24.0, [Npc(1, oid, 34051u, 24.0, combat: true, total: 4f)]),
            World(28.1, [Npc(1, oid, combat: true)]),
            World(30.5, [Npc(1, oid, 34056u, 30.5, combat: true, total: 3f)]),
            World(33.6, [Npc(1, oid, combat: true), Npc(30, 0x1EB894u, point: rockPos)]),
            World(40.0, [Npc(1, oid, 34057u, 40.0, combat: true, total: 5f), Npc(30, 0x1EB894u, point: rockPos)]),
            World(46.0, [Npc(1, oid, combat: true, dead: true)]),
        };
        load(id, records);
        Seek(1.2);
        Check(TimelineObj() != null, $"{id} timeline missing");
        Check((bool)Boundary().Contains(center + new Vector3(22f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(23f, 0f, 0f), 0f), $"{id} initial boundary mismatch");
        Seek(9.5);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} ArenaChange square AOE missing");
        Seek(14.7);
        Check((bool)Boundary().Contains(center + new Vector3(19.5f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(20.5f, 0f, 0f), 0f), $"{id} default square boundary mismatch");
        Seek(40.5);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} FlameAndSulphur AOE missing");
        Seek(46.2);
        Check(dangers() == 0, $"{id} outputs did not clear on death");
        stop();
        Console.WriteLine($"PASS production C022{(savage ? "S" : "N")}Gorai: actual-DLL replay verified timeline, MapEffect bounds, FlameAndSulphur, and reset");
    }

    private static void RunC02AmrMokoCase(bool savage, object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var territory = savage ? 1156u : 1155u;
        var id = savage ? "masterplayer.criterion.c023smoko" : "masterplayer.criterion.c023nmoko";
        var oid = savage ? 0x3F8Eu : 0x3F89u;
        var center = new Vector3(-200f, 0f, 0f);
        object Npc(ulong actor, uint aOid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5f, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, aOid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast,
                subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((object)manager.Running[id]).GetType().GetProperty("Script")!
            .GetValue((object)manager.Running[id])!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"C023Moko actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
        var kenkiAid = savage ? 34316u : 34272u;
        var giriFirstAid = savage ? 34276u : 34224u;
        var records = new List<string>
        {
            Header(territory),
            World(0, [Npc(1, oid), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 24)], true),
            World(1, [Npc(1, oid, combat: true)]),
            World(11.2, [Npc(1, oid, kenkiAid, 11.2, combat: true, total: 5f)]),
            CastEvent(11.2, 1, kenkiAid, 5f, center),
            C02AmrMapEffect(13.4, 0x2B, 0x00020001u),
            World(16.3, [Npc(1, oid, combat: true)]),
            World(23.5, [Npc(1, oid, giriFirstAid, 23.5, combat: true, total: 12f)]),
            World(36.0, [Npc(1, oid, combat: true, dead: true)]),
        };
        load(id, records);
        Seek(1.2);
        Check(TimelineObj() != null, $"{id} timeline missing");
        Check((bool)Boundary().Contains(center + new Vector3(24.2f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(25.0f, 0f, 0f), 0f), $"{id} initial boundary mismatch");
        Seek(11.5);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} ArenaChange square AOE missing");
        Seek(13.6);
        Check((bool)Boundary().Contains(center + new Vector3(19.5f, 0f, 0f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(20.5f, 0f, 0f), 0f), $"{id} default square boundary mismatch");
        Seek(24.0);
        Check(dangers() >= 1 && Has("bozja/aoe/"), $"{id} TripleKasumiGiri AOE missing");
        Seek(36.2);
        Check(dangers() == 0, $"{id} outputs did not clear on death");
        stop();
        Console.WriteLine($"PASS production C023{(savage ? "S" : "N")}Moko: actual-DLL replay verified timeline, MapEffect bounds, TripleKasumiGiri, and reset");
    }
}
