using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDancingNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.dancingnormal";
        var center = new Vector3(100, 0, 100);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x47B6, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
        {
            var cast = action != 0 ? JsonSerializer.SerializeToNode(Cast(action, 5, center, .4f, 100, at)) : null;
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(20, 0x233C, center, cast: cast, subKind: 5, objectIndex: 4);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1256, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, uint state, int index) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Timeline(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = 31UL, TimelineId = 0x11DCu, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, uint icon) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = 101UL, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"DancingNormal actual routing {at}: {manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "DancingNormal default enabled before explicit load");
        load(id, [Header(1256),
            World(0, [Boss(), Helper(), Actor(30, 0x47B7, center), Actor(31, 0x47B8, new(112.5f, 0, 87.5f)),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center - Vector3.UnitX * 10)], true),
            World(1, [Boss(true)]), Timeline(2), Icon(3, 601), Map(4, 0x20001, 3),
            World(5, [Actor(30, 0x47B7, center, modelState: 5)]),
            Map(6, 0x04000400, 4), Map(6.1, 0x80004, 4), Effect(7, 42744),
            World(8, [Helper(42704, 8)]), World(9, [Helper()]), World(10, [Helper(42705, 10)]),
            World(11, [Helper()]), Effect(12, 39900), Effect(13, 42742), Icon(14, 471), Effect(15, 42695),
            World(16, [Boss(dead: true)]), World(18, [])]);
        Seek(.1);
        Check(dangers() == 0 && Aoes() == 0, "DancingNormal before pull isolation");
        Seek(2.2);
        Check(Aoes() == 0, "DancingNormal timeline spots await icon");
        Seek(3.2);
        Check(Aoes() == 3 && dangers() == 1, "DancingNormal first three safe circles and inverted union navigation");
        Seek(4.2);
        Check(Aoes() == 35, "DancingNormal checkerboard32 plus three safe circles");
        Seek(5.2);
        Check(Aoes() == 36, "DancingNormal ModelState publishes first step");
        Seek(6.2);
        Check(Aoes() == 43 && Has("bozja/dancing/wave/safe"), "DancingNormal waves and safe background distinct outputs");
        Check(dangers() == 42, "DancingNormal production dangers retain spotlight and wave complements");
        var wavePreviews = previews();
        Check(Array.FindIndex(wavePreviews, p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/dancing/wave/safe"))
            > Array.FindLastIndex(wavePreviews, p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/")),
            "DancingNormal safe wave background follows dangerous wave previews");
        Seek(8.2);
        Check(Aoes() == 45 && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 42704 }),
            "DancingNormal two locked twist predictions and consumed Start takeover");
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "DancingNormal unrelated generic action preserved");
        Seek(11.2);
        Check(Aoes() == 44, "DancingNormal watched helper Finish consumes FIFO twist");
        Seek(12.2);
        Check(Aoes() == 43, "DancingNormal real dance Effect consumes step");
        Seek(14.2);
        Check(Has("bozja/seeker/bait/"), "DancingNormal DeepCut captures native icon");
        Seek(15.2);
        Check(!Has("bozja/seeker/bait/"), "DancingNormal DeepCut real Effect clears FIFO");
        Seek(16.2);
        Check(previews().Length == 0 && dangers() == 0, "DancingNormal death clears output");
        Seek(3.2);
        Check(Aoes() == 3 && dangers() == 1, "DancingNormal reverse Seek reconstructs spotlight");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null && dangers() == 0, "DancingNormal owner releases zones and arena");
        Console.WriteLine("PASS native DancingNormal actual DLL entry spots floor model steps waves safe background twist FIFO icon death reverse Seek owner");
    }
}
