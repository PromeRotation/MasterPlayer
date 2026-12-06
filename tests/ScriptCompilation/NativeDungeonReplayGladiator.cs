using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunGladiator(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v13gladiator";
        var center = new Vector3(-35, 0, -271);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x399F, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(ulong actor = 20, uint action = 0, double at = 0, float total = 5, Vector3? targetPosition = null)
            => Actor(actor, 0x233C, center, cast: action == 0 ? null : Cast(action, total, targetPosition ?? center, .4f, 100, at),
                subKind: 5, isEnemy: true, objectIndex: (ushort)(actor + 10));
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1069, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, ulong source, uint action, ulong target = 0)
            => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = source, ActionId = action, MainTargetId = target, TargetPosition = Pose(center),
                    ActionType = 1, Timestamp = Start.AddSeconds(at), Targets = Array.Empty<object>() },
            });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Gladiator actual replay route " + at);
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Geometries() => ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!)
            .Cast<object>().Select(a => ReadQuestReplay(a, "Geometry")!).ToArray();
        bool Circle(float radius) => Geometries().Any(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == radius);
        Check((bool)manager.IsScriptEnabled(id), "Gladiator default entry enabled");
        load(id, [Header(1069), World(0, [Boss(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10),
                Actor(40, 0x39A2, center), Actor(41, 0x39A3, center + Vector3.UnitZ * 7, hitboxRadius: 1.8f),
                Actor(50, 0x3AEC, center - Vector3.UnitX * 8, eventState: 7)], true),
            World(1, [Boss(true)]), World(2, [Helper(action: 30285, at: 2, targetPosition: center + Vector3.UnitX * 7)]),
            World(3, [Helper()]), World(4, [Helper(action: 30283, at: 4, total: 12)]),
            World(5, [Helper(30, 30271, 5, 3)]), World(6, [Helper(31, 30281, 6)]),
            World(8, [Helper(31)]), World(9, [Helper(30)]),
            World(10, [Helper(32, 30291, 10), Helper(33, 30295, 10)]), Effect(10.5, 32, 30291),
            World(11, [Helper(34, 31222, 11), Helper(33)]), Effect(11.2, 34, 31222, 100),
            World(12, [Helper(34)]), Effect(12.2, 33, 30295, 100),
            World(13, [Helper(35, 30269, 13), Helper(36, 30270, 13)]),
            World(16, [Boss(dead: true)]), World(18, [])]);
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/gladiator/primary")),
            "Gladiator pre-pull primary drawing");
        Seek(1.2);
        Check(Circle(4), "Gladiator State7 ground reaches actual host");
        foreach (var action in new ushort[] { 30269, 30270, 30271, 30272, 30273, 30274, 30275, 30276,
            30278, 30281, 30282, 30283, 30284, 30285, 30288, 30290, 30291, 30292, 30293, 30294, 30295, 31222 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Gladiator actual 22 consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 30286 }),
            "Gladiator unconsumed knockup not taken over");
        Seek(4.2);
        dynamic sight = Geometries().Single(g => g.GetType().Name == "IrminsulSightDangerGeometry");
        Check(!(bool)sight.Contains(center + Vector3.UnitZ * 15, 0f) && (bool)sight.Contains(center - Vector3.UnitX * 10, 0f),
            "Gladiator frozen LOS safe shadow and forbidden complement reach host");
        Seek(5.5); Check(Circle(8), "Gladiator first ring within risk window reaches host");
        Seek(6.5);
        Check(!Circle(8) && Circle(10) && Geometries().Any(g => g.GetType().Name == "GladiatorInvertedGeometry"),
            "Gladiator Sundered hides ring while extra near restriction stays");
        Seek(8.2); Check(Circle(8), "Gladiator Sundered Finish restores ring view");
        Seek(10.7);
        Check(Geometries().Count(g => g.GetType().Name == "RayRectangleGeometry"
            && (float)((dynamic)g).Width == 10 && (float)((dynamic)g).Length == 60) == 4,
            "Gladiator native Silver effect consumes first and advances four forecasts");
        Seek(11.5);
        Check(Geometries().Any(g => g.GetType().Name == "GladiatorInvertedGeometry"
            && !(bool)((dynamic)g).Contains(center + Vector3.UnitX * 7, 0f)
            && (bool)((dynamic)g).Contains(center - Vector3.UnitX * 10, 0f)),
            "Gladiator elapsed updraft flips actual navigation to safe circle complement");
        Seek(12.1);
        Check(Geometries().Count(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == 4) == 2,
            "Gladiator native wind effect prediction and inactive actual ground coexist");
        Seek(13.2);
        Check(previews().Length > 0 && dangers() > 0, "Gladiator Rush displays and plans within replay");
        Seek(16.2); Check(dangers() == 0 && previews().Length == 0, "Gladiator death releases outputs");
        Seek(4.2); Check(Geometries().Any(g => g.GetType().Name == "IrminsulSightDangerGeometry"), "Gladiator reverse Seek rebuilds frozen LOS");
        stop();
        Check(ReadQuestReplay(Snapshot(), "ArenaBoundary") == null, "Gladiator owner releases boundary");
        Console.WriteLine("PASS native Gladiator actual DLL default entry 22 actions inactive ground LOS rings updraft native effects delayed damage death reverse Seek owner");
    }
}
