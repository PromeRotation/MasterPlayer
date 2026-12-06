using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMoko(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var center = new Vector3(-700, 0, 540);
        foreach (var (id, oid) in new[] { ("masterplayer.variant.v22mokootherpaths", 0x3F81u), ("masterplayer.variant.v22mokopath2", 0x3FB3u) })
        {
            object Boss(bool combat = false, bool dead = false)
                => Actor(1, oid, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
            object Helper(uint action = 0, double at = 0, bool direction = false)
                => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at),
                    subKind: 5, isEnemy: true, objectIndex: 4, stackedStatus: direction ? 2970u : 0, statusParam: 0x249);
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(1137, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
            string Map(double at) => JsonSerializer.Serialize(new
            {
                t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
                data = new { Position = (byte)0x5B, Param1 = (ushort)1, Param2 = (ushort)2 },
            });
            string Timeline(double at, ulong actor, uint timeline) => JsonSerializer.Serialize(new
            {
                t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
                data = new { SourceId = actor, TimelineId = timeline },
            });
            load(id, [Header(1137), World(0, [Boss(), Helper(), Actor(100, 0, center),
                    Actor(30, 0x3F82, center + Vector3.UnitZ * 3, subKind: 5, isEnemy: true, objectIndex: 6),
                    Actor(31, 0x3F87, center + Vector3.UnitX * 8, subKind: 5, isEnemy: true, objectIndex: 8)], true),
                World(1, [Boss(true)]), Map(2), World(3, [Helper(34187, 3, true)]),
                World(4, [Helper()]), Timeline(4.5, 30, 0x25E9), Timeline(5, 31, 0x1E46),
                World(6, [Helper(34207, 6)]), World(8, [Helper(34210, 8)]),
                World(12, [Boss(dead: true)]), World(14, [])]);
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                    && (string)manager.ErrorMessage == "", "Moko actual replay " + id + "/" + at);
            }
            Check((bool)manager.IsScriptEnabled(id), "Moko default enabled " + id);
            Seek(.1);
            Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/moko/primary"))
                && dangers() == 0, "Moko before pull boss drawing");
            Seek(2.2);
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            dynamic boundary = ReadQuestReplay(snapshot, "ArenaBoundary")!;
            Check((bool)boundary.Contains(center + Vector3.UnitX * 19.9f, 0f)
                && !(bool)boundary.Contains(center + Vector3.UnitX * 20.1f, 0f), "Moko square shrunk to20");
            foreach (var action in new uint[] {34221,34217,34218,34200,34220,34203,34212,34210,34214,34199,34514,34219,34196,
                34183,34184,34185,34186,34187,34188,34189,34190,34191,34192,34193,34194,34204,34202,34206,34207,34208})
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                    "Moko actual 30 consumed action takeover " + action);
            Seek(3.2);
            Check(dangers() > 0, "Moko Giri consumes status and cast");
            Seek(5.2);
            Check(dangers() >= 6, "Moko spearman forecasts and separate flame AI unions");
            snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            var rectangles = ((System.Collections.IEnumerable)ReadQuestReplay(snapshot, "DangerAreas")!).Cast<object>()
                .Select(a => ReadQuestReplay(a, "Geometry")!)
                .Where(g => g.GetType().Name == "MokoRectangleGeometry").ToArray();
            Check(rectangles.Length >= 4 && rectangles.Any(g =>
            {
                dynamic exact = g;
                Vector3 origin = exact.Position;
                return (bool)exact.Contains(origin - Vector3.UnitZ * .47f, 0f);
            }), "Moko actual spear rear edge survives host conversion");
            Seek(8.2);
            Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/moko/knockback/")),
                "Moko directional knockback line reaches preview");
            Check(dangers() >= 7, "Moko custom Yama strip and persistent exaflares reach host");
            Seek(12.2);
            Check(dangers() == 0 && previews().Length == 0, "Moko completed phase clears outputs");
            Seek(5.2);
            Check(dangers() >= 6, "Moko reverse Seek restores timeline states");
            stop();
            snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "Moko owner releases boundary");
        }
        Console.WriteLine("PASS native Moko actual DLL both entries 30 actions square Giri spears flames Upwell Yama death reverse Seek owner");
    }
}
