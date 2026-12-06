using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunBruteNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.brutenormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, Vector3 position, uint action = 0, double at = 0,
            bool combat = false, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, position, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, position, combat: combat, cast: cast, dead: dead,
                hitboxRadius: oid == 0x4782 ? 3.4f : .5f, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1260, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, byte index) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = 1, Param2 = 2, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, uint icon, ulong actor, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 1UL, ActionType = (byte)1, ActionId = action, MainTargetId = target,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"BruteNormal actual routing {at}: {manager.ErrorMessage}");
        }
        object[] Initial() => [Npc(1, 0x4781, center), Npc(20, 0x233C, center),
            Npc(30, 0x4782, center + Vector3.UnitZ * 6), Npc(31, 0x4782, center - Vector3.UnitZ * 6, dead: true),
            Actor(100, 0, center - Vector3.UnitZ * 10, classJob: 19),
            Actor(101, 0, center + Vector3.UnitX * 10, classJob: 21)];
        Check((bool)manager.IsScriptEnabled(id), "BruteNormal default enabled before load");
        load(id, [Header(1260), World(0, Initial(), true),
            World(1, [Npc(1, 0x4781, center, 42287, 1, combat: true)]),
            World(2, [Npc(1, 0x4781, center, combat: true)]), Map(3, 0), Map(4, 1), World(6, [])]);
        Seek(.1);
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/brute/enemy/")) == 2,
            "BruteNormal source pre pull enemies omit dead add");
        Seek(1.2);
        Check(dangers() > 0 && Boundary().Contains(center, 0f) && Boundary().Contains(new Vector3(100, 0, 5), 0f)
            && !Boundary().Contains(new Vector3(100, 0, 50), 0f),
            $"BruteNormal separated platforms and knockback planning dangers={dangers()} first={Boundary().Contains(center, 0f)} final={Boundary().Contains(new Vector3(100, 0, 5), 0f)} gap={Boundary().Contains(new Vector3(100, 0, 50), 0f)}");
        Seek(2.2);
        Check(dangers() == 0 && Boundary().Contains(new Vector3(100, 0, 5), 0f), "BruteNormal Finish clears knockback retains union");
        Seek(4.2);
        Check(Boundary().Contains(new Vector3(119, 0, 5), 0f) && !Boundary().Contains(center, 0f),
            "BruteNormal default Bounds retain final phase Center");
        stop();
        load(id, [Header(1260), World(0, Initial(), true),
            World(1, [Npc(1, 0x4781, center, combat: true)]), Icon(2, 600, 100),
            Effect(3, 42273), Icon(4, 161, 100), Icon(5, 327, 100, 101),
            World(6, [Npc(20, 0x233C, center, 42285, 6)]),
            World(7, [Npc(30, 0x4782, center + Vector3.UnitX * 6, 43276, 7)]),
            Effect(8, 43154), Effect(9, 42278, 100),
            World(10, [Npc(20, 0x233C, center), Npc(30, 0x4782, center + Vector3.UnitX * 6)]),
            World(11, [Npc(1, 0x4781, center, dead: true)]), World(13, [])]);
        Seek(2.2);
        Check(Has("bozja/brute/tank/area"), "BruteNormal icon shared tank area");
        Seek(3.2);
        Check(!Has("bozja/brute/tank/area"), "BruteNormal either effect clears shared tank");
        Seek(5.2);
        Check(Has("bozja/brute/bait/") && dangers() > 0, "BruteNormal resolved icon target bait and strict stack");
        Seek(7.2);
        Check(Hints().Contains("仅诊断") && Has("bozja/aoe/"), "BruteNormal moving LOS and interrupt intent");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 30, ActionId = 43276 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 42264 }),
            "BruteNormal source actual casts takeover without visual");
        Seek(10.2);
        Check(!Has("bozja/brute/bait/") && dangers() == 0, "BruteNormal Effects and watched Finish release mechanics");
        Seek(11.2);
        Check(previews().Length == 0 && dangers() == 0, "BruteNormal death releases output");
        Seek(5.2);
        Check(Has("bozja/brute/bait/"), "BruteNormal reverse Seek rebuilds icon history");
        stop();
        Check(ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "BruteNormal owner releases boundary");
        Console.WriteLine("PASS native BruteNormal actual DLL entry separated arena knockback strict stack shared tank bait moving LOS interrupt intent death reverse Seek owner");
    }
}
