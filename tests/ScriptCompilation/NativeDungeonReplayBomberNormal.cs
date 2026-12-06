using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunBomberNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.bombernormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .4f, 101, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        object Player(ulong actor, uint job, Vector3 position)
            => Actor(actor, 0, position, classJob: job);
        object Fuse(int i) => Actor((ulong)(30 + i), 0x42C3, new(90 + i * 2, 0, 100),
            stackedStatus: i < 4 ? 4016u : 4015u, statusExpiresAt: Start.AddSeconds(60), subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1229, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }, new { Slot = 2, EntityId = 102UL }], sourcePlayerId: 100);
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 1, Param1 = 4, Param2 = 2, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"BomberNormal actual routing {at}: {manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "BomberNormal default enabled before load");
        load(id, [Header(1229),
            World(0, new object[] { Npc(1, 0x42C2), Npc(20, 0x233C), Npc(21, 0x233C),
                Player(100, 19, center), Player(101, 21, center), Player(102, 24, center + Vector3.UnitX * 10) }
                .Concat(Enumerable.Range(0, 8).Select(Fuse)), true),
            World(1, [Npc(1, 0x42C2, combat: true)]),
            World(2, [Npc(1, 0x42C2, 37814, 2, true)]), Map(3),
            World(4, [Player(100, 19, new(107, 0, 94))]),
            World(8.1, []), Effect(9, 37811),
            World(10, [Npc(20, 0x233C, 37840, 10)]),
            World(11, [Npc(21, 0x233C, 39644, 11)]),
            World(12, [Npc(21, 0x233C)]),
            World(13, [Npc(21, 0x233C, 39652, 13)]), World(14, [Npc(21, 0x233C)]),
            World(15, [Npc(1, 0x42C2, 37845, 15, true), Player(100, 19, center)]),
            World(16, [Player(101, 21, center + Vector3.UnitZ * 5)]),
            World(16.5, [Player(101, 21, center + Vector3.UnitX * 16)]),
            World(17, [Npc(1, 0x42C2, combat: true)]),
            World(18, [Npc(1, 0x42C2, dead: true)]), World(20, [])]);
        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/bomber/enemy"), "BomberNormal before pull primary only");
        Seek(1.2);
        Check(Aoes() == 8 && dangers() == 4, "BomberNormal cold eight statuses preserved with first four Risky");
        Seek(3.2);
        Check(Aoes() == 8 && dangers() == 1, $"BomberNormal towers replace fuse risk with union of four soak circles: AOE={Aoes()} danger={dangers()}");
        Seek(8.2);
        Check(Has("bozja/bomber/movement/") && Hints().Contains("仅诊断"),
            "BomberNormal tower knockback display and immunity diagnostic");
        Seek(9.2);
        Check(Aoes() == 8 && dangers() == 4 && !Has("bozja/bomber/movement/"),
            "BomberNormal explosion removes towers and restores first four risky fuses");
        Seek(11.2);
        Check(Aoes() == 11 && dangers() == 7, "BomberNormal future imminent spin and only first Lariat");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 39644 })
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 39652 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 21, ActionId = 39648 }),
            "BomberNormal consumed Start and Finish actions suppress dodge while unrelated visual remains");
        Seek(14.2);
        Check(Aoes() == 11, "BomberNormal visual Finish retains queue helper Finish promotes second");
        Seek(15.2);
        Check(Has("bozja/bomber/tank/area") && Has("bozja/bomber/tank/target"),
            "BomberNormal another tank at identical coordinates keeps safe outline and priority marker");
        var tankPreview = previews().Single(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/bomber/tank/area"));
        Check((bool)ReadQuestReplay(tankPreview, "Safe")! && (bool)ReadQuestReplay(tankPreview, "OutlineOnly")!,
            "BomberNormal safe outline uses original target identity even at coincident positions");
        Seek(16.2);
        Check(Has("bozja/bomber/tank/area") && Hints().Contains("Stack with tank!"), "BomberNormal target position follows snapshot");
        Seek(16.7);
        Check(!Has("bozja/bomber/tank/target") && Has("bozja/bomber/tank/area"),
            "BomberNormal outside target keeps mechanic area but omits priority actor");
        Seek(17.2);
        Check(!Has("bozja/bomber/tank/area") && !Has("bozja/bomber/tank/target"), "BomberNormal source Finish clears shared tank");
        Seek(18.2);
        Check(previews().Length == 0 && dangers() == 0, "BomberNormal death releases all outputs");
        Seek(11.2);
        Check(Aoes() == 11 && dangers() == 7, "BomberNormal reverse Seek reconstructs queues and statuses");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null && dangers() == 0, "BomberNormal owner releases arena");
        Console.WriteLine("PASS native BomberNormal actual DLL entry cold fuses towers spin Lariat shared tank diagnostic death reverse Seek owner");
    }
}
