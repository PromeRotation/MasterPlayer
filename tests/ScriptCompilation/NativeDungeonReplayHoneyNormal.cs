using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunHoneyNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.honeynormal";
        var center = new Vector3(100, 0, 100);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x422A, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
        {
            var cast = action != 0 ? JsonSerializer.SerializeToNode(Cast(action, 8, center, .4f, 100, at)) : null;
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 8; }
            return Actor(20, 0x233C, center, cast: cast, subKind: 5, isEnemy: false, objectIndex: 4);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1227, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Timeline(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = 30UL, TimelineId = 0x11D3u, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = action == 37244 ? 30UL : 20UL, ActionType = (byte)1, ActionId = action,
                MainTargetId = 0UL, TargetPosition = center + Vector3.UnitX * 5,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = 101UL, MarkerId = 230u, Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int AoeCount() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"HoneyNormal actual routing {at}: {manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "HoneyNormal entry defaults enabled before explicit load");
        load(id, [Header(1227),
            World(0, [Boss(), Helper(), Actor(30, 0x422C, center + Vector3.UnitZ * 5),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center - Vector3.UnitX * 10)], true),
            World(1, [Boss(true)]), Timeline(2), Timeline(2.1), Effect(3, 37229),
            Icon(4), World(5, [Helper(37240, 5)]), World(6, [Helper()]),
            Effect(7, 37244), Effect(8, 37244), World(9, [Helper(37230, 9)]),
            World(10, [Helper()]), Effect(11, 37224), World(12, [Boss(dead: true)]), World(14, [])]);
        Seek(.1);
        Check(dangers() == 0, "HoneyNormal components await pull");
        Seek(2.2);
        Check(AoeCount() == 2, "HoneyNormal duplicate timeline previews: "
            + string.Join(",", previews().Select(p => ReadQuestReplay(p, "Id"))));
        Check(dangers() > 0, "HoneyNormal union navigation reaches safezone");
        Seek(3.2);
        Check(AoeCount() == 3, "HoneyNormal effect target reaches locked Splinter");
        Seek(5.2);
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 37240 }),
            "HoneyNormal consumed tower takeover");
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "HoneyNormal unrelated action generic remains");
        Seek(8.2);
        Check(!Has("bozja/aoe/-"), "HoneyNormal both effects remove duplicate hearts");
        Seek(10.2);
        Check(!Has("bozja/aoe/"), "HoneyNormal Finish removes locked Splinter");
        Seek(12.2);
        Check(previews().Length == 0 && dangers() == 0, "HoneyNormal death clears current output");
        Seek(3.2);
        Check(AoeCount() == 3 && dangers() > 0, "HoneyNormal reverse Seek rebuilds native state");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null && dangers() == 0, "HoneyNormal owner releases boundary and zones");
        Console.WriteLine("PASS native HoneyNormal actual DLL entry takeover hearts union Splinter tower bait death reverse Seek owner");
    }
}
