using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunSilkie(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v12silkie";
        var center = new Vector3(-335, 0, -155);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x39EF, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0, Vector3? position = null, Vector3? castPosition = null)
            => Actor(20, 0x233C, position ?? center, cast: action == 0 ? null : Cast(action, 5, castPosition ?? center, 0, 100, at),
                subKind: 5, isEnemy: true, objectIndex: 4);
        object Puff() => Actor(30, 0x39F0, center + Vector3.UnitX * 5, subKind: 5, isEnemy: true, objectIndex: 6);
        object Cotton() => Actor(40, 0x1EB76E, center, objectIndex: 8);
        object Water(byte state = 0) => Actor(50, 0x1E9230, center + new Vector3(12, 0, 8), eventState: state, objectIndex: 10);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1069, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Timeline(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            data = new { SourceId = 30UL, TimelineId = 0x11D1 },
        });
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 4, Param1 = 1, Param2 = 2 },
        });
        string Effect(double at, uint action, Vector3 position, ulong target = 0)
            => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 20UL, ActionId = action, MainTargetId = target, TargetPosition = Pose(position),
                    ActionType = 1, Timestamp = Start.AddSeconds(at), Targets = Array.Empty<object>() },
            });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Silkie actual routed replay " + at);
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Geometries() => ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!)
            .Cast<object>().Select(a => ReadQuestReplay(a, "Geometry")!).ToArray();
        Check((bool)manager.IsScriptEnabled(id), "Silkie default entry enabled");
        load(id, [Header(1069), World(0, [Boss(), Helper(), Actor(100, 0, center), Puff(), Cotton(), Water(7)], true),
            World(1, [Boss(true)]), Timeline(1.1), World(2, [Helper(30534, 2)]),
            World(3, [Helper()]), World(4, [Helper(30532, 4)]),
            World(5, [Helper()]), World(6, [Helper(30508, 6)]), Map(6.5),
            World(7, [Helper(30536, 7, center - Vector3.UnitZ * 8)]),
            World(8, [Helper(position: center - Vector3.UnitZ * 8)]), Effect(8.1, 30537, center),
            World(9, [Helper(30540, 9)]),
            World(10, [Helper()]), World(11, [Helper(30531, 11)]),
            Effect(11.1, 30531, center, 100), World(12, [Helper(), Water()]),
            World(13, [Boss(dead: true)]), World(15, [])]);
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/silkie/primary")),
            "Silkie pre-pull primary drawing");
        Seek(1.2);
        Check(dangers() >= 3, "Silkie timeline three clocks reach actual navigation");
        foreach (var action in new ushort[] { 30507, 30508, 30511, 30512, 30513, 30514, 30515, 30516, 30520, 30521,
            30522, 30523, 30524, 30527, 30528, 30531, 30532, 30534, 30536, 30537, 30540, 30656 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Silkie 22 actual consumed actions " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 30517 }),
            "Silkie unconsumed visual not taken over");
        Seek(2.2);
        dynamic wash = Geometries().Single(g => g.GetType().Name == "SilkieWashGeometry");
        Check((bool)wash.Contains(center, 0f) && !(bool)wash.Contains(center - Vector3.UnitZ * 25, 0f),
            "Silkie mostly forbidden fixed square reaches actual host");
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/silkie/knockback/")),
            "Silkie movement preview");
        Seek(4.2);
        Check(Geometries().Any(g => g.GetType().Name == "CompoundKnockbackGeometry"), "Silkie radial square source geometry reaches host");
        Seek(6.2);
        Check(dangers() >= 4, "Silkie border telegraph reaches host");
        Seek(6.7);
        dynamic boundary = ReadQuestReplay(Snapshot(), "ArenaBoundary")!;
        Check((bool)boundary.Contains(center + Vector3.UnitX * 19, 0f)
            && !(bool)boundary.Contains(center + Vector3.UnitX * 21, 0f), "Silkie reduced arena reaches host");
        Seek(7.2); Check(dangers() >= 17, "Silkie Ewers full fourteen forecasts reach host");
        Seek(8.2);
        var ewerCircles = Geometries().Where(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == 4).ToArray();
        Check(ewerCircles.Length == 13
            && !ewerCircles.Any(g => MathF.Abs(((Vector3)((dynamic)g).Position).Z - (center.Z - 8)) < .05f)
            && ewerCircles.Any(g => MathF.Abs(((Vector3)((dynamic)g).Position).Z - (center.Z - 8 + 3.38788f)) < .05f),
            "Silkie native Effect advances Ewer current source position and consumes first");
        Seek(9.2);
        Check(Geometries().Count(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == 4) == 18,
            "Silkie tumble five forecasts alongside thirteen remaining Ewers");
        Seek(12.2);
        var waterCircles = Geometries().Where(g => g.GetType().Name == "CircleGeometry")
            .Where(g => (float)((dynamic)g).Radius == 5).ToArray();
        Check(waterCircles.Length == 2 && waterCircles.Any(g => (bool)((dynamic)g).Contains(center, 0f))
            && waterCircles.Any(g => (bool)((dynamic)g).Contains(center + new Vector3(12, 0, 8), 0f)),
            "Silkie explicit event target prediction and actual ground reach host");
        Seek(13.2); Check(dangers() == 0 && previews().Length == 0, "Silkie death clears outputs");
        Seek(2.2); Check(Geometries().Any(g => g.GetType().Name == "SilkieWashGeometry"), "Silkie reverse Seek rebuild");
        stop();
        Check(ReadQuestReplay(Snapshot(), "ArenaBoundary") == null, "Silkie owner releases boundary");
        Console.WriteLine("PASS native Silkie actual DLL default entry 22 actions timeline clocks square complements exaflares water death reverse Seek owner");
    }
}
