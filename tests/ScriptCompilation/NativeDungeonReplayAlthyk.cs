using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAlthyk(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.althyknymeia";
        var center = new Vector3(50, 0, -750);
        object Boss(bool combat = false, bool dead = false, uint action = 0, double at = 0)
            => Actor(1, 0x3CDF, center, combat: combat, dead: dead,
                cast: action == 0 ? null : Cast(action, 7, center, 0, 100, at), subKind: 5, isEnemy: true);
        object Nymeia(bool dead = false, uint action = 0, double at = 0)
            => Actor(2, 0x3CE0, center + Vector3.UnitX * 3, dead: dead,
                cast: action == 0 ? null : Cast(action, 4.5f, center, 0, 100, at), subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 6.7f, center, 0, 100, at),
                subKind: 5, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1118, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action)
            => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 20UL, ActionId = action, MainTargetId = 100UL, TargetPosition = Pose(center),
                    ActionType = 1, Timestamp = Start.AddSeconds(at), Targets = Array.Empty<object>() },
            });
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 0, Param1 = 1, Param2 = 2 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Althyk actual replay callback and entry " + at);
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Geometries() => ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!)
            .Cast<object>().Select(a => ReadQuestReplay(a, "Geometry")!).ToArray();
        Check((bool)manager.IsScriptEnabled(id), "Althyk default entry enabled");
        load(id, [Header(1118),
            World(0, [Boss(), Nymeia(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Boss(true)]), World(2, [Nymeia(action: 31288, at: 2)]),
            World(7, [Nymeia(), Actor(100, 0, center + Vector3.UnitX * 10, stackedStatus: 3385, statusExpiresAt: Start.AddSeconds(20))]),
            Map(8), World(9, [Helper(31299, 9)]), World(10, [Boss(true, action: 31302, at: 10)]),
            Effect(11, 31316), World(12, [Boss(true)]),
            World(13, [Boss(dead: true)]), World(14, [Helper()]), World(15, [Nymeia(dead: true)]), World(18, [])]);
        Seek(.1);
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/althyk/boss/")) == 1,
            "Althyk precombat source only primary cache");
        Seek(1.2);
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/althyk/boss/")) == 2,
            "Althyk lazy Nymeia adds second enemy");
        foreach (var action in new ushort[] { 31299, 31316, 31317, 31302, 31301, 31296, 31297, 31291, 31292, 31293, 31294, 32698, 31304, 31305 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Althyk consumed component action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 32830 }),
            "Althyk autoattack remains outside takeover");
        Seek(8.2);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/eye/3385")), "Althyk real gaze eye display");
        dynamic normal = Geometries().Single(g => g.GetType().Name == "AlthykRiftNavigationGeometry");
        var insideRift = new Vector3(70, 0, -728);
        Check((bool)normal.Contains(insideRift, 0f) && !(bool)normal.Contains(center, 0f),
            "Althyk host ordinary rift danger");
        Seek(9.2);
        dynamic inverted = Geometries().Single(g => g.GetType().Name == "AlthykRiftNavigationGeometry");
        Check(!(bool)inverted.Contains(insideRift, 0f) && (bool)inverted.Contains(center, 0f),
            "Althyk host inverse danger with safe rift display");
        Seek(11.2);
        Check(!previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/eye/3385")),
            "Althyk native gaze Effect releases component eye");
        Check(Geometries().Any(g => g.GetType().Name == "FanGeometry"), "Althyk actor-specific timeline activates cold cleave");
        Seek(13.2);
        Check(dangers() > 0 && previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/althyk/boss/")),
            "Althyk primary death retains second boss phase");
        Seek(15.2); Check(dangers() == 0 && previews().Length == 0, "Althyk both dead clear outputs");
        Seek(9.2);
        Check(Geometries().Any(g => g.GetType().Name == "AlthykRiftNavigationGeometry"), "Althyk reverse Seek rebuilds fork and custom rift");
        stop();
        Check(ReadQuestReplay(Snapshot(), "ArenaBoundary") == null, "Althyk owner releases boundary");
        Console.WriteLine("PASS native Althyk actual DLL default entry consumed actions fork gaze custom inverse navigation dual boss death reverse Seek owner");
    }
}
