using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunYozakura(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v21yozakura";
        var center = new Vector3(47, 0, 93);
        object Primary(bool combat = false, bool dead = false)
            => Actor(1, 0x3EDB, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at), subKind: 5, isEnemy: true, objectIndex: 4);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1137, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 100UL,
                GlobalSequence = 1u, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        load(id, [Header(1137), World(0, [Primary(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10),
                Actor(30, 0x3EE2, center + Vector3.UnitX * 3, subKind: 5, isEnemy: true, objectIndex: 6)], true),
            World(1, [Primary(true)]), World(2, [Helper(33705, 2)]), World(3, [Helper()]), Effect(4, 33705),
            World(5, [Helper(33687, 5)]), Effect(6, 33689), World(7, [Helper(33674, 7)]),
            World(8, [Helper()]), Effect(8.1, 33674), World(8.5, [Helper(33693, 8.5)]),
            World(9, [Primary(dead: true)]), World(11, [])]);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Yozakura actual routed replay " + at);
        }
        Check((bool)manager.IsScriptEnabled(id), "Yozakura actual default entry enabled");
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/yozakura/enemy/")),
            "Yozakura before pull primary preview");
        Seek(2.2);
        Check(dangers() == 1, "Yozakura arena contraction warning");
        var script = ReadQuestReplay(manager.Running[id], "Script")!;
        Check((ulong)ReadQuestReplay(script, "PlannedTargetId")! == 30,
            "Yozakura actual replay plans living gaol priority");
        foreach (var action in new uint[] { 33705,33701,33702,33679,33680,34544,33682,33674,33683,33676,
            33664,33678,33696,33693,33694,33687,33688,33689,33690,33686,33706,33646,33653,33654,
            33667,33668,33669,33670,33671,33672,33640,33641 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "Yozakura actual consumed action takeover " + action);
        Seek(5.2);
        Check(dangers() >= 3, "Yozakura queued lance future and imminent display");
        Seek(8.3);
        Check(dangers() >= 3, "Yozakura effect mud prediction with active lance");
        Seek(8.7);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/eye/")),
            "Yozakura actual cast gaze eye preview");
        Seek(9.2);
        Check(dangers() == 0 && previews().Length == 0, "Yozakura death clears owner outputs");
        Seek(5.2);
        Check(dangers() >= 3, "Yozakura reverse Seek restores sequence");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "Yozakura stop releases boundary");
        Console.WriteLine("PASS native Yozakura actual DLL default entry actions custom border lance mud death reverse Seek owner");
    }
}
